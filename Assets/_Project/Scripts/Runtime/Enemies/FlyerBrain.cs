using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Ev noktasında süzülen ve oyuncuya güvenli biçimde dalan düşman.</summary>
    public class FlyerBrain : EnemyBrain
    {
        const float CastSkin = .02f;
        const float ReturnBlockedTimeout = .75f;
        readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
        Collider2D bodyCollider;
        Vector2 diveTarget;
        Vector2 lastReturnPosition;
        float returnBlockedTime;
        bool returnStoppedAtBlockage;

        public override float RecoveryDuration => Tuning != null
            ? Vector2.Distance(transform.position, Home) / Mathf.Max(.01f, Tuning.moveSpeed)
            : 0f;

        protected override Vector2 ReturnTarget() => Home;

        protected override bool HasReachedReturnTarget() =>
            Vector2.Distance(transform.position, Home) <= Tuning.searchArrivalTolerance;

        protected override void Awake()
        {
            base.Awake();
            bodyCollider = GetComponent<Collider2D>();
            Contact.Suppressed = true;
            lastReturnPosition = transform.position;
        }

        protected override void OnStateEnter(EnemyState state, EnemyState previous)
        {
            if (state == EnemyState.Telegraph)
            {
                diveTarget = TargetPosition;
            }
            else if (state == EnemyState.Return)
            {
                returnBlockedTime = 0f;
                returnStoppedAtBlockage = false;
                lastReturnPosition = transform.position;
            }
        }

        protected override void OnStateChanged(EnemyState state)
        {
            Contact.Suppressed = state != EnemyState.Attack;
        }

        protected override void OnBrainReset()
        {
            returnBlockedTime = 0f;
            returnStoppedAtBlockage = false;
            if (Contact != null) Contact.Suppressed = true;
        }

        protected override void TickState()
        {
            switch (State)
            {
                case EnemyState.Patrol:
                    if (Tuning.patrolRange <= StationaryPatrolRangeThreshold)
                    {
                        ApplyLocomotion(Vector2.zero);
                        break;
                    }
                    Vector2 hover = Home + Vector2.up * FlyerMath.HoverOffset(
                        Time.time, Tuning.hoverAmplitude, Tuning.hoverFrequency);
                    MoveSafelyToward(hover, Tuning.moveSpeed);
                    break;
                case EnemyState.Notice:
                    FaceTarget();
                    ApplyLocomotion(Vector2.zero);
                    ChangeState(EnemyState.Telegraph, "Subclass state action");
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    ApplyLocomotion(Vector2.zero);
                    if (StateTime >= Tuning.telegraphDuration)
                        ChangeState(EnemyState.Attack, "Subclass state action");
                    break;
                case EnemyState.Attack:
                    if (FlyerMath.ShouldEndDive(transform.position, diveTarget,
                            StateTime, Tuning.attackDuration))
                    {
                        ApplyLocomotion(Vector2.zero);
                        ChangeState(EnemyState.Recover, "Subclass state action");
                        break;
                    }

                    MoveSafelyToward(diveTarget, Tuning.chaseSpeed);
                    FaceVelocity();
                    break;
                case EnemyState.Recover:
                    MoveSafelyToward(Home, Tuning.moveSpeed);
                    FaceVelocity();
                    if (Vector2.Distance(transform.position, Home) < Tuning.searchArrivalTolerance)
                    {
                        ApplyLocomotion(Vector2.zero);
                        ChangeState(EnemyState.Patrol, "Subclass state action");
                    }
                    break;
                case EnemyState.Chase:
                    ChangeState(EnemyState.Patrol, "Subclass state action");
                    break;
            }
        }

        protected override void ApplyLocomotion(Vector2 desiredVelocity)
        {
            Vector2 safeVelocity = CastVelocity(desiredVelocity);
            if ((State == EnemyState.Return || State == EnemyState.Recover) && desiredVelocity.sqrMagnitude > .0001f)
            {
                if (Vector2.Distance(transform.position, lastReturnPosition) > Tuning.searchArrivalTolerance)
                {
                    lastReturnPosition = transform.position;
                    returnBlockedTime = 0f;
                    returnStoppedAtBlockage = false;
                }
                else if (safeVelocity.sqrMagnitude < .0001f)
                {
                    returnBlockedTime += Time.fixedDeltaTime;
                    if (returnBlockedTime >= ReturnBlockedTimeout)
                    {
                        if (State == EnemyState.Recover)
                            ChangeState(EnemyState.Return, "Flyer recover path blocked");
                        else
                            returnStoppedAtBlockage = true;
                    }
                }
                else
                {
                    returnBlockedTime = 0f;
                    returnStoppedAtBlockage = false;
                }

                if (returnStoppedAtBlockage) safeVelocity = Vector2.zero;
            }
            else if (State != EnemyState.Return && State != EnemyState.Recover)
            {
                returnBlockedTime = 0f;
                returnStoppedAtBlockage = false;
            }

            Body.linearVelocity = safeVelocity;
        }

        void MoveSafelyToward(Vector2 destination, float speed)
        {
            Vector2 delta = destination - (Vector2)transform.position;
            if (delta.sqrMagnitude <= .0001f || speed <= 0f)
            {
                ApplyLocomotion(Vector2.zero);
                return;
            }
            ApplyLocomotion(delta.normalized * speed);
        }

        Vector2 CastVelocity(Vector2 desiredVelocity)
        {
            if (bodyCollider == null || desiredVelocity.sqrMagnitude <= .0001f)
                return desiredVelocity;

            float stepDistance = desiredVelocity.magnitude * Time.fixedDeltaTime;
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(Tuning.groundLayers);
            filter.useTriggers = false;
            int hitCount = bodyCollider.Cast(desiredVelocity.normalized, filter, castHits, stepDistance + CastSkin);
            float allowedDistance = stepDistance;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = castHits[i];
                if (hit.collider == null || Vector2.Dot(desiredVelocity, hit.normal) >= 0f) continue;
                allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance - CastSkin));
            }

            return allowedDistance <= 0f
                ? Vector2.zero
                : desiredVelocity.normalized * Mathf.Min(desiredVelocity.magnitude, allowedDistance / Time.fixedDeltaTime);
        }

        void FaceVelocity()
        {
            if (Mathf.Abs(Body.linearVelocity.x) > .01f)
                Facing = Body.linearVelocity.x > 0f ? 1 : -1;
        }
    }
}
