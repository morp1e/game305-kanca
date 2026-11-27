using System.Reflection;
using Game.Boss;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class AttachedGuardPlayModeTests
    {
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void AttachedGuardBlocksFrontAndRecoverOpensGuardWithoutDetaching()
        {
            var definition = ScriptableObject.CreateInstance<BossDefinition>();
            definition.shieldPolicy = BossShieldPolicy.AttachedGuard;
            definition.guardArcDegrees = 120f;
            var root = new GameObject("HeavyBoss");
            var brain = root.AddComponent<BossBrain>();
            typeof(BossBrain).GetField("definition", Private).SetValue(brain, definition);
            var shieldObject = new GameObject("AttachedShield");
            shieldObject.transform.SetParent(root.transform);
            shieldObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var shield = shieldObject.AddComponent<BossShield>();
            typeof(BossShield).GetField("boss", Private).SetValue(shield, brain);
            var front = new GameObject("FrontSword"); front.transform.position = Vector3.right;
            var rear = new GameObject("RearSword"); rear.transform.position = Vector3.left;
            try
            {
                Assert.IsTrue(shield.BlocksHit(front.transform.position));
                Assert.IsFalse(shield.BlocksHit(rear.transform.position));
                shield.SetRecovering(true);
                Assert.IsFalse(shield.BlocksHit(front.transform.position));
                Assert.IsTrue(shield.IsAttached);
                shield.SetRecovering(false);
                Assert.IsTrue(shield.BlocksHit(front.transform.position));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(front);
                Object.DestroyImmediate(rear);
                Object.DestroyImmediate(definition);
            }
        }
    }
}
