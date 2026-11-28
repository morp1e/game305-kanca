using System.Collections;
using System.Reflection;
using Game.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class SwordVisualSpriteAnimationTests
    {
        GameObject visualObject;
        Texture2D texture;
        Sprite[] frames;
        SwordTuning tuning;

        [UnityTest]
        public IEnumerator SlashSpritesAdvanceThroughThreeFrames()
        {
            visualObject = new GameObject("SwordSpriteAnimationTest");
            var renderer = visualObject.AddComponent<SpriteRenderer>();
            var visual = visualObject.AddComponent<SwordVisual>();
            texture = new Texture2D(3, 1, TextureFormat.RGBA32, false);
            frames = new Sprite[3];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(texture, new Rect(i, 0, 1, 1), Vector2.zero, 16f);
            tuning = ScriptableObject.CreateInstance<SwordTuning>();
            tuning.spriteFrameSeconds = 0.04f;
            SetField(visual, "tuning", tuning);
            visual.SetStepSprites(0, frames);

            visual.BeginSlash(0, Vector2.zero, 0f, 90f, 0f, 0.5f, 0.1f);
            Assert.AreSame(frames[0], renderer.sprite);
            Assert.AreEqual(0, visual.CurrentSpriteFrame);

            yield return new WaitForSeconds(0.05f);
            Assert.AreSame(frames[1], renderer.sprite);
            Assert.AreEqual(1, visual.CurrentSpriteFrame);

            yield return new WaitForSeconds(0.05f);
            Assert.AreSame(frames[2], renderer.sprite);
            Assert.AreEqual(2, visual.CurrentSpriteFrame);
        }

        [UnityTest]
        public IEnumerator SlashSpriteRotatesTowardAimAndReversesSecondStroke()
        {
            visualObject = new GameObject("SwordSpriteDirectionTest");
            var renderer = visualObject.AddComponent<SpriteRenderer>();
            var visual = visualObject.AddComponent<SwordVisual>();
            texture = new Texture2D(3, 1, TextureFormat.RGBA32, false);
            frames = new Sprite[3];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(texture, new Rect(i, 0, 1, 1), Vector2.zero, 16f);
            tuning = ScriptableObject.CreateInstance<SwordTuning>();
            SetField(visual, "tuning", tuning);
            visual.SetStepSprites(0, frames);
            visual.SetStepSprites(1, frames);
            visual.SetStepSprites(2, frames);

            visual.BeginSlash(0, Vector2.zero, 180f, 105f, 0f, 0.5f, 0.1f);
            Assert.That(Vector2.Dot(visualObject.transform.right, Vector3.left), Is.GreaterThan(0.99f),
                "sola nişanlanan sprite dünya uzayında sola bakmalı");
            Assert.IsTrue(renderer.flipY, "sola nişanda ilk vuruşun yayı aynalanmalı (yukarıdan aşağı)");
            Assert.AreEqual(-1, SwordAttack.SwingDirectionFor(0, 180f), "vuruş kutusu da aynalanmış yönde süpürmeli");

            visual.BeginSlash(0, Vector2.zero, 0f, 105f, 0f, 0.5f, 0.1f);
            Assert.IsFalse(renderer.flipY, "sağa nişanda ilk vuruş çizildiği gibi kalmalı");
            Assert.AreEqual(1, SwordAttack.SwingDirectionFor(0, 0f));

            visual.BeginSlash(1, Vector2.zero, 180f, 110f, 0f, 0.5f, 0.1f);
            Assert.IsFalse(renderer.flipY, "sola nişanda ikinci vuruş ilk vuruşun tersi olmalı");

            visual.BeginSlash(1, Vector2.zero, 0f, 110f, 0f, 0.5f, 0.1f);
            Assert.That(Vector2.Dot(visualObject.transform.right, Vector3.right), Is.GreaterThan(0.99f),
                "sağa nişanlanan sprite dünya uzayında sağa bakmalı");
            Assert.IsTrue(renderer.flipY, "ikinci vuruş ilk vuruşun ters yönünde çizilmeli");

            visual.BeginSlash(2, Vector2.zero, 0f, tuning.comboSteps[2].arcDegrees, 0f, 0.5f, 0.1f);
            Assert.That(visualObject.transform.localScale.x, Is.GreaterThan(1f),
                "üçüncü vuruşun sprite yayı tuning'deki geniş bitiriş yayıyla büyümeli");

            float[] diagonalAndVerticalAngles = { 45f, 135f, -45f, -135f, 90f, -90f };
            foreach (float angle in diagonalAndVerticalAngles)
            {
                visual.BeginSlash(0, Vector2.zero, angle, 105f, 0f, 0.5f, 0.1f);
                Vector2 expected = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Assert.That(Vector2.Dot(visualObject.transform.right, expected), Is.GreaterThan(0.99f),
                    $"{angle} derecelik nişan sprite dünya yönüne çevrilmeli");
            }
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (visualObject != null) Object.Destroy(visualObject);
            if (tuning != null) Object.Destroy(tuning);
            if (frames != null)
                foreach (Sprite sprite in frames)
                    if (sprite != null) Object.Destroy(sprite);
            if (texture != null) Object.Destroy(texture);
            yield return null;
        }

        static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
