using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests
{
    public class EnemyAttackCoordinatorTests
    {
        [SetUp]
        public void SetUp()
        {
            EnemyAttackCoordinator.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            EnemyAttackCoordinator.Reset();
        }

        [Test]
        public void TwoAttackersAcquireTokensAndThirdWaitsUntilRelease()
        {
            object first = new object();
            object second = new object();
            object third = new object();

            Assert.That(EnemyAttackCoordinator.MaxAttackers, Is.EqualTo(2));
            Assert.That(EnemyAttackCoordinator.TryAcquire(first), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(second), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(third), Is.False);
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(2));
            Assert.That(EnemyAttackCoordinator.WaitingCount, Is.EqualTo(1));

            Assert.That(EnemyAttackCoordinator.Release(second), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(third), Is.True);
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(2));
            Assert.That(EnemyAttackCoordinator.WaitingCount, Is.EqualTo(0));
        }

        [Test]
        public void LongestWaitingOwnerGetsNextTokenAndDeadOwnerReleasesIt()
        {
            object first = new object();
            object second = new object();
            object third = new object();
            object fourth = new object();

            EnemyAttackCoordinator.TryAcquire(first);
            EnemyAttackCoordinator.TryAcquire(second);
            Assert.That(EnemyAttackCoordinator.TryAcquire(third), Is.False);
            Assert.That(EnemyAttackCoordinator.TryAcquire(fourth), Is.False);

            EnemyAttackCoordinator.Release(second);
            Assert.That(EnemyAttackCoordinator.TryAcquire(third), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(fourth), Is.False);

            Assert.That(EnemyMath.ShouldReleaseAttackToken(EnemyState.Attack, EnemyState.Dead), Is.True);
            Assert.That(EnemyAttackCoordinator.Release(first), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(fourth), Is.True);
        }

        [Test]
        public void DisabledWaiterIsRemovedWithoutBlockingTheQueue()
        {
            object first = new object();
            object second = new object();
            object cancelledWaiter = new object();
            object nextWaiter = new object();

            EnemyAttackCoordinator.TryAcquire(first);
            EnemyAttackCoordinator.TryAcquire(second);
            EnemyAttackCoordinator.TryAcquire(cancelledWaiter);
            EnemyAttackCoordinator.TryAcquire(nextWaiter);
            Assert.That(EnemyAttackCoordinator.Release(cancelledWaiter), Is.True);
            EnemyAttackCoordinator.Release(first);

            Assert.That(EnemyAttackCoordinator.TryAcquire(nextWaiter), Is.True);
        }

        [Test]
        public void MaximumCanBeAdjustedForTheWholeScene()
        {
            EnemyAttackCoordinator.MaxAttackers = 1;

            Assert.That(EnemyAttackCoordinator.TryAcquire(new object()), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(new object()), Is.False);
        }

        [Test]
        public void LoweringMaximumRevokesNewestActiveOwnersFirst()
        {
            object first = new object();
            object second = new object();
            object third = new object();
            EnemyAttackCoordinator.MaxAttackers = 3;

            Assert.That(EnemyAttackCoordinator.TryAcquire(first), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(second), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(third), Is.True);

            EnemyAttackCoordinator.MaxAttackers = 1;

            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(1));
            Assert.That(EnemyAttackCoordinator.Release(third), Is.False);
            Assert.That(EnemyAttackCoordinator.Release(second), Is.False);
            Assert.That(EnemyAttackCoordinator.Release(first), Is.True);
        }
    }
}
