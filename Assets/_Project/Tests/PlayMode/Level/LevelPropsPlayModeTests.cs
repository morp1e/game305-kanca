using System.Collections;
using Game.Combat;
using Game.Level;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Level
{
    public class LevelPropsPlayModeTests
    {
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
