using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Spitter algı, devriye, kaçış ve görüş hattı kontrollü yay atışını yönetir.</summary>
    public class SpitterBrain : EnemyBrain
    {
        [SerializeField] Projectile projectilePrefab;

        SpriteRenderer preparationRenderer;
        Color preparationBaseColor;
        float blinkReadyTime;
        float blinkRemaining;
        float attackReadyTime;
        bool pushedInCurrentFlee;

        public override float RecoveryDuration => Tuning != null ? Tuning.attackCooldown : 0f;

        protected override void Awake()
        {
            base.Awake();
            preparationRenderer = GetComponentInChildren<SpriteRenderer>();
            if (preparationRenderer != null) preparationBaseColor = preparationRenderer.color;
        }

        protected override void TickState()
        {
            switch (State)
            {
                case EnemyState.Patrol:
                    if (CanSeePlayer()) ChangeState(EnemyState.Notice, "Player detected");
                    else if (GroundOrWallAhead()) SetHorizontal(Tuning.moveSpeed);
                    else SetHorizontal(0f);
                    break;
                case EnemyState.Notice:
                    FaceTarget();
                    StopHorizontal();
                    if (IsCloseVisible()) ChangeState(EnemyState.Flee, "Player entered flee radius");
                    else if (CanSeePlayer() && SpitterMath.IsReady(Time.time, attackReadyTime))
                        ChangeState(EnemyState.Telegraph, "Spitter sighted target");
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    StopHorizontal();
                    if (StateTime >= Tuning.telegraphDuration)
                    {
                        FireIfVisible();
                        attackReadyTime = SpitterMath.NextReadyTime(Time.time, Tuning.attackCooldown);
                        ChangeState(EnemyState.Recover, "Spitter fired");
                    }
                    break;
                case EnemyState.Recover:
                    StopHorizontal();
                    if (IsCloseVisible()) ChangeState(EnemyState.Flee, "Recover interrupted by close target");
                    else if (StateTime >= Tuning.attackCooldown)
                        ChangeState(CanSeePlayer() ? EnemyState.Notice : EnemyState.Patrol, "Attack cooldown complete");
                    break;
                case EnemyState.Chase:
                    StopHorizontal();
                    ChangeState(EnemyState.Notice, "Spitter is stationary");
                    break;
                case EnemyState.Flee:
                    TickFlee();
                    break;
                case EnemyState.Blink:
                    TickBlink();
                    break;
            }
        }

        protected override bool TryTickWaitOrSearch()
        {
            if (State != EnemyState.Wait) return false;

            // Wait sırasında taban spacing davranışı da dahil hiçbir kaçış hareketi yapılmaz.
            FaceTarget();
            StopHorizontal();
            if (StateTime >= Tuning.attackTokenRetryInterval && EnemyAttackCoordinator.TryAcquire(this))
                ChangeState(EnemyState.Notice, "Attack token granted");
            return true;
        }

        bool IsCloseVisible()
        {
            return CanSeePlayer() && IsCloseTarget();
        }

        bool IsCloseTarget()
        {
            return HasTarget && SpitterMath.ShouldRetreat(
                Vector2.Distance(transform.position, TargetPosition), Tuning.fleeRadius);
        }

        void TickFlee()
        {
            if (!IsCloseTarget())
            {
                StopHorizontal();
                ChangeState(CanSeePlayer() ? EnemyState.Notice : EnemyState.Patrol, "Flee radius cleared");
                return;
            }

            Facing = TargetPosition.x >= transform.position.x ? 1 : -1;
            int awayDirection = -Facing;
            ProbeRetreatPath(awayDirection, out bool groundAhead, out bool wallAhead);
            bool blinkReady = SpitterMath.IsReady(Time.time, blinkReadyTime);
            bool safeBlinkLanding = blinkReady && TryFindBlinkPosition(out _);
            SpitterMath.RetreatAction action = SpitterMath.ChooseRetreatAction(
                groundAhead, wallAhead, blinkReady, safeBlinkLanding,
                SpitterMath.IsReady(Time.time, attackReadyTime),
                Target != null && Tuning.pushKnockback > 0f && !pushedInCurrentFlee);
            switch (action)
            {
                case SpitterMath.RetreatAction.Move:
                    Body.linearVelocity = new Vector2(-Facing * Tuning.retreatSpeed, Body.linearVelocity.y);
                    break;
                case SpitterMath.RetreatAction.Blink:
                    StopHorizontal();
                    ChangeState(EnemyState.Blink, "Retreat blocked, safe blink available");
                    break;
                case SpitterMath.RetreatAction.Push:
                    StopHorizontal();
                    PushPlayerAway();
                    pushedInCurrentFlee = true;
                    break;
                case SpitterMath.RetreatAction.PushAndFire:
                    StopHorizontal();
                    PushPlayerAway();
                    pushedInCurrentFlee = true;
                    ChangeState(EnemyState.Telegraph, "Retreat blocked, push and fire");
                    break;
                case SpitterMath.RetreatAction.Fire:
                    StopHorizontal();
                    ChangeState(EnemyState.Telegraph, "Retreat blocked, fire in place");
                    break;
                case SpitterMath.RetreatAction.Hold:
                    StopHorizontal();
                    break;
            }
        }

        void TickBlink()
        {
            StopHorizontal();
            blinkRemaining -= Time.fixedDeltaTime;
            if (blinkRemaining > 0f) return;

            RestorePreparationColor();
            blinkReadyTime = SpitterMath.NextReadyTime(Time.time, Tuning.blinkCooldown);
            if (TryFindBlinkPosition(out Vector2 destination))
            {
                Body.position = destination;
                Body.linearVelocity = Vector2.zero;
                ChangeState(IsCloseTarget() ? EnemyState.Flee : CanSeePlayer() ? EnemyState.Notice : EnemyState.Patrol,
                    "Blink moved to safe ground");
            }
            else
            {
                SpitterMath.RetreatAction action = SpitterMath.ChooseRetreatAction(false, true, false, false,
                    SpitterMath.IsReady(Time.time, attackReadyTime),
                    Target != null && Tuning.pushKnockback > 0f && !pushedInCurrentFlee);
                ResolveBlockedAction(action, "No safe blink landing");
            }
        }

        void ResolveBlockedAction(SpitterMath.RetreatAction action, string reason)
        {
            bool alreadyPushed = pushedInCurrentFlee;
            if (action == SpitterMath.RetreatAction.Blink)
            {
                ChangeState(EnemyState.Blink, reason + ": safe blink available");
                return;
            }
            if (action == SpitterMath.RetreatAction.Push || action == SpitterMath.RetreatAction.PushAndFire)
                PushPlayerAway();

            if (action == SpitterMath.RetreatAction.PushAndFire || action == SpitterMath.RetreatAction.Fire)
            {
                ChangeState(EnemyState.Telegraph, action == SpitterMath.RetreatAction.Fire
                    ? reason + ": fire in place" : reason + ": push and fire");
                return;
            }

            ChangeState(EnemyState.Flee, reason + ": hold until attack is ready");
            pushedInCurrentFlee = action == SpitterMath.RetreatAction.Push ||
                (action == SpitterMath.RetreatAction.Hold && alreadyPushed);
        }

        void ProbeRetreatPath(int direction, out bool groundAhead, out bool wallAhead)
        {
            Collider2D bodyCollider = GetComponent<Collider2D>();
            Bounds bounds = bodyCollider != null ? bodyCollider.bounds : new Bounds(transform.position, Vector3.one);
            float lookAhead = Mathf.Max(Tuning.patrolWallProbeDistance,
                Tuning.retreatSpeed * Time.fixedDeltaTime + Tuning.patrolWallInset);
            Vector2 castSize = new Vector2(Mathf.Max(Tuning.probeMinWidth, bounds.size.x - Tuning.patrolWallInset),
                Mathf.Max(Tuning.probeHeight, bounds.size.y - Tuning.patrolWallInset));
            wallAhead = Physics2D.BoxCast(bounds.center, castSize, 0f,
                Vector2.right * direction, lookAhead, Tuning.groundLayers).collider != null;

            float edgeX = bounds.center.x + direction * (bounds.extents.x + Tuning.patrolGroundInset + lookAhead);
            Vector2 groundOrigin = new Vector2(edgeX, bounds.min.y + Tuning.patrolGroundInset);
            Vector2 groundSize = new Vector2(Mathf.Max(Tuning.probeMinWidth, bounds.size.x * Tuning.probeWidthRatio),
                Tuning.probeHeight);
            groundAhead = Physics2D.BoxCast(groundOrigin, groundSize, 0f, Vector2.down,
                Tuning.patrolGroundProbeDistance, Tuning.groundLayers).collider != null;
        }

        bool TryFindBlinkPosition(out Vector2 destination)
        {
            destination = transform.position;
            Collider2D bodyCollider = GetComponent<Collider2D>();
            Vector2 colliderSize = bodyCollider != null ? bodyCollider.bounds.size : Vector2.one;
            int awayDirection = TargetPosition.x >= transform.position.x ? -1 : 1;
            float distance = Tuning.blinkDistance;
            Vector2[] candidates =
            {
                new Vector2(transform.position.x + awayDirection * distance, transform.position.y),
                new Vector2(TargetPosition.x + awayDirection * distance, transform.position.y),
                new Vector2(TargetPosition.x - awayDirection * distance, transform.position.y)
            };
            bool[] safe = new bool[candidates.Length];
            Vector2[] grounded = new Vector2[candidates.Length];
            for (int i = 0; i < candidates.Length; i++)
            {
                Vector2 rayOrigin = candidates[i] + Vector2.up * Tuning.blinkGroundSearchHeight;
                RaycastHit2D ground = Physics2D.Raycast(rayOrigin, Vector2.down,
                    Tuning.blinkGroundSearchDepth, Tuning.groundLayers);
                if (ground.collider == null) continue;

                grounded[i] = new Vector2(candidates[i].x,
                    ground.point.y + colliderSize.y * .5f + Tuning.blinkLandingClearance);
                safe[i] = Physics2D.OverlapBox(grounded[i], colliderSize, 0f, ~Tuning.groundLayers) == null;
            }

            return SpitterMath.TryChooseBlinkTarget(transform.position, TargetPosition, grounded, safe, out destination);
        }

        void PushPlayerAway()
        {
            if (Target == null) return;
            Vector2 direction = (TargetPosition - (Vector2)transform.position).normalized;
            direction.x = Mathf.Abs(direction.x) > Mathf.Epsilon ? -Mathf.Sign(direction.x) : Facing;
            Target.ApplyKnockback(new Vector2(direction.x, Tuning.pushVerticalBias).normalized * Tuning.pushKnockback);
        }

        protected override void OnStateEnter(EnemyState state, EnemyState previous)
        {
            base.OnStateEnter(state, previous);
            if (state == EnemyState.Flee) pushedInCurrentFlee = false;
            if (state != EnemyState.Blink) return;
            blinkRemaining = Tuning.blinkPreparationDuration;
            if (preparationRenderer != null) preparationRenderer.color = Tuning.blinkPreparationColor;
        }

        protected override void OnStateExit(EnemyState previous, EnemyState next)
        {
            if (previous == EnemyState.Blink) RestorePreparationColor();
        }

        void RestorePreparationColor()
        {
            if (preparationRenderer != null) preparationRenderer.color = preparationBaseColor;
        }

        void StopHorizontal() => Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);

        void FireIfVisible()
        {
            if (projectilePrefab == null || Tuning.projectile == null || !CanSeePlayer()) return;
            Vector2 origin = transform.position;
            Vector2 delta = TargetPosition - origin;
            if (Physics2D.Raycast(origin, delta.normalized, delta.magnitude, Tuning.groundLayers).collider != null) return;

            Vector2[] directions = SpitterMath.CreateShotDirections(delta.normalized,
                Tuning.projectileCount, Tuning.projectileSpreadDegrees);
            for (int i = 0; i < directions.Length; i++)
            {
                Vector2 direction = directions[i];
                Projectile projectile = Instantiate(projectilePrefab,
                    origin + direction * Tuning.projectileSpawnOffset, Quaternion.identity);
                projectile.Initialize(Tuning.projectile, direction, this);
            }
        }
    }
}
