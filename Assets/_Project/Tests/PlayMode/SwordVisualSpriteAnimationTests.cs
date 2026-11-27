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
