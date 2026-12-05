using Game.Enemies;
using NUnit.Framework;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Tests
{
    public class EnemyTokenWeightPlayModeTests
    {
        [SetUp]
        public void SetUp() => EnemyAttackCoordinator.Reset();

        [TearDown]
        public void TearDown() => EnemyAttackCoordinator.Reset();

        [Test]
        public void BruteConsumesBothTokensWhileTwoLightEnemiesCanAttackTogether()
        {
            object brute = new object();
            object lightOne = new object();
            object lightTwo = new object();

            Assert.That(EnemyAttackCoordinator.TryAcquire(brute, 2), Is.True);
            Assert.That(EnemyAttackCoordinator.ActiveCost, Is.EqualTo(2));
            Assert.That(EnemyAttackCoordinator.TryAcquire(lightOne, 1), Is.False);
            Assert.That(EnemyAttackCoordinator.WaitingCount, Is.EqualTo(1));

            EnemyAttackCoordinator.Release(brute);
            Assert.That(EnemyAttackCoordinator.TryAcquire(lightOne, 1), Is.True);
            Assert.That(EnemyAttackCoordinator.TryAcquire(lightTwo, 1), Is.True);
            Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(2));
            Assert.That(EnemyAttackCoordinator.ActiveCost, Is.EqualTo(2));
        }

#if UNITY_EDITOR
        [Test]
        public void FactoryDefinitionsUseArchetypeTokenWeights()
        {
            foreach (string name in new[] { "Walker", "Flyer", "Spitter" })
            {
                EnemyDefinition definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
                    $"Assets/_Project/Data/Enemies/EnemyDef_{name}.asset");
                Assert.That(definition, Is.Not.Null);
                Assert.That(definition.attackTokenCost, Is.EqualTo(1), name);
            }
            EnemyDefinition brute = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(
                "Assets/_Project/Data/Enemies/EnemyDef_Brute.asset");
            Assert.That(brute, Is.Not.Null);
            Assert.That(brute.attackTokenCost, Is.EqualTo(2));
        }
#endif
    }
}
