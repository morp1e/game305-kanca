using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Ev noktasında süzülen ve oyuncuya güvenli biçimde dalan düşman.</summary>
    public class FlyerBrain : EnemyBrain
    {
        readonly RaycastHit2D[] castHits = new RaycastHit2D[8];
        Vector2 diveTarget;

        public override float RecoveryDuration => Tuning != null
            ? Vector2.Distance(transform.position, Home) / Mathf.Max(0.01f, Tuning.moveSpeed)
            : 0f;

        protected override void TickState()
        {
            switch (State)
            {
                case EnemyState.Patrol:
                    if (Tuning.patrolRange <= StationaryPatrolRangeThreshold)
                    {
                        Body.linearVelocity = Vector2.zero;
                        break;
                    }
                    Vector2 hover = Home + Vector2.up * FlyerMath.HoverOffset(
                        Time.time, Tuning.hoverAmplitude, Tuning.hoverFrequency);
                    MoveSafelyToward(hover, Tuning.moveSpeed);
                    if (CanSeePlayer()) ChangeState(EnemyState.Notice, "Subclass state action");
                    break;
                case EnemyState.Notice:
                    FaceTarget();
                    Body.linearVelocity = Vector2.zero;
                    ChangeState(EnemyState.Telegraph, "Subclass state action");
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    Body.linearVelocity = Vector2.zero;
                    if (StateTime >= Tuning.telegraphDuration)
                    {
                        diveTarget = TargetPosition;
                        ChangeState(EnemyState.Attack, "Subclass state action");
                    }
                    break;
                case EnemyState.Attack:
                    if (FlyerMath.ShouldEndDive(transform.position, diveTarget,
                            StateTime, Tuning.attackDuration))
                    {
                        Body.linearVelocity = Vector2.zero;
                        ChangeState(EnemyState.Recover, "Subclass state action");
                        break;
                    }

                    MoveSafelyToward(diveTarget, Tuning.chaseSpeed);
                    if (Mathf.Abs(Body.linearVelocity.x) > .01f)
                        Facing = Body.linearVelocity.x > 0f ? 1 : -1;
                    break;
                case EnemyState.Recover:
                    MoveSafelyToward(Home, Tuning.moveSpeed);
                    if (HasTarget) FaceTarget();
                    else if (Mathf.Abs(Body.linearVelocity.x) > .01f)
                        Facing = Body.linearVelocity.x > 0f ? 1 : -1;
                    if (Vector2.Distance(transform.position, Home) < .2f)
                    {
                        Body.linearVelocity = Vector2.zero;
                        ChangeState(EnemyState.Patrol, "Subclass state action");
                    }
                    break;
                case EnemyState.Chase:
                    ChangeState(EnemyState.Patrol, "Subclass state action");
                    break;
            }
        }

        void MoveSafelyToward(Vector2 destination, float speed)
        {
            Vector2 delta = destination - (Vector2)transform.position;
            if (delta.sqrMagnitude <= .0001f || speed <= 0f)
            {
                Body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 direction = delta.normalized;
            float distance = Mathf.Min(speed * Time.fixedDeltaTime, delta.magnitude);
            Collider2D ownCollider = GetComponent<Collider2D>();
            int groundMask = LayerMask.GetMask("Ground");
            if (ownCollider != null)
            {
                ContactFilter2D filter = new ContactFilter2D();
                filter.SetLayerMask(groundMask);
                filter.useTriggers = false;
                int hitCount = ownCollider.Cast(direction, filter, castHits, distance + .02f);
                for (int i = 0; i < hitCount; i++)
                {
                    if (castHits[i].collider == null) continue;
                    distance = Mathf.Min(distance, Mathf.Max(0f, castHits[i].distance - .02f));
                }
            }

            Body.linearVelocity = distance <= .001f
                ? Vector2.zero
                : direction * Mathf.Min(speed, distance / Time.fixedDeltaTime);
        }
    }
}
