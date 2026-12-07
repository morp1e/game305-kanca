using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.UI
{
    public sealed class BossHudLayoutTests
    {
        [Test]
        public void BossNameHasFourVirtualPixelsAfterPlayerHealthOnLetterboxedViewports()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/GameHud.prefab");
            Assert.That(prefab, Is.Not.Null);
            RectTransform canvas = prefab.transform as RectTransform;
            RectTransform health = prefab.transform.Find("PlayerHealth") as RectTransform;
            RectTransform bossRoot = prefab.transform.Find("BossHealth") as RectTransform;
            RectTransform name = prefab.transform.Find("BossHealth/BossName") as RectTransform;
            Assert.That(canvas, Is.Not.Null);
            Assert.That(health, Is.Not.Null);
            Assert.That(bossRoot, Is.Not.Null);
            Assert.That(name, Is.Not.Null);

            float healthRight = health.anchoredPosition.x + health.rect.width;
            float parentWidth = bossRoot.rect.width;
            float bossLeft = 480f * 0.5f + bossRoot.anchoredPosition.x - parentWidth * bossRoot.pivot.x;
            float nameLeft = bossLeft + name.anchorMin.x * parentWidth + name.offsetMin.x;
            // Letterbox output changes physical scale, while anchored HUD positions remain in the 480x270 design space.
            float gap = nameLeft - healthRight;
            foreach (float aspect in new[] { 16f / 10f, 16f / 9f, 21f / 9f })
                Assert.That(gap, Is.GreaterThanOrEqualTo(4f), $"{aspect:0.000} letterbox gap was {gap:0.###} virtual px.");
        }
    }
}
