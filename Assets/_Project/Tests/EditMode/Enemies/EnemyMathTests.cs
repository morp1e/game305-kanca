using Game.Enemies;
using NUnit.Framework;
using UnityEngine;
namespace Game.Tests
{
    public class EnemyMathTests
    {
        public enum PatrolTurnLayout
        {
            RightBoundary,
            LeftBoundary,
            OutsideBoundary,
            BoundaryThenWall,
            BoundaryThenEdge,
            TwoWalls,
            TwoEdges,
            ZeroRange,
            HomeOutsideRange,
            LowSpeed
        }

        readonly struct PatrolSimulationResult
        {
            public readonly float[] turnPositions;
            public readonly bool movementWasBlocked;

            public PatrolSimulationResult(float[] turnPositions, bool movementWasBlocked)
            {
                this.turnPositions = turnPositions;
                this.movementWasBlocked = movementWasBlocked;
            }
        }

        [TestCase(PatrolTurnLayout.RightBoundary)]
        [TestCase(PatrolTurnLayout.LeftBoundary)]
        [TestCase(PatrolTurnLayout.OutsideBoundary)]
        [TestCase(PatrolTurnLayout.BoundaryThenWall)]
        [TestCase(PatrolTurnLayout.BoundaryThenEdge)]
        [TestCase(PatrolTurnLayout.TwoWalls)]
        [TestCase(PatrolTurnLayout.TwoEdges)]
        [TestCase(PatrolTurnLayout.ZeroRange)]
        [TestCase(PatrolTurnLayout.HomeOutsideRange)]
        [TestCase(PatrolTurnLayout.LowSpeed)]
        public void PatrolTurnLockPropertyHoldsAcrossThreeSecondLayouts(PatrolTurnLayout layout)
        {
            const float minTravel = .25f;
            PatrolSimulationResult result = SimulatePatrol(layout, minTravel);
            for (int i = 1; i < result.turnPositions.Length; i++)
            {
                Assert.That(Mathf.Abs(result.turnPositions[i] - result.turnPositions[i - 1]),
                    Is.GreaterThanOrEqualTo(minTravel), $"{layout}: consecutive turns need minTravelBetweenTurns");
            }

            if (result.movementWasBlocked)
                Assert.That(result.turnPositions.Length, Is.LessThanOrEqualTo(1),
                    $"{layout}: a blocked patrol may turn only once");
            if (layout == PatrolTurnLayout.ZeroRange)
                Assert.That(result.turnPositions, Is.Empty, "zero patrol range is a stationary sentry");
        }

        static PatrolSimulationResult SimulatePatrol(PatrolTurnLayout layout, float minTravel)
        {
            const float fixedDelta = .02f;
            const float turnPause = .35f;
            float home = 0f;
            float range = 1f;
            float speed = 1.5f;
            float x = 0f;
            int facing = 1;
            bool movementWasBlocked = false;
            float lastTurnX = 0f;
            bool hasTurned = false;
            float pause = 0f;
            var turns = new System.Collections.Generic.List<float>();

            switch (layout)
            {
                case PatrolTurnLayout.RightBoundary:
                case PatrolTurnLayout.BoundaryThenWall:
                case PatrolTurnLayout.BoundaryThenEdge:
                    x = range;
                    break;
                case PatrolTurnLayout.LeftBoundary:
                    x = -range;
                    facing = -1;
                    break;
                case PatrolTurnLayout.OutsideBoundary:
                    x = range + .2f;
                    break;
                case PatrolTurnLayout.TwoWalls:
                case PatrolTurnLayout.TwoEdges:
                    break;
                case PatrolTurnLayout.ZeroRange:
                    range = 0f;
                    break;
                case PatrolTurnLayout.HomeOutsideRange:
                    home = 3f;
                    facing = -1;
                    break;
                case PatrolTurnLayout.LowSpeed:
                    range = .25f;
                    x = range;
                    speed = .05f;
                    break;
            }

            int steps = Mathf.CeilToInt(3f / fixedDelta);
            for (int step = 0; step < steps; step++)
            {
                pause = Mathf.Max(0f, pause - fixedDelta);
                if (range <= .05f)
                {
                    movementWasBlocked = true;
                    continue;
                }

                bool wall = layout == PatrolTurnLayout.TwoWalls ||
                    (layout == PatrolTurnLayout.BoundaryThenWall && facing < 0);
                bool ground = layout != PatrolTurnLayout.TwoEdges &&
                    !(layout == PatrolTurnLayout.BoundaryThenEdge && facing < 0);
                bool atLimit = facing > 0 ? x - home >= range : x - home <= -range;
                if (wall || !ground || atLimit)
                {
                    if (EnemyBrain.CanTurnDuringPatrol(range, pause, hasTurned, x, lastTurnX, minTravel))
                    {
                        facing *= -1;
                        lastTurnX = x;
                        hasTurned = true;
                        turns.Add(x);
                        pause = turnPause;
                    }
                    else
                    {
                        movementWasBlocked = true;
                    }
                    continue;
                }

                if (pause > 0f)
                    continue;
                x += facing * speed * fixedDelta;
            }

            return new PatrolSimulationResult(turns.ToArray(), movementWasBlocked);
        }

