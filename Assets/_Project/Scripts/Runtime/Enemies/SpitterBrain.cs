using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Görüş hattındaki oyuncuya tek mermi atan ve yaklaşınca kaçan düşman.</summary>
    public class SpitterBrain : EnemyBrain
    {
        [SerializeField] Projectile projectilePrefab;
        [SerializeField, Min(0f)] float fleeRadius = 3f;
        [SerializeField, Min(0f)] float retreatSpeed = 2f;
        [SerializeField, Min(0f)] float blinkDistance = 5f;
        [SerializeField, Min(0f)] float blinkCooldown = 4f;
        [SerializeField, Min(0f)] float blinkPreparationDuration = .25f;
        [SerializeField, Min(0f)] float blinkGroundSearchHeight = 6f;
        [SerializeField, Min(0f)] float blinkGroundSearchDepth = 12f;
        [SerializeField, Min(0f)] float pushKnockback = 8f;
        [SerializeField] Color blinkPreparationColor = new Color(1f, .85f, .25f);

        SpriteRenderer preparationRenderer;
        Color preparationBaseColor;
        float blinkReadyTime;
        float blinkPreparationRemaining;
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
                    if (CanSeePlayer()) ChangeState(EnemyState.Notice);
                    break;
                case EnemyState.Notice:
                    FaceTarget();
                    StopHorizontal();
                    // Telegraph'e geçişi taban sınıfın saldırı token kapısı yönetir.
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    StopHorizontal();
                    if (StateTime >= Tuning.telegraphDuration)
                    {
                        Fire();
                        ChangeState(EnemyState.Recover);
                    }
                    break;
                case EnemyState.Recover:
                    StopHorizontal();
                    if (StateTime >= Tuning.attackCooldown)
                        ChangeState(CanSeePlayer() ? EnemyState.Notice : EnemyState.Patrol);
                    break;
                case EnemyState.Chase:
                    StopHorizontal();
                    ChangeState(EnemyState.Notice);
                    break;
            }
        }

        bool ShouldFlee()
        {
            if (!HasTarget || State == EnemyState.Telegraph || State == EnemyState.Attack) return false;
            return SpitterMath.ShouldRetreat(Vector2.Distance(transform.position, TargetPosition), fleeRadius);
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

            SetHorizontal(retreatSpeed);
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
            bool wallAhead = Physics2D.Raycast(wallOrigin, Vector2.right * direction,
                .15f, groundMask).collider != null;
            bool groundAhead = Physics2D.Raycast(edgeOrigin, Vector2.down, .15f,
                groundMask).collider != null;
            return SpitterMath.IsCornered(groundAhead, wallAhead);
        }

        void BeginBlinkPreparation()
        {
            preparingBlink = true;
            blinkPreparationRemaining = blinkPreparationDuration;
            if (preparationRenderer != null)
                preparationRenderer.color = blinkPreparationColor;
        }

        void CompleteBlink()
        {
            preparingBlink = false;
            RestorePreparationColor();
            blinkReadyTime = SpitterMath.NextReadyTime(Time.time, blinkCooldown);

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
            float farX = TargetPosition.x + awayDirection * blinkDistance;
            float otherSideX = TargetPosition.x - awayDirection * blinkDistance;
            Vector2[] candidates =
            {
                new Vector2(transform.position.x + awayDirection * blinkDistance, transform.position.y),
                new Vector2(farX, transform.position.y),
                new Vector2(otherSideX, transform.position.y)
            };
            bool[] safe = new bool[candidates.Length];
            Vector2[] groundedCandidates = new Vector2[candidates.Length];
            int groundMask = LayerMask.GetMask("Ground");

            for (int i = 0; i < candidates.Length; i++)
            {
                Vector2 rayOrigin = candidates[i] + Vector2.up * blinkGroundSearchHeight;
                RaycastHit2D ground = Physics2D.Raycast(rayOrigin, Vector2.down,
                    blinkGroundSearchDepth, groundMask);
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
            IDamageable damageable = Target.GetComponent<IDamageable>();
            damageable?.TakeHit(new HitInfo(0f, direction, pushKnockback, this));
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
            Vector2 direction = (TargetPosition - origin).normalized;
            Projectile projectile = Instantiate(projectilePrefab, origin + direction * .6f, Quaternion.identity);
            projectile.Initialize(Tuning.projectile, direction, this);
        }
    }
}
