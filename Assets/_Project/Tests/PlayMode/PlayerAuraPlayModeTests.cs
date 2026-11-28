using System.Collections;
using Game.VFX.PlayerAura;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.VFX
{
    public sealed class PlayerAuraPlayModeTests
    {
        [UnityTest]
        public IEnumerator AuraRendererTracksEverySpriteFrameAndFlip()
        {
            PlayerPrefs.SetInt("fx.reduced", 0);
            var texture = new Texture2D(4, 2);
            var first = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(.5f, .5f), 16f);
            var second = Sprite.Create(texture, new Rect(2, 0, 2, 2), new Vector2(.5f, .5f), 16f);
            var root = new GameObject("Aura test");
            var sourceObject = new GameObject("John sprite");
            sourceObject.transform.SetParent(root.transform, false);
            var source = sourceObject.AddComponent<SpriteRenderer>();
            source.sprite = first;
            var auraObject = new GameObject("Aura renderer");
            auraObject.transform.SetParent(sourceObject.transform, false);
            var aura = auraObject.AddComponent<SpriteRenderer>();
            var tuning = ScriptableObject.CreateInstance<PlayerAuraTuning>();
            var effect = root.AddComponent<PlayerAura>();
            effect.Configure(source, aura, tuning, null, null, null, null);
            yield return null;
            Assert.AreSame(first, aura.sprite);
            source.sprite = second;
            source.flipX = true;
            yield return null;
            Assert.AreSame(source.sprite, aura.sprite);
            Assert.AreEqual(source.flipX, aura.flipX);
            Object.Destroy(root);
            Object.Destroy(first);
            Object.Destroy(second);
            Object.Destroy(texture);
            Object.Destroy(tuning);
        }
    }
}