        [Test] public void ShieldBlocksFrontAndAllowsRearHits()
        {
            Assert.That(ShieldMath.IsBlocked(Vector2.right, Vector2.zero, Vector2.right, 120f), Is.True);
            Assert.That(ShieldMath.IsBlocked(Vector2.right, Vector2.zero, Vector2.left, 120f), Is.False);
        }
        [Test] public void WalkerTurnsWhenGroundIsMissingOrWallAhead()
        {
            Assert.That(EnemyMath.ShouldTurnAtEdge(false), Is.True);
            Assert.That(EnemyMath.ShouldTurnAtEdge(true), Is.False);
            Assert.That(EnemyMath.ShouldTurnAtWall(true), Is.True);
            Assert.That(EnemyMath.ShouldTurnAtWall(false), Is.False);
        }
        [Test] public void SearchArrivalUsesHorizontalDistanceOnGroundAndTwoDimensionsInAir()
        {
            Assert.That(EnemyMath.IsSearchPositionReached(new Vector2(.05f, 0f), Vector2.zero, true, 2f, .1f), Is.True);
            Assert.That(EnemyMath.IsSearchPositionReached(new Vector2(0f, .5f), Vector2.zero, true, 2f, .1f), Is.True);
            Assert.That(EnemyMath.IsSearchPositionReached(new Vector2(0f, .5f), Vector2.zero, false, 2f, .1f), Is.False);
            Assert.That(EnemyMath.IsSearchPositionReached(Vector2.one, Vector2.zero, false, 0f, .1f), Is.True);
        }
        [Test] public void SearchLookAlternatesAtConfiguredIntervals()
        {
            Assert.That(EnemyMath.SearchFacing(1, .49f, .5f), Is.EqualTo(1));
            Assert.That(EnemyMath.SearchFacing(1, .5f, .5f), Is.EqualTo(-1));
            Assert.That(EnemyMath.SearchFacing(-1, 1f, .5f), Is.EqualTo(-1));
        }
        [Test] public void SpacingMovesTowardOrAwayAndStopsInsideTolerance()
        {
            Assert.That(EnemyMath.SpacingDirection(new Vector2(6f, 0f), 3.5f, .25f, false, 1), Is.EqualTo(Vector2.right));
            Assert.That(EnemyMath.SpacingDirection(new Vector2(2f, 0f), 3.5f, .25f, false, 1), Is.EqualTo(Vector2.left));
            Assert.That(EnemyMath.SpacingDirection(new Vector2(3.5f, 0f), 3.5f, .25f, false, 1), Is.EqualTo(Vector2.zero));
            Assert.That(EnemyMath.SpacingDirection(new Vector2(0f, 8f), 3.5f, .25f, true, 1).y, Is.EqualTo(1f).Within(.001f));
        }
        [Test] public void AttackTokenWaitersAreGrantedInOrderAndPhasesReleaseTokens()
        {
            Assert.That(EnemyMath.CanGrantAttackToken(0, 2, -1, 0), Is.True);
            Assert.That(EnemyMath.CanGrantAttackToken(1, 2, -1, 0), Is.True);
            Assert.That(EnemyMath.CanGrantAttackToken(2, 2, -1, 0), Is.False);
            Assert.That(EnemyMath.CanGrantAttackToken(1, 2, 0, 2), Is.True);
            Assert.That(EnemyMath.CanGrantAttackToken(1, 2, 1, 2), Is.False);
            Assert.That(EnemyMath.ShouldReleaseAttackToken(EnemyState.Attack, EnemyState.Dead), Is.True);
            Assert.That(EnemyMath.ShouldReleaseAttackToken(EnemyState.Recover, EnemyState.Patrol), Is.True);
            Assert.That(EnemyMath.ShouldReleaseAttackToken(EnemyState.Recover, EnemyState.Attack), Is.False);
            Assert.That(EnemyMath.ShouldReleaseAttackToken(EnemyState.Notice, EnemyState.Hurt), Is.True);
            Assert.That(EnemyMath.ShouldReleaseAttackToken(EnemyState.Notice, EnemyState.Telegraph), Is.False);
            Assert.That(EnemyMath.ShouldReleaseAttackToken(EnemyState.Notice, EnemyState.Wait), Is.False);
        }
        [Test] public void DeflectedProjectileUsesAimDirectionAndScaledSpeed()
        {
            Assert.That(EnemyMath.DeflectDirection(new Vector2(3f, 4f)), Is.EqualTo(new Vector2(.6f, .8f)));
            Assert.That(EnemyMath.DeflectSpeed(6f, 1.5f), Is.EqualTo(9f));
        }
        [Test] public void SwordDamageDoesNotInterruptTelegraphButHookTransitionCan()
        {
            Assert.That(EnemyMath.CanTransition(EnemyState.Telegraph, EnemyState.Hurt), Is.False);
            Assert.That(EnemyMath.CanTransition(EnemyState.Telegraph, EnemyState.Pulled), Is.True);
        }
    }
}
