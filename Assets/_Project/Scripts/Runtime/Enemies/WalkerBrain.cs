using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Kenarda duran, oyuncuya mesafeye göre yaklaşan ve hücum eden düşman.</summary>
    public class WalkerBrain : EnemyBrain
    {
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
                noticeWait = WalkerMath.VaryDuration(Tuning.noticeWaitDuration, Tuning.timingVariation, NextVariation());
            else if (state == EnemyState.Recover)
                recoveryWait = WalkerMath.VaryDuration(Tuning.recoverDuration, Tuning.timingVariation, NextVariation());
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
                    WalkerBehavior noticeBehavior = WalkerMath.DecideBehavior(noticeDistance,
                        Tuning.attackRange, Tuning.tooCloseDistance);
                    if (noticeBehavior == WalkerBehavior.Chase)
                    {
                        ChangeState(EnemyState.Chase, "Subclass state action");
                        break;
                    }
                    if (noticeBehavior == WalkerBehavior.Backstep)
                    {
                        backstepRemaining = Tuning.backstepDuration;
                        backstepConsumed = true;
                        ChangeState(EnemyState.Chase, "Subclass state action");
                        break;
                    }
                    if (StateTime >= noticeWait)
                        ChangeState(EnemyState.Telegraph, "Subclass state action");
                    break;
                case EnemyState.Telegraph:
                    FaceTarget();
                    SetHorizontal(0f);
                    if (StateTime >= Tuning.telegraphDuration)
                        ChangeState(EnemyState.Attack, "Subclass state action");
                    break;
                case EnemyState.Attack:
                    TickAttack();
                    break;
                case EnemyState.Recover:
                    SetHorizontal(0f);
                    if (StateTime >= recoveryWait)
                    {
                        if (HasTarget && CanSeePlayer() && DistanceToTarget() <= Tuning.tooCloseDistance)
                        {
                            backstepRemaining = Tuning.backstepDuration;
                            backstepConsumed = true;
                        }
                        ChangeState(EnemyState.Chase, "Subclass state action");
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
            WalkerBehavior behavior = WalkerMath.DecideBehavior(distance, Tuning.attackRange, Tuning.tooCloseDistance);
            if (distance > Tuning.tooCloseDistance)
                backstepConsumed = false;
            if (backstepRemaining <= 0f && behavior == WalkerBehavior.Backstep && !backstepConsumed)
            {
                backstepRemaining = Tuning.backstepDuration;
                backstepConsumed = true;
            }
            if (backstepRemaining > 0f)
            {
                TickBackstep();
                return;
            }
            if (WalkerMath.ShouldPositionForAttack(distance, Tuning.attackRange,
                    Tuning.tooCloseDistance))
            {
                SetHorizontal(0f);
                ChangeState(EnemyState.Notice, "Subclass state action");
                return;
            }

            int direction = Math.Sign(TargetPosition.x - transform.position.x);
            if (direction == 0 || !HasClearGroundAndWall(direction))
            {
                SetHorizontal(0f);
                return;
            }
            SetHorizontal(Tuning.moveSpeed * Tuning.chaseSpeedMultiplier);
        }

        void TickBackstep()
        {
            FaceTarget();
            backstepRemaining = Mathf.Max(0f, backstepRemaining - Time.fixedDeltaTime);
            int direction = -Facing;
            if (HasClearGroundAndWall(direction))
                Body.linearVelocity = new Vector2(direction * Tuning.backstepSpeed, Body.linearVelocity.y);
            else
                SetHorizontal(0f);
        }

        void TickAttack()
        {
            if (WalkerMath.ShouldEndAttack(transform.position.x, TargetPosition.x, Facing,
                    Tuning.attackOvershoot, StateTime, Tuning.attackDuration, HasTarget))
            {
                SetHorizontal(0f);
                ChangeState(EnemyState.Recover, "Subclass state action");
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
                bounds.center.x + direction * (bounds.extents.x + Tuning.patrolGroundInset),
                bounds.min.y + Tuning.patrolGroundInset);
            float probeWidth = Mathf.Max(Tuning.probeMinWidth, bounds.size.x * Tuning.probeWidthRatio);
            Vector2 probeSize = new Vector2(probeWidth, Tuning.probeHeight);
            bool wallAhead = Physics2D.BoxCast(wallOrigin, probeSize, 0f,
                Vector2.right * direction, Tuning.patrolWallProbeDistance, Tuning.groundLayers).collider != null;
            bool groundAhead = Physics2D.BoxCast(edgeOrigin, probeSize, 0f,
                Vector2.down, Tuning.patrolGroundProbeDistance, Tuning.groundLayers).collider != null;
            return !wallAhead && groundAhead;
        }

        float DistanceToTarget() => Vector2.Distance(transform.position, TargetPosition);

        float NextVariation() => (float)(random.NextDouble() * 2.0 - 1.0);
    }
}
