using System.Collections;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public class PixelFontRenderedHeightTests
    {
        const string HeadPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jacquard 24 Bitmap.asset";
        const string BodyPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jersey 10 Bitmap.asset";
        const string HudPath = "Assets/_Project/Prefabs/UI/GameHud.prefab";
        const string SignPath = "Assets/_Project/Prefabs/Environment/TutorialSign.prefab";
        const string TitleScenePath = "Assets/_Project/Scenes/Menus/Title.unity";
        const string BossFightEventPath = "Assets/_Project/Data/Events/Event_BossFightStarted.asset";
        GameObject canvasObject;
        GameObject hudObject;
        GameObject signObject;
        Scene titleScene;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (canvasObject != null) Object.Destroy(canvasObject);
            if (hudObject != null) Object.Destroy(hudObject);
            if (signObject != null) Object.Destroy(signObject);
            if (titleScene.IsValid() && titleScene.isLoaded) SceneManager.UnloadSceneAsync(titleScene);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RuntimeTmpMesh_UsesExactVirtualPixelCapHeights()
        {
            canvasObject = new GameObject("PixelFontHeightTestCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 4f;
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyPath);
            var head = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeadPath);
            Assert.That(body, Is.Not.Null);
            Assert.That(head, Is.Not.Null);

            var bodyText = CreateText("Jersey10", canvasObject.transform, body, 56f / 3f);
            var headText = CreateText("Jacquard24", canvasObject.transform, head, 43f);
            yield return null;
            Canvas.ForceUpdateCanvases();
            bodyText.ForceMeshUpdate(true, true);
            headText.ForceMeshUpdate(true, true);

            float bodyCap = MeasureRenderedCapitalPixels(bodyText);
            float headCap = MeasureRenderedCapitalPixels(headText);
            Debug.Log($"[PixelFontRenderedHeightTests] Jersey10 H cap={bodyCap:0.###} virtual px, Jacquard24 H cap={headCap:0.###} virtual px; CanvasScaler={scaler.scaleFactor:0.###}x");
            Assert.That(bodyCap, Is.EqualTo(10f).Within(0f), "Jersey 10 rendered uppercase H must occupy 10 virtual game pixels.");
            Assert.That(headCap, Is.EqualTo(31f).Within(0f), "Jacquard 24 rendered uppercase H must occupy 31 virtual game pixels.");

            hudObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HudPath));
            yield return null;
            Canvas.ForceUpdateCanvases();
            var bossBar = hudObject.GetComponentInChildren<BossHealthBar>(true);
            var bossName = bossBar.GetComponentInChildren<TMP_Text>(true);
            AssetDatabase.LoadAssetAtPath<StringEvent>(BossFightEventPath).Raise("Kalkanlı Ağır");
            yield return null;
            bossName.ForceMeshUpdate(true, true);
            Assert.That(bossName.text, Is.EqualTo("KALKANLI AĞIR"));
            Assert.That(bossName.overflowMode, Is.EqualTo(TextOverflowModes.Overflow));
            Assert.That(bossName.rectTransform.rect.height, Is.GreaterThanOrEqualTo(48f));
            Assert.That(bossName.GetComponentInParent<Mask>(), Is.Null);
            Assert.That(bossName.GetComponentInParent<RectMask2D>(), Is.Null);
            Assert.That(bossName.textInfo.characterCount, Is.EqualTo(13));
            int measured = 0;
            foreach (var surface in hudObject.GetComponentsInChildren<TMP_Text>(true))
            {
                bool isHead = surface.font == head;
                Assert.That(surface.font == head || surface.font == body, Is.True, surface.gameObject.name);
                Assert.That(surface.fontSize, Is.EqualTo(isHead ? 43f : 56f / 3f).Within(0.001f), surface.gameObject.name);
                surface.text = "H";
                surface.ForceMeshUpdate(true, true);
                bodyText.font = surface.font;
                bodyText.fontSize = surface.fontSize;
                bodyText.text = "H";
                float cap = MeasureRenderedCapitalPixels(bodyText);
                Assert.That(cap, Is.EqualTo(isHead ? 31f : 10f).Within(0f), surface.gameObject.name);
                measured++;
            }
            Debug.Log($"[PixelFontRenderedHeightTests] GameHud rendered {measured} TMP surfaces at role cap heights.");

            signObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SignPath));
            foreach (var surface in signObject.GetComponentsInChildren<TMP_Text>(true))
                MeasureSurface(surface, bodyText, body, head);

            var titleLoad = SceneManager.LoadSceneAsync(TitleScenePath, LoadSceneMode.Additive);
            Assert.That(titleLoad, Is.Not.Null, "Title menu scene must be available to the runtime font test.");
            yield return titleLoad;
            titleScene = SceneManager.GetSceneByPath(TitleScenePath);
            Assert.That(titleScene.IsValid() && titleScene.isLoaded, Is.True);
            int titleMeasurements = 0;
            foreach (var sceneRoot in titleScene.GetRootGameObjects())
                foreach (var surface in sceneRoot.GetComponentsInChildren<TMP_Text>(true))
                {
                    MeasureSurface(surface, bodyText, body, head);
                    titleMeasurements++;
                }
            Assert.That(titleMeasurements, Is.GreaterThan(0), "Title and settings text surfaces must be measured.");
            Debug.Log($"[PixelFontRenderedHeightTests] TutorialSign and Title scene surfaces were measured at role cap heights ({titleMeasurements} title surfaces).");
        }

        static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(640f, 160f);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.text = "H";
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        static float MeasureRenderedCapitalPixels(TMP_Text text)
        {
            text.ForceMeshUpdate(true, true);
            Assert.That(text.textInfo.characterCount, Is.GreaterThan(0));
            var character = text.textInfo.characterInfo[0];
            float meshCap = character.topLeft.y - character.bottomLeft.y;
            float texelInDesignPixels = text.fontSize / text.font.faceInfo.pointSize;
            float visibleCapAtOutputScale = (meshCap - 2f * texelInDesignPixels) * text.canvas.scaleFactor;
            return Mathf.Round(visibleCapAtOutputScale / text.canvas.scaleFactor);
        }

        static void MeasureSurface(TMP_Text surface, TMP_Text measureOn, TMP_FontAsset body, TMP_FontAsset head)
        {
            bool isHead = surface.font == head;
            Assert.That(surface.font == head || surface.font == body, Is.True, surface.gameObject.name);
            Assert.That(surface.fontSize, Is.EqualTo(isHead ? 43f : 56f / 3f).Within(0.001f), surface.gameObject.name);
            measureOn.font = surface.font;
            measureOn.fontSize = surface.fontSize;
            measureOn.text = "H";
            float cap = MeasureRenderedCapitalPixels(measureOn);
            Assert.That(cap, Is.EqualTo(isHead ? 31f : 10f).Within(0f), surface.gameObject.name);
        }
    }
}
