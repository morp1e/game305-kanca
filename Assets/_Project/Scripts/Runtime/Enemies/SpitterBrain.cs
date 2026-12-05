using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Görüş hattındaki oyuncuya tek mermi atan ve yaklaşınca kaçan düşman.</summary>
    public class SpitterBrain : EnemyBrain
    {
        [SerializeField] Projectile projectilePrefab;
        [SerializeField, Range(1, 9)] int projectileCount = 3;
        [SerializeField, Range(0f, 90f)] float projectileSpreadDegrees = 16f;

        SpriteRenderer preparationRenderer;
        Color preparationBaseColor;
        float blinkReadyTime;
        float blinkPreparationRemaining;
        float waitRetryRemaining;
        bool preparingBlink;

        public override float RecoveryDuration => Tuning != null ? Tuning.attackCooldown : 0f;

        protected override void Awake()
        {
            base.Awake();
            preparationRenderer = GetComponentInChildren<SpriteRenderer>();
            if (preparationRenderer != null) preparationBaseColor = preparationRenderer.color;
        }

        protected override void TickState()
        {
            if (State == EnemyState.Recover && StateTime >= Tuning.attackCooldown)
                ChangeState(CanSeePlayer() ? EnemyState.Notice : EnemyState.Patrol, "Recover complete");

            if (ShouldFlee())
            {
                TickFlee();
                return;
            }

            CancelBlinkPreparation();
            switch (State)
            {
                case EnemyState.Patrol:
                    StopHorizontal();
                    if (CanSeePlayer()) ChangeState(EnemyState.Notice, "Subclass state action");
                    break;
                case EnemyState.Notice:
                    FaceTarget();
                    StopHorizontal();
                    ChangeState(EnemyState.Telegraph, "Subclass state action");
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    StopHorizontal();
                    if (StateTime >= Tuning.telegraphDuration)
                    {
                        Fire();
                        ChangeState(EnemyState.Recover, "Subclass state action");
                    }
                    break;
                case EnemyState.Recover:
                    StopHorizontal();
                    if (StateTime >= Tuning.attackCooldown)
                        ChangeState(CanSeePlayer() ? EnemyState.Notice : EnemyState.Patrol, "Recover complete");
                    break;
                case EnemyState.Chase:
                    StopHorizontal();
                    ChangeState(EnemyState.Notice, "Subclass state action");
                    break;
            }
        }

        protected override bool TryTickWaitOrSearch()
        {
            if (ShouldFlee())
            {
                TickFlee();
                return true;
            }

            CancelBlinkPreparation();
            if (State == EnemyState.Wait)
            {
                FaceTarget();
                StopHorizontal();
                waitRetryRemaining -= Time.fixedDeltaTime;
                if (waitRetryRemaining <= 0f)
                {
                    waitRetryRemaining = Mathf.Max(.01f, Tuning.attackTokenRetryInterval);
                    if (EnemyAttackCoordinator.TryAcquire(this)) ChangeState(EnemyState.Notice, "Subclass state action");
                }
                return true;
            }
            return false;
        }

        bool ShouldFlee()
        {
            if (!HasTarget || State == EnemyState.Telegraph || State == EnemyState.Attack) return false;
            return SpitterMath.ShouldRetreat(Vector2.Distance(transform.position, TargetPosition), Tuning.fleeRadius);
        }

        void TickFlee()
        {
            int awayDirection = TargetPosition.x >= transform.position.x ? -1 : 1;
            Facing = awayDirection;

            if (preparingBlink)
            {
                blinkPreparationRemaining -= Time.fixedDeltaTime;
                if (blinkPreparationRemaining <= 0f) CompleteBlink();
                else StopHorizontal();
                return;
            }

            if (IsRetreatPathCornered(awayDirection))
            {
                StopHorizontal();
                if (SpitterMath.IsReady(Time.time, blinkReadyTime))
                    BeginBlinkPreparation();
                return;
            }

            SetHorizontal(Tuning.retreatSpeed);
        }

        bool IsRetreatPathCornered(int direction)
        {
            Collider2D bodyCollider = GetComponent<Collider2D>();
            Bounds bounds = bodyCollider != null
                ? bodyCollider.bounds
                : new Bounds(transform.position, Vector3.one);
            Vector2 wallOrigin = new Vector2(bounds.center.x, bounds.center.y);
            Vector2 edgeOrigin = new Vector2(bounds.center.x + direction * (bounds.extents.x + .05f),
                bounds.min.y + .05f);
            int groundMask = LayerMask.GetMask("Ground");
            float probeWidth = Mathf.Max(.08f, bounds.size.x * .2f);
            Vector2 probeSize = new Vector2(probeWidth, .02f);
            bool wallAhead = Physics2D.BoxCast(wallOrigin, probeSize, 0f,
                Vector2.right * direction, .15f, groundMask).collider != null;
            bool groundAhead = Physics2D.BoxCast(edgeOrigin, probeSize, 0f,
                Vector2.down, .15f, groundMask).collider != null;
            return SpitterMath.IsCornered(groundAhead, wallAhead);
        }

        void BeginBlinkPreparation()
        {
            preparingBlink = true;
            blinkPreparationRemaining = Tuning.blinkPreparationDuration;
            if (preparationRenderer != null)
                preparationRenderer.color = Tuning.blinkPreparationColor;
        }

        void CompleteBlink()
        {
            preparingBlink = false;
            RestorePreparationColor();
            blinkReadyTime = SpitterMath.NextReadyTime(Time.time, Tuning.blinkCooldown);

            if (TryFindBlinkPosition(out Vector2 destination))
            {
                Body.position = destination;
                Body.linearVelocity = Vector2.zero;
                return;
            }

            PushPlayerAway();
        }

        bool TryFindBlinkPosition(out Vector2 destination)
        {
            destination = transform.position;
            Collider2D bodyCollider = GetComponent<Collider2D>();
            Vector2 colliderSize = bodyCollider != null ? bodyCollider.bounds.size : Vector2.one;
            int awayDirection = TargetPosition.x >= transform.position.x ? -1 : 1;
            float farX = TargetPosition.x + awayDirection * Tuning.blinkDistance;
            float otherSideX = TargetPosition.x - awayDirection * Tuning.blinkDistance;
            Vector2[] candidates =
            {
                new Vector2(transform.position.x + awayDirection * Tuning.blinkDistance, transform.position.y),
                new Vector2(farX, transform.position.y),
                new Vector2(otherSideX, transform.position.y)
            };
            bool[] safe = new bool[candidates.Length];
            Vector2[] groundedCandidates = new Vector2[candidates.Length];
            int groundMask = LayerMask.GetMask("Ground");

            for (int i = 0; i < candidates.Length; i++)
            {
                Vector2 rayOrigin = candidates[i] + Vector2.up * Tuning.blinkGroundSearchHeight;
                RaycastHit2D ground = Physics2D.Raycast(rayOrigin, Vector2.down,
                    Tuning.blinkGroundSearchDepth, groundMask);
                if (ground.collider == null) continue;

                groundedCandidates[i] = new Vector2(candidates[i].x,
                    ground.point.y + colliderSize.y * .5f + .03f);
                Collider2D overlap = Physics2D.OverlapBox(groundedCandidates[i], colliderSize,
                    0f, ~0);
                safe[i] = overlap == null;
            }

            return SpitterMath.TryChooseBlinkTarget(transform.position, TargetPosition,
                groundedCandidates, safe, out destination);
        }

        void PushPlayerAway()
        {
            if (Target == null) return;
            Vector2 direction = (TargetPosition - (Vector2)transform.position).normalized;
            direction.x = Mathf.Abs(direction.x) > Mathf.Epsilon ? Mathf.Sign(direction.x) * -1f : Facing;
            direction = new Vector2(direction.x, .25f).normalized;
            Target.ApplyKnockback(direction * Tuning.pushKnockback);
        }

        void CancelBlinkPreparation()
        {
            if (!preparingBlink) return;
            preparingBlink = false;
            blinkPreparationRemaining = 0f;
            RestorePreparationColor();
        }

        void RestorePreparationColor()
        {
            if (preparationRenderer != null) preparationRenderer.color = preparationBaseColor;
        }

        void StopHorizontal()
        {
            Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
        }

        void Fire()
        {
            if (projectilePrefab == null || Tuning.projectile == null || !HasTarget) return;
            Vector2 origin = transform.position;
            Vector2 aimDirection = (TargetPosition - origin).normalized;
            Vector2[] directions = SpitterMath.CreateShotDirections(
                aimDirection, projectileCount, projectileSpreadDegrees);
            for (int i = 0; i < directions.Length; i++)
            {
                Vector2 direction = directions[i];
                Projectile projectile = Instantiate(projectilePrefab,
                    origin + direction * .6f, Quaternion.identity);
                projectile.Initialize(Tuning.projectile, direction, this);
            }
        }
    }
}
