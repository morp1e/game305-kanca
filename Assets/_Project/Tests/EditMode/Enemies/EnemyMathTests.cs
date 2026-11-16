using Game.Enemies;
using NUnit.Framework;
using UnityEngine;
namespace Game.Tests
{
    public class EnemyMathTests
    {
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
