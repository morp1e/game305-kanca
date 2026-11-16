using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Kenarda duran, oyuncuya mesafeye göre yaklaşan ve hücum eden düşman.</summary>
    public class WalkerBrain : EnemyBrain
    {
        [SerializeField, Min(0f)] float attackRange = 4f;
        [SerializeField, Min(0f)] float tooCloseDistance = 1.2f;
        [SerializeField, Min(0f)] float chaseSpeedMultiplier = 1.3f;
        [SerializeField, Min(0f)] float backstepDuration = .25f;
        [SerializeField, Min(0f)] float backstepSpeed = 2f;
        [SerializeField, Min(0f)] float noticeWaitDuration = .15f;
        [SerializeField, Range(0f, 1f)] float timingVariation = .2f;
        [SerializeField, Min(0f)] float attackOvershoot = .25f;

        System.Random random = new System.Random();
        float noticeWait;
        float recoveryWait;
        float backstepRemaining;
        bool backstepConsumed;

        public override float RecoveryDuration => State == EnemyState.Recover
            ? recoveryWait
            : base.RecoveryDuration;

        /// <summary>Tohum verilerek davranışın zaman sapmaları deterministik yapılabilir.</summary>
        public void SetRandomSeed(int seed)
        {
            random = new System.Random(seed);
        }

        protected override void OnStateChanged(EnemyState state)
        {
            base.OnStateChanged(state);
            if (state == EnemyState.Notice)
                noticeWait = WalkerMath.VaryDuration(noticeWaitDuration, timingVariation, NextVariation());
            else if (state == EnemyState.Recover)
                recoveryWait = WalkerMath.VaryDuration(Tuning.recoverDuration, timingVariation, NextVariation());
        }

        protected override void TickState()
        {
            switch (State)
            {
                case EnemyState.Patrol:
                    GroundOrWallAhead();
                    SetHorizontal(Tuning.moveSpeed);
                    break;
                case EnemyState.Notice:
                    FaceTarget();
                    SetHorizontal(0f);
                    if (!HasTarget || !CanSeePlayer())
                        break;
                    float noticeDistance = DistanceToTarget();
                    if (noticeDistance > attackRange)
                    {
                        ChangeState(EnemyState.Chase);
                        break;
                    }
                    if (noticeDistance <= tooCloseDistance)
                    {
                        backstepRemaining = backstepDuration;
                        backstepConsumed = true;
                        ChangeState(EnemyState.Chase);
                        break;
                    }
                    if (StateTime >= noticeWait)
                        ChangeState(EnemyState.Telegraph);
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    SetHorizontal(0f);
                    if (StateTime >= Tuning.telegraphDuration)
                        ChangeState(EnemyState.Attack);
                    break;
                case EnemyState.Attack:
                    TickAttack();
                    break;
                case EnemyState.Recover:
                    SetHorizontal(0f);
                    if (StateTime >= recoveryWait)
                    {
                        if (HasTarget && CanSeePlayer() && DistanceToTarget() <= tooCloseDistance)
                        {
                            backstepRemaining = backstepDuration;
                            backstepConsumed = true;
                        }
                        ChangeState(EnemyState.Chase);
                    }
                    break;
                case EnemyState.Chase:
                    TickChase();
                    break;
            }
        }

        void TickChase()
        {
            if (!HasTarget || !CanSeePlayer())
            {
                SetHorizontal(0f);
                return;
            }

            FaceTarget();
            float distance = DistanceToTarget();
            WalkerBehavior behavior = WalkerMath.DecideBehavior(distance, attackRange, tooCloseDistance);
            if (distance > tooCloseDistance)
                backstepConsumed = false;
            if (backstepRemaining <= 0f && behavior == WalkerBehavior.Backstep && !backstepConsumed)
            {
                backstepRemaining = backstepDuration;
                backstepConsumed = true;
            }
            if (backstepRemaining > 0f)
            {
                TickBackstep();
                return;
            }
            if (behavior == WalkerBehavior.Attack)
            {
                SetHorizontal(0f);
                ChangeState(EnemyState.Notice);
                return;
            }

            int direction = Math.Sign(TargetPosition.x - transform.position.x);
            if (direction == 0 || !HasClearGroundAndWall(direction))
            {
                SetHorizontal(0f);
                return;
            }
            SetHorizontal(Tuning.moveSpeed * chaseSpeedMultiplier);
        }

        void TickBackstep()
        {
            FaceTarget();
            backstepRemaining = Mathf.Max(0f, backstepRemaining - Time.fixedDeltaTime);
            int direction = -Facing;
            if (HasClearGroundAndWall(direction))
                Body.linearVelocity = new Vector2(direction * backstepSpeed, Body.linearVelocity.y);
            else
                SetHorizontal(0f);
        }

        void TickAttack()
        {
            if (WalkerMath.ShouldEndAttack(transform.position.x, TargetPosition.x, Facing,
                    attackOvershoot, StateTime, Tuning.attackDuration, HasTarget))
            {
                SetHorizontal(0f);
                ChangeState(EnemyState.Recover);
                return;
            }

            int direction = Facing;
            if (!HasClearGroundAndWall(direction))
            {
                SetHorizontal(0f);
                return;
            }
            Body.linearVelocity = new Vector2(Facing * Tuning.chaseSpeed, Body.linearVelocity.y);
        }

        bool HasClearGroundAndWall(int direction)
        {
            Collider2D ownCollider = GetComponent<Collider2D>();
            Bounds bounds = ownCollider != null
                ? ownCollider.bounds
                : new Bounds(transform.position, Vector3.one);
            Vector2 wallOrigin = bounds.center;
            Vector2 edgeOrigin = new Vector2(
                bounds.center.x + direction * (bounds.extents.x + .05f),
                bounds.min.y + .05f);
            int groundMask = LayerMask.GetMask("Ground");
            bool wallAhead = Physics2D.Raycast(wallOrigin, Vector2.right * direction, .15f, groundMask).collider != null;
            bool groundAhead = Physics2D.Raycast(edgeOrigin, Vector2.down, .15f, groundMask).collider != null;
            return !wallAhead && groundAhead;
        }

        float DistanceToTarget() => Vector2.Distance(transform.position, TargetPosition);

        float NextVariation() => (float)(random.NextDouble() * 2.0 - 1.0);
    }
}
