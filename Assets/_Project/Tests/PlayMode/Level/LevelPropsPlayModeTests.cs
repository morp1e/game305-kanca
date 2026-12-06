using System.Collections;
using Game.Combat;
using Game.Level;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Level
{
    public class LevelPropsPlayModeTests
    {
        [UnityTest]
        public IEnumerator SwordAttackHitsGroundLayerBreakableWallThroughPhysics()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Environment/BreakableWall.prefab");
            Assert.That(prefab, Is.Not.Null);
            GameObject wallObject = Object.Instantiate(prefab, new Vector3(1001.2f, 1000f, 0f), Quaternion.identity);
            GameObject player = new GameObject("SwordWallTestPlayer");
            player.SetActive(false);
            player.transform.position = new Vector3(1000f, 1000f, 0f);
            var movement = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            var swordTuning = ScriptableObject.CreateInstance<SwordTuning>();
            swordTuning.hitLayers = LayerMask.GetMask("Default", "Enemy");
            foreach (ComboStep step in swordTuning.comboSteps) step.hitstop = 0f;
            try
            {
                player.AddComponent<Rigidbody2D>();
                player.AddComponent<CapsuleCollider2D>().size = new Vector2(0.8f, 1.8f);
                PlayerInputReader input = player.AddComponent<PlayerInputReader>();
                PlayerMotor motor = player.AddComponent<PlayerMotor>();
                SwordAttack sword = player.AddComponent<SwordAttack>();
                SetReference(motor, "tuning", movement);
                SetReference(motor, "input", input);
                SetReference(sword, "tuning", swordTuning);
                SetReference(sword, "input", input);
                SetReference(sword, "body", motor);
                player.SetActive(true);
                motor.ExternalControl = true;
                input.SetPointerWorldOverride(wallObject.transform.position);
                Physics2D.SyncTransforms();

                BreakableWall wall = wallObject.GetComponent<BreakableWall>();
                Assert.That(wall, Is.Not.Null);
                Assert.That(wallObject.layer, Is.EqualTo(LayerMask.NameToLayer("Ground")));
                for (int hit = 1; hit <= 3; hit++)
                {
                    input.TriggerAttackForTest();
                    for (int frame = 0; frame < 35 && wall.HitPoints > 3 - hit; frame++)
                        yield return new WaitForFixedUpdate();
                    Assert.That(wall.HitPoints, Is.EqualTo(3 - hit),
                        $"{hit}. saldırı Ground katmanındaki duvara ulaşmadı.");
                    for (int frame = 0; frame < 25; frame++) yield return new WaitForFixedUpdate();
                }
                Assert.That(wall.IsBroken, Is.True);
                Assert.That(wallObject.GetComponent<Collider2D>().enabled, Is.False);
            }
            finally
            {
                Object.Destroy(player);
                Object.Destroy(wallObject);
                Object.Destroy(movement);
                Object.Destroy(swordTuning);
            }
        }

        [UnityTest]
        public IEnumerator CrumbleBlock_HidesAfterShakeAndRespawnsAfterDelay()
        {
            GameObject root = new GameObject("Crumble test");
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            CrumbleBlock block = root.AddComponent<CrumbleBlock>();
            SetReference(block, "solidCollider", collider);
            SetReference(block, "visualRenderer", renderer);
            SetReference(block, "visual", root.transform);
            yield return null;

            block.Trigger();
            yield return new WaitForSeconds(0.6f);
            Assert.That(root.GetComponent<Collider2D>(), Is.Null);
            Assert.That(renderer.enabled, Is.False);
            yield return new WaitForSeconds(3.1f);
            Assert.That(root.GetComponent<Collider2D>(), Is.Not.Null);
            Assert.That(root.GetComponent<Collider2D>().enabled, Is.True);
            Assert.That(renderer.enabled, Is.True);
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator BreakableWall_BreaksOnThirdHit()
        {
            GameObject root = new GameObject("Wall test");
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            BreakableWall wall = root.AddComponent<BreakableWall>();
            SetReference(wall, "solidCollider", collider);
            SetReference(wall, "visual", renderer);
            yield return null;

            var hit = new HitInfo(1f, Vector2.right, 0f, root, 0f);
            wall.TakeHit(hit);
            Assert.That(wall.IsBroken, Is.False);
            wall.TakeHit(hit);
            Assert.That(wall.IsBroken, Is.False);
            wall.TakeHit(hit);
            Assert.That(wall.IsBroken, Is.True);
            Assert.That(collider.enabled, Is.False);
            Assert.That(renderer.enabled, Is.False);
            Object.Destroy(root);
        }

        static void SetReference(Object target, string name, Object value)
        {
            var field = target.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }

    }
}
