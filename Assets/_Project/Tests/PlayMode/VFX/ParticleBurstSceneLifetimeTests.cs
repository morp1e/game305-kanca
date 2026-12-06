using System.Collections;
using Game.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.VFX
{
    public sealed class ParticleBurstSceneLifetimeTests
    {
        [UnityTest]
        public IEnumerator SceneUnloadDiscardsActiveParticleAndRecreatesDestroyedPooledParticle()
        {
            var host = new GameObject("PersistentParticleBurstTestHost");
            var burst = host.AddComponent<ParticleBurst>();
            var texture = new Texture2D(2, 2);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * .5f);

            var activeScene = SceneManager.CreateScene("ParticleBurstActiveLifetimeTest");
            burst.Emit(sprite, Vector2.zero, 1, 10f, 0f, Color.white, 1f, 1f, 0);
            var activeObject = GameObject.Find("PixelVfxParticle");
            Assert.IsNotNull(activeObject);
            SceneManager.MoveGameObjectToScene(activeObject, activeScene);
            yield return SceneManager.UnloadSceneAsync(activeScene);
            yield return null;
            Assert.That(burst.ActiveParticleCount, Is.Zero,
                "scene unload must remove the destroyed active particle without touching its Transform");

            var pooledScene = SceneManager.CreateScene("ParticleBurstPooledLifetimeTest");
            burst.Emit(sprite, Vector2.zero, 1, .01f, 0f, Color.white, 1f, 1f, 0);
            var pooledObject = GameObject.Find("PixelVfxParticle");
            Assert.IsNotNull(pooledObject);
            SceneManager.MoveGameObjectToScene(pooledObject, pooledScene);
            yield return new WaitForSeconds(.05f);
            Assert.That(burst.ActiveParticleCount, Is.Zero);
            Assert.That(burst.PooledParticleCount, Is.EqualTo(1));

            yield return SceneManager.UnloadSceneAsync(pooledScene);
            Assert.IsTrue(pooledObject == null, "scene unload must destroy the inactive pooled object");
            burst.Emit(sprite, Vector2.one, 1, 1f, 0f, Color.white, 1f, 1f, 0);
            Assert.That(burst.ActiveParticleCount, Is.EqualTo(1));
            Assert.That(GameObject.Find("PixelVfxParticle"), Is.Not.Null);

            Object.Destroy(host);
            Object.Destroy(sprite);
            Object.Destroy(texture);
            yield return null;
        }
    }
}
