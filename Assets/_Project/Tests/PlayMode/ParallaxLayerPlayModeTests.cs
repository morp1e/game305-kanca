using System.Collections;
using Game.Atmosphere;
using Game.CameraRig;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.CameraRig
{
    public sealed class ParallaxLayerPlayModeTests
    {
        GameObject cameraObject;
        GameObject layerObject;
        Sprite sprite;
        Texture2D texture;

        [UnityTest]
        public IEnumerator TiledWidth_UpdatesInLateUpdateWhenCameraAspectChanges()
        {
            cameraObject = new GameObject("Parallax test camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.aspect = 1f;

            texture = new Texture2D(16, 16);
            sprite = Sprite.Create(texture, new Rect(0f, 0f, 16f, 16f), new Vector2(.5f, .5f), 16f);
            layerObject = new GameObject("Parallax test layer", typeof(SpriteRenderer));
            SpriteRenderer renderer = layerObject.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            var layer = layerObject.AddComponent<ParallaxLayer>();
            layer.Configure(camera, new Vector2(.5f, .5f), false, 0f, .5f, 1f, true, 20f);

            float initialWidth = renderer.size.x;
            Assert.That(initialWidth, Is.EqualTo(20f).Within(0.001f));

            camera.aspect = 2f;
            yield return null;
            yield return null;

            float expectedWidth = AtmosphereMath.TiledLayerWidth(20f, 10f, .5f);
            Assert.That(renderer.size.x, Is.EqualTo(expectedWidth).Within(0.001f));
            Assert.That(renderer.size.x, Is.GreaterThan(initialWidth));
        }

        [Test]
        public void WorldLayer_ExplicitVerticalParallaxStartsAtCameraOffset()
        {
            cameraObject = new GameObject("World parallax test camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 18f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();

            layerObject = new GameObject("World parallax test layer");
            layerObject.transform.position = new Vector3(0f, 12f, 0f);
            ParallaxLayer layer = layerObject.AddComponent<ParallaxLayer>();
            layer.Configure(camera, new Vector2(.55f, 0f), false, 3.5f, .5f, 12f);

            Assert.That(layerObject.transform.position.y, Is.EqualTo(21.5f).Within(0.001f));
        }

        [TearDown]
        public void Clean()
        {
            if (layerObject != null) Object.DestroyImmediate(layerObject);
            if (cameraObject != null) Object.DestroyImmediate(cameraObject);
            if (sprite != null) Object.DestroyImmediate(sprite);
            if (texture != null) Object.DestroyImmediate(texture);
        }
    }
}
