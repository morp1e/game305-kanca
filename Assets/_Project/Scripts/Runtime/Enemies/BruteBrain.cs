using UnityEngine;
using Game.Visual;
namespace Game.Enemies
{
    /// <summary>Ağır düşman. Kalkanı yalnız ön taraftan gelen vuruşları durdurur.</summary>
    public class BruteBrain : EnemyBrain
    {
        float attackHitEventRemaining;
        float cooldownRemaining;
        bool attackHitConsumed;
        bool attackUsesFrameEvent;
        int pendingFacing;
        float turnAroundRemaining;
        EnemyAnimator enemyAnimator;

        protected override void Awake()
        {
            base.Awake();
            enemyAnimator = GetComponent<EnemyAnimator>();
        }

        void OnEnable()
        {
            if (enemyAnimator != null) enemyAnimator.FrameEvent += HandleFrameEvent;
        }

        protected override void OnDisable()
        {
            if (enemyAnimator != null) enemyAnimator.FrameEvent -= HandleFrameEvent;
            base.OnDisable();
        }
        protected override void TickState()
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.fixedDeltaTime);
            switch (State)
            {
                case EnemyState.Patrol:
                    if (!GroundOrWallAhead()) SetHorizontal(0f);
                    else SetHorizontal(Tuning.moveSpeed);
                    break;
                case EnemyState.Notice:
                    FaceTargetWithDelay();
                    SetHorizontal(0f);
                    if (StateTime >= Tuning.noticeWaitDuration) ChangeState(EnemyState.Chase, "Subclass state action");
                    break;
                case EnemyState.Chase:
                    FaceTargetWithDelay();
                    BruteLogic.ChaseDecision decision = GetChaseDecision();
                    if (decision == BruteLogic.ChaseDecision.Attack)
                    {
                        SetHorizontal(0f);
                        FaceTargetWithDelay();
                        ChangeState(EnemyState.Telegraph, "Subclass state action");
                        break;
                    }
                    if (decision == BruteLogic.ChaseDecision.HoldForCooldown)
                    {
                        SetHorizontal(0f);
                        break;
                    }
                    if (!CanAdvanceOnGround()) SetHorizontal(0f);
                    else SetHorizontal(Tuning.chaseSpeed);
                    break;
                case EnemyState.Telegraph:
                    SetHorizontal(0f);
                    if (StateTime >= Tuning.telegraphDuration)
                    {
                        attackHitConsumed = false;
                        bool hasFrameTime = EnemyAnimator.TryGetFrameEventTime(Tuning.visualSet, "attack",
                            Tuning.attackDuration, out attackHitEventRemaining);
                        attackUsesFrameEvent = hasFrameTime && enemyAnimator != null && enemyAnimator.CanReceiveFrameEvents("attack");
                        if (!hasFrameTime) attackHitEventRemaining = Tuning.attackDuration;
                        ChangeState(EnemyState.Attack, "Subclass state action");
                    }
                    break;
                case EnemyState.Attack:
                    SetHorizontal(0f);
                    if (!attackUsesFrameEvent && !attackHitConsumed)
                    {
                        attackHitEventRemaining -= Time.fixedDeltaTime;
                        if (attackHitEventRemaining <= 0f) ResolveAttackFrame();
                    }
                    if (StateTime >= Tuning.attackDuration) ChangeState(EnemyState.Recover, "Subclass state action");
                    break;
                case EnemyState.Recover:
                    SetHorizontal(0f);
                    FaceTargetWithDelay();
                    if (StateTime >= Tuning.recoverDuration)
                    {
                        cooldownRemaining = Tuning.attackCooldown;
                        ChangeState(CanSeePlayer() ? EnemyState.Chase : EnemyState.Patrol, "Recover complete");
                    }
                    break;
            }
        }

        protected override void OnStateChanged(EnemyState state)
        {
            if (state == EnemyState.Hurt || state == EnemyState.Stunned || state == EnemyState.Pulled || state == EnemyState.Dead)
            {
                attackHitConsumed = false;
                attackUsesFrameEvent = false;
                attackHitEventRemaining = 0f;
                pendingFacing = 0;
                turnAroundRemaining = 0f;
            }
        }

        void FaceTargetWithDelay()
        {
            if (!HasTarget) return;
            int desired = TargetPosition.x >= transform.position.x ? 1 : -1;
            if (desired == Facing)
            {
                pendingFacing = 0;
                turnAroundRemaining = 0f;
                return;
            }
            if (pendingFacing != desired)
            {
                pendingFacing = desired;
                turnAroundRemaining = Tuning != null ? Tuning.turnAroundDelay : .35f;
            }
            turnAroundRemaining = Mathf.Max(0f, turnAroundRemaining - Time.fixedDeltaTime);
            if (turnAroundRemaining <= 0f)
            {
                Facing = desired;
                pendingFacing = 0;
            }
        }

        public override bool BlocksHit(Game.Combat.HitInfo hit)
        {
            if (pendingFacing != 0 && turnAroundRemaining > 0f)
            {
                Vector2 attacker = hit.Source is Component component
                    ? component.transform.position
                    : (Vector2)transform.position - hit.Direction;
                if (Mathf.Sign(attacker.x - transform.position.x) == pendingFacing) return false;
            }
            return base.BlocksHit(hit);
        }

        BruteLogic.ChaseDecision GetChaseDecision()
        {
            if (!HasTarget) return BruteLogic.ChaseDecision.Approach;

            Collider2D bruteCollider = GetComponent<Collider2D>();
            Collider2D targetCollider = Target.GetComponent<Collider2D>();
            Bounds bruteBounds = bruteCollider != null
                ? bruteCollider.bounds
                : new Bounds(transform.position, Vector3.one);
            Bounds targetBounds = targetCollider != null
                ? targetCollider.bounds
                : new Bounds(TargetPosition, Vector3.zero);

            float edgeDistance = Facing > 0
                ? targetBounds.min.x - bruteBounds.max.x
                : bruteBounds.min.x - targetBounds.max.x;
            float boxHalfHeight = Mathf.Max(0f, Tuning.attackBoxSize.y) * .5f;
            float boxMinY = transform.position.y - boxHalfHeight;
            float boxMaxY = transform.position.y + boxHalfHeight;
            bool targetOverlapsAttackHeight = targetBounds.max.y >= boxMinY && targetBounds.min.y <= boxMaxY;

            return BruteLogic.DecideChase(edgeDistance, Tuning.attackRange,
                Tuning.attackBoxForward, Tuning.attackBoxSize, bruteBounds.size.x,
                targetBounds.size.x, Tuning.preferredSpacing, targetOverlapsAttackHeight,
                cooldownRemaining);
        }

        protected override void OnBrainReset()
        {
            attackHitEventRemaining = 0f;
            attackHitConsumed = false;
            attackUsesFrameEvent = false;
            cooldownRemaining = 0f;
            pendingFacing = 0;
            turnAroundRemaining = 0f;
        }
        void HandleFrameEvent(string clipName)
        {
            if (clipName == "attack" && State == EnemyState.Attack) ResolveAttackFrame();
        }

        void ResolveAttackFrame()
        {
            SetHorizontal(0f);
            if (attackHitConsumed) return;
            attackHitConsumed = true;
            if (!HasTarget) return;
            Vector2 center = (Vector2)transform.position + Vector2.right * Facing * Tuning.attackBoxForward;
            if (Physics2D.OverlapBox(center, Tuning.attackBoxSize, 0f, LayerMask.GetMask("Player")) == null) return;
            var damageable = Target.GetComponent<Game.Combat.IDamageable>();
            damageable?.TakeHit(new Game.Combat.HitInfo(Tuning.attackDamage, Vector2.right * Facing, 0f, this));
        }
    }
}
