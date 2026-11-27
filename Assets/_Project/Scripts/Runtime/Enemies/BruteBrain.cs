using UnityEngine;
namespace Game.Enemies
{
    /// <summary>Ağır düşman. Kalkanı yalnız ön taraftan gelen vuruşları durdurur.</summary>
    public class BruteBrain : EnemyBrain
    {
        float attackHitboxRemaining;
        float cooldownRemaining;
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
                    FaceTarget();
                    SetHorizontal(0f);
                    if (StateTime >= Tuning.noticeWaitDuration) ChangeState(EnemyState.Chase);
                    break;
                case EnemyState.Chase:
                    FaceTarget();
                    if (IsInAttackRange() && cooldownRemaining <= 0f)
                    {
                        SetHorizontal(0f);
                        ChangeState(EnemyState.Telegraph);
                        break;
                    }
                    if (!GroundOrWallAhead(false)) SetHorizontal(0f);
                    else SetHorizontal(Tuning.chaseSpeed);
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    SetHorizontal(0f);
                    if (StateTime >= Tuning.telegraphDuration)
                    {
                        attackHitboxRemaining = Tuning.attackDuration;
                        cooldownRemaining = Tuning.attackCooldown;
                        ChangeState(EnemyState.Attack);
                    }
                    break;
                case EnemyState.Attack:
                    SetHorizontal(0f);
                    attackHitboxRemaining -= Time.fixedDeltaTime;
                    HitPlayerInFront();
                    if (attackHitboxRemaining <= 0f) ChangeState(EnemyState.Recover);
                    break;
                case EnemyState.Recover:
                    SetHorizontal(0f);
                    if (StateTime >= Tuning.recoverDuration)
                        ChangeState(CanSeePlayer() ? EnemyState.Chase : EnemyState.Patrol);
                    break;
            }
        }

        bool IsInAttackRange()
        {
            if (!HasTarget) return false;
            float distance = Mathf.Abs(TargetPosition.x - transform.position.x);
            float range = BruteLogic.EffectiveAttackRange(Tuning.attackRange,
                Tuning.attackBoxForward, Tuning.attackBoxSize);
            return BruteLogic.CanStartAttack(distance, range, cooldownRemaining);
        }
        void HitPlayerInFront()
        {
            if (!HasTarget) return;
            Vector2 center = (Vector2)transform.position + Vector2.right * Facing * Tuning.attackBoxForward;
            if (Physics2D.OverlapBox(center, Tuning.attackBoxSize, 0f, LayerMask.GetMask("Player")) == null) return;
            var damageable = Target.GetComponent<Game.Combat.IDamageable>();
            damageable?.TakeHit(new Game.Combat.HitInfo(Tuning.attackDamage, Vector2.right * Facing, 0f, this));
        }
    }
}
