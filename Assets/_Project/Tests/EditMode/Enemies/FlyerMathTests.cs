using Game.Editor.Enemies;
using Game.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class FlyerMathTests
    {
        const string MigrationAssetPath = "Assets/_Project/Tests/EditMode/Enemies/FlyerMigration_Temp.asset";
        [Test]
        public void HoverOscillatesWithinAuthoredAmplitude()
        {
            for (float time = 0f; time < 4f; time += .01f)
            {
                float offset = FlyerMath.HoverOffset(time, .35f, 1.5f);
                Assert.That(Mathf.Abs(offset), Is.LessThanOrEqualTo(.3501f));
            }

            Assert.That(FlyerMath.HoverOffset(.25f, .35f, 1f), Is.EqualTo(.35f).Within(.0001f));
        }

        [Test]
        public void DiveEndsAtTargetOrAtConfiguredDuration()
        {
            Assert.That(FlyerMath.ShouldEndDive(Vector2.zero, new Vector2(.1f, .1f), .1f, 1f), Is.True);
            Assert.That(FlyerMath.ShouldEndDive(Vector2.zero, Vector2.right, .99f, 1f), Is.False);
            Assert.That(FlyerMath.ShouldEndDive(Vector2.zero, Vector2.right, 1f, 1f), Is.True);
        }

        [Test]
        public void FollowSideUsesHysteresisAndAlternatesAboveSideTargets()
        {
            Assert.That(FlyerMath.SelectFollowSide(.5f, 0f, -1, .75f, true), Is.EqualTo(-1));
            Assert.That(FlyerMath.SelectFollowSide(1f, 0f, -1, .75f, true), Is.EqualTo(1));
            Assert.That(FlyerMath.SelectFollowSide(-1f, 0f, 1, .75f, false), Is.EqualTo(1));
            Assert.That(FlyerMath.FollowOffset(1, 0, 2f, 2.5f), Is.EqualTo(new Vector2(2f, 2.5f)));
            Assert.That(FlyerMath.FollowOffset(1, 2, 2f, 2.5f), Is.EqualTo(new Vector2(-2f, 2.5f)));
        }

        [Test]
        public void FlyerFactoryMigrationPreservesAuthoredFollowOffsetsAndLeash()
        {
            try
            {
                EnemyDefinition definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                definition.detectionRadius = 7f;
                definition.flyerFollowSideOffset = 1.75f;
                definition.flyerFollowHeight = 2.25f;
                definition.leashDistance = 8f;
                AssetDatabase.CreateAsset(definition, MigrationAssetPath);

                EnemyAiV2Factory.EnsureMigrated("Flyer", definition, false);
                EnemyAiV2Factory.EnsureMigrated("Flyer", definition, false);

                Assert.That(definition.flyerFollowSideOffset, Is.EqualTo(1.75f));
                Assert.That(definition.flyerFollowHeight, Is.EqualTo(2.25f));
                Assert.That(definition.leashDistance, Is.EqualTo(8f));
            }
            finally
            {
                AssetDatabase.DeleteAsset(MigrationAssetPath);
            }
        }
    }
}
