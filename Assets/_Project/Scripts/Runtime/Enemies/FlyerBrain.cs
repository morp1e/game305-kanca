using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Ev noktasında süzülen ve oyuncuya güvenli biçimde dalan düşman.</summary>
    public class FlyerBrain : EnemyBrain
    {
        readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
        Collider2D bodyCollider;
        Vector2 diveTarget;
        Vector2 lastReturnPosition;
        float returnBlockedTime;
        float searchBlockedTime;
        bool returnStoppedAtBlockage;
        int followSide = 1;
        int followAlternative;
        float followBlockedTime;
        float nextFollowRetry;
        float nextSideChange;
        float nextFacingChange;
        float nextAttackAllowed;
        bool followWasBlocked;

        public override float RecoveryDuration => base.RecoveryDuration;

        protected override Vector2 ReturnTarget() => Home;
        protected override bool HasExceededLeash => HasTarget
            ? Vector2.Distance(TargetPosition, Home) > Tuning.leashDistance
            : base.HasExceededLeash;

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
            else if (state == EnemyState.Chase)
            {
                followSide = transform.position.x >= TargetPosition.x ? 1 : -1;
                followAlternative = 0;
                followBlockedTime = 0f;
                followWasBlocked = false;
                nextFollowRetry = Time.time + Tuning.flyerFollowRetryInterval;
                nextSideChange = Time.time + 1f;
                nextFacingChange = Time.time + 1f;
            }
            else if (state == EnemyState.Attack)
            {
                nextAttackAllowed = Time.time + Tuning.attackCooldown;
            }
            else if (state == EnemyState.Search)
            {
                searchBlockedTime = 0f;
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
            followBlockedTime = 0f;
            followAlternative = 0;
            followWasBlocked = false;
            if (Contact != null) Contact.Suppressed = true;
        }

        protected override void FixedUpdate()
        {
            if (State == EnemyState.Search && Tuning != null && bodyCollider != null)
            {
                Vector2 delta = LastSeenPosition - (Vector2)transform.position;
                if (delta.magnitude > Tuning.searchArrivalTolerance)
                {
                    Vector2 desired = delta.normalized * Tuning.moveSpeed;
                    Vector2 safe = CastVelocity(desired);
                    if (safe.sqrMagnitude + .0001f < desired.sqrMagnitude)
                    {
                        searchBlockedTime += Time.fixedDeltaTime;
                        if (searchBlockedTime >= Tuning.flyerReturnBlockedTimeout)
                            ChangeState(EnemyState.Return, "Flyer search path blocked");
                    }
                    else searchBlockedTime = 0f;
                }
                else searchBlockedTime = 0f;
            }
            else searchBlockedTime = 0f;

            base.FixedUpdate();
        }

        protected override void TickState()
        {
            switch (State)
            {
                case EnemyState.Patrol:
                    if (Tuning.patrolRange <= Tuning.stationaryPatrolRangeThreshold)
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
                    ApplyLocomotion(Vector2.zero);
                    if (StateTime >= Tuning.recoverDuration)
                    {
                        ChangeState(EnemyState.Chase, "Flyer recover completed; follow target");
                    }
                    break;
                case EnemyState.Chase:
                    TickFollow();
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
                    if (returnBlockedTime >= Tuning.flyerReturnBlockedTimeout)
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

        void TickFollow()
        {
            Vector2 playerPosition = TargetPosition;
            followSide = FlyerMath.SelectFollowSide(transform.position.x, playerPosition.x,
                followSide, Tuning.flyerFollowSideHysteresis, Time.time >= nextSideChange);
            if (Time.time >= nextSideChange) nextSideChange = Time.time + 1f;

            Vector2 destination = playerPosition + FlyerMath.FollowOffset(followSide,
                followAlternative, Tuning.flyerFollowSideOffset, Tuning.flyerFollowHeight);
            Vector2 delta = destination - (Vector2)transform.position;
            if (delta.sqrMagnitude > .0001f)
            {
                Vector2 desired = delta.normalized * Tuning.moveSpeed;
                Vector2 safe = CastVelocity(desired);
                ApplyLocomotion(safe);
                if (safe.sqrMagnitude + .0001f < desired.sqrMagnitude)
                {
                    followWasBlocked = true;
                    followBlockedTime += Time.fixedDeltaTime;
                    if (Time.time >= nextFollowRetry)
                    {
                        followAlternative++;
                        nextFollowRetry = Time.time + Tuning.flyerFollowRetryInterval;
                    }
                    if (followAlternative >= 4 && followBlockedTime >= Tuning.flyerFollowBlockedTimeout)
                        ChangeState(EnemyState.Search, "Flyer follow alternatives blocked");
                }
                else
                {
                    followWasBlocked = false;
                    followBlockedTime = 0f;
                    followAlternative = 0;
                }
            }
            else
            {
                ApplyLocomotion(Vector2.zero);
                followWasBlocked = false;
                followBlockedTime = 0f;
                followAlternative = 0;
            }

            if (Mathf.Abs(delta.x) > .1f && Time.time >= nextFacingChange)
            {
                Facing = delta.x > 0f ? 1 : -1;
                nextFacingChange = Time.time + 1f;
            }
            if (!followWasBlocked && delta.magnitude <= Tuning.flyerFollowArrivalTolerance &&
                Time.time >= nextAttackAllowed)
            {
                ChangeState(EnemyState.Telegraph, "Flyer reached follow position; attack ready");
            }
        }

        Vector2 CastVelocity(Vector2 desiredVelocity)
        {
            if (bodyCollider == null || desiredVelocity.sqrMagnitude <= .0001f)
                return desiredVelocity;

            float stepDistance = desiredVelocity.magnitude * Time.fixedDeltaTime;
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(Tuning.groundLayers);
            filter.useTriggers = false;
            int hitCount = bodyCollider.Cast(desiredVelocity.normalized, filter, castHits, stepDistance + Tuning.flyerCastSkin);
            float allowedDistance = stepDistance;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = castHits[i];
                if (hit.collider == null || Vector2.Dot(desiredVelocity, hit.normal) >= 0f) continue;
                allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance - Tuning.flyerCastSkin));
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
