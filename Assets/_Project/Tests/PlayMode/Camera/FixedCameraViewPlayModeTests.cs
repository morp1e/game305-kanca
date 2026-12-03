#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Boss.Presentation;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode.Camera
{
    public sealed class FixedCameraViewPlayModeTests
    {
        const string LevelPath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        static readonly (int width, int height, int zoom)[] Resolutions =
        {
            (1920, 1080, 4),
            (1280, 720, 2),
            (2560, 1440, 5),
            (1280, 800, 2),
            (900, 600, 1),
            (3440, 1440, 5)
        };

        [UnityTest]
        public IEnumerator LevelCameraKeepsReferenceViewAtRequestedOutputSizes()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            Assert.That(camera, Is.Not.Null);
            PixelPerfectCamera pixelPerfect = camera.GetComponent<PixelPerfectCamera>();
            Assert.That(pixelPerfect, Is.Not.Null);
            Assert.That(pixelPerfect.assetsPPU, Is.EqualTo(16));
            Assert.That(pixelPerfect.refResolutionX, Is.EqualTo(480));
            Assert.That(pixelPerfect.refResolutionY, Is.EqualTo(270));
            Assert.That(pixelPerfect.cropFrame, Is.EqualTo(PixelPerfectCamera.CropFrame.Windowbox));
            Assert.That(pixelPerfect.gridSnapping, Is.EqualTo(PixelPerfectCamera.GridSnapping.UpscaleRenderTexture));

            object internalCamera = typeof(PixelPerfectCamera)
                .GetField("m_Internal", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(pixelPerfect);
            MethodInfo calculate = internalCamera.GetType().GetMethod("CalculateCameraProperties",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo finalBlit = internalCamera.GetType().GetMethod("CalculateFinalBlitPixelRect",
                BindingFlags.Instance | BindingFlags.NonPublic);

            foreach ((int width, int height, int zoom) in Resolutions)
            {
                calculate.Invoke(internalCamera, new object[] { width, height });
                float visibleHeight = pixelPerfect.orthographicSize * 2f;
                object viewport = finalBlit.Invoke(internalCamera, new object[] { width, height });
                Rect rect = (Rect)viewport;
                float visibleWidth = visibleHeight * rect.width / rect.height;
                Vector2Int renderSize = (Vector2Int)typeof(PixelPerfectCamera)
                    .GetProperty("offscreenRTSize", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(pixelPerfect);

                Assert.That(visibleHeight, Is.EqualTo(16.875f).Within(1f / 16f),
                    $"{width}x{height}: world height was {visibleHeight}");
                Assert.That(visibleWidth, Is.EqualTo(30f).Within(1f / 16f),
                    $"{width}x{height}: world width was {visibleWidth}");
                Assert.That(renderSize, Is.EqualTo(new Vector2Int(480, 270)),
                    $"{width}x{height}: offscreen texture was {renderSize}");
                Assert.That(rect.width, Is.EqualTo(480f * zoom), $"{width}x{height}: viewport width");
                Assert.That(rect.height, Is.EqualTo(270f * zoom), $"{width}x{height}: viewport height");
            }
        }

        [UnityTest]
        public IEnumerator BossCameraMoveRestoresReferencePixelPerfectView()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(LevelPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            PixelPerfectCamera pixelPerfect = camera.GetComponent<PixelPerfectCamera>();
            CinemachineCamera arenaCamera = Object.FindAnyObjectByType<CinemachineCamera>();
            Assert.That(arenaCamera, Is.Not.Null);
            CinemachinePixelPerfect cinemachinePixelPerfect = arenaCamera.GetComponent<CinemachinePixelPerfect>();
            Assert.That(cinemachinePixelPerfect, Is.Not.Null);

            var presentationObject = new GameObject("BossPresentationCameraTest");
            LogAssert.Expect(LogType.Exception, new Regex("Arial\\.ttf is no longer a valid built in font"));
            BossPresentation presentation = presentationObject.AddComponent<BossPresentation>();
            typeof(BossPresentation).GetField("arenaCamera", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(presentation, arenaCamera);

            MethodInfo cameraMove = typeof(BossPresentation).GetMethod("CameraMove",
                BindingFlags.Instance | BindingFlags.NonPublic);
            IEnumerator move = (IEnumerator)cameraMove.Invoke(presentation,
                new object[] { arenaCamera.transform.position, 8.4375f * 0.88f, 0.05f });
            presentation.StartCoroutine(move);
            yield return new WaitForSeconds(0.2f);
            yield return null;

            Assert.That(pixelPerfect.enabled, Is.True);
            Assert.That(cinemachinePixelPerfect.enabled, Is.True);
            Assert.That(camera.orthographicSize * 2f, Is.EqualTo(16.875f).Within(1f / 16f));
            object internalCamera = typeof(PixelPerfectCamera)
                .GetField("m_Internal", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(pixelPerfect);
            internalCamera.GetType().GetMethod("CalculateCameraProperties", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(internalCamera, new object[] { 1920, 1080 });
            Vector2Int renderSize = (Vector2Int)typeof(PixelPerfectCamera)
                .GetProperty("offscreenRTSize", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(pixelPerfect);
            Rect viewport = (Rect)internalCamera.GetType()
                .GetMethod("CalculateFinalBlitPixelRect", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(internalCamera, new object[] { 1920, 1080 });
            Assert.That(renderSize, Is.EqualTo(new Vector2Int(480, 270)));
            Assert.That(viewport.width / viewport.height, Is.EqualTo(16f / 9f).Within(0.001f));
            Assert.That(camera.orthographicSize * 2f * viewport.width / viewport.height,
                Is.EqualTo(30f).Within(1f / 16f));
            Object.Destroy(presentationObject);
        }
    }
}
#endif
