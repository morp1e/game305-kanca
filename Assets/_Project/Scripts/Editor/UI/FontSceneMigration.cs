using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor.UI
{
    public static class FontSceneMigration
    {
        public static void BuildAndApply() { FontAtlasFactory.Build(); Apply(); }

        [MenuItem("Tools/Kanca/Metinleri Yeni Fontlara Bagla")]
        public static void Apply()
        {
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAtlasFactory.BodyPath);
            var head = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAtlasFactory.HeadPath);
            if (body == null || head == null) throw new InvalidOperationException("Önce Tools/Kanca/Piksel Font Atlaslarini Kur çalıştırılmalı.");
            string[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
            foreach (var id in prefabs)
            {
                var path = AssetDatabase.GUIDToAssetPath(id);
                var root = PrefabUtility.LoadPrefabContents(path);
                try { ApplyTo(root.transform, body, head); PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            foreach (var id in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/_Project" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(id));
                if (asset == null) continue;
                var serialized = new SerializedObject(asset);
                var iterator = serialized.GetIterator();
                bool changed = false;
                while (iterator.Next(true))
                    if (iterator.propertyType == SerializedPropertyType.ObjectReference && iterator.objectReferenceValue is TMP_FontAsset)
                    { iterator.objectReferenceValue = body; changed = true; }
                if (changed) { serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); }
            }
            var lineSet = AssetDatabase.LoadAssetAtPath<Game.Dialogue.SwordLineSet>("Assets/_Project/Data/Dialogue/SwordLines.asset");
            if (lineSet != null && lineSet.Subtitles != null)
            {
                lineSet.Subtitles.font = body;
                lineSet.Subtitles.fontSizeReferencePixels = 56f / 3f;
                lineSet.Subtitles.singleLineHeightReferencePixels = 28;
                lineSet.Subtitles.twoLineHeightReferencePixels = 48;
                lineSet.Subtitles.bottomOffsetReferencePixels = 8;
                lineSet.Subtitles.maximumWidthScreenFraction = 0.9f;
                lineSet.Subtitles.horizontalPaddingReferencePixels = 12;
                EditorUtility.SetDirty(lineSet);
            }
            string[] scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes" });
            var previous = SceneManager.GetActiveScene().path;
            foreach (var id in scenes)
            {
                var path = AssetDatabase.GUIDToAssetPath(id);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var root in scene.GetRootGameObjects()) ApplyTo(root.transform, body, head);
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("Metin font rolleri tüm Project prefab ve sahnelerine bağlandı.");
        }

        static void ApplyTo(Transform root, TMP_FontAsset body, TMP_FontAsset head)
        {
            foreach (var scaler in root.GetComponentsInChildren<UnityEngine.UI.CanvasScaler>(true))
            {
                if (Mathf.Approximately(scaler.referenceResolution.x, 1920f))
                    UiFactory.NormalizeCanvasToVirtualPixels(scaler.transform as RectTransform);
            }
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                var n = text.gameObject.name;
                bool isHead = n.IndexOf("title", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("bossname", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (text.text != null && text.text.IndexOf("NECROSWORD", StringComparison.OrdinalIgnoreCase) >= 0);
                text.font = isHead ? head : body;
                bool worldText = text is TextMeshPro;
                bool bossName = n.IndexOf("bossname", StringComparison.OrdinalIgnoreCase) >= 0;
                text.fontSize = isHead ? 43f : 56f / 3f;
                if (worldText && !isHead) text.transform.localScale = Vector3.one;
                text.enableAutoSizing = false;
                var rect = text.transform as RectTransform;
                if (rect != null)
                {
                    if (bossName)
                    {
                        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 480f);
                        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 48f);
                        text.characterSpacing = 0f;
                        for (Transform ancestor = rect.parent; ancestor != null; ancestor = ancestor.parent)
                            if (ancestor.name == "BossHealth")
                            {
                                var bossRoot = ancestor as RectTransform;
                                if (bossRoot != null)
                                {
                                    bossRoot.anchoredPosition = new Vector2(bossRoot.anchoredPosition.x, -25f);
                                    bossRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 55f);
                                }
                                break;
                            }
                    }
                    var p = rect.anchoredPosition;
                    rect.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
                }
                EditorUtility.SetDirty(text);
            }
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                var rt = tr as RectTransform;
                if (rt == null) continue;
                var p = rt.anchoredPosition;
                rt.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            }
        }
    }
}
