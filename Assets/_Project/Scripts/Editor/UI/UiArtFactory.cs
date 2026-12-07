using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor.UI
{
    /// <summary>Yeniden kullanılabilir UI görsel prefablarını üretir.</summary>
    public static class UiArtFactory
    {
        const string PrefabPath = "Assets/_Project/Prefabs/UI/NeroDialogue.prefab";
        const string PanelPath = "Assets/_Project/Art/UI/Menu/stone-tablet.png";
        const string PortraitPath = "Assets/_Project/Art/UI/Portraits/nero_eye_32.png";

        [MenuItem("Tools/Necrosword/Content/Nero Diyalog Arayuzunu Kur")]
        public static void BuildAll()
        {
            PrepareSprite(PanelPath, 6);
            var root = new GameObject("NeroDialogue", typeof(RectTransform), typeof(CanvasGroup), typeof(NeroDialogueView));
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(1320f, 280f);
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            var frameObject = new GameObject("StoneFrame", typeof(RectTransform), typeof(Image));
            frameObject.transform.SetParent(root.transform, false);
            var frameRect = (RectTransform)frameObject.transform;
            Stretch(frameRect);
            var frame = frameObject.GetComponent<Image>();
            frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelPath);
            frame.type = Image.Type.Sliced;
            frame.color = Color.white;
            frame.raycastTarget = false;

            var portraitObject = new GameObject("NeroPortrait", typeof(RectTransform), typeof(Image));
            portraitObject.transform.SetParent(root.transform, false);
            var portraitRect = (RectTransform)portraitObject.transform;
            portraitRect.anchorMin = new Vector2(0f, 0.5f);
            portraitRect.anchorMax = new Vector2(0f, 0.5f);
            portraitRect.pivot = new Vector2(0f, 0.5f);
            portraitRect.anchoredPosition = new Vector2(42f, 0f);
            portraitRect.sizeDelta = new Vector2(176f, 176f);
            var portrait = portraitObject.GetComponent<Image>();
            portrait.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitPath);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            var speaker = MakeText(root.transform, "Speaker", "NERO", 34f, UiPalette.Accent);
            speaker.rectTransform.anchorMin = new Vector2(0f, 1f);
            speaker.rectTransform.anchorMax = new Vector2(1f, 1f);
            speaker.rectTransform.pivot = new Vector2(0f, 1f);
            speaker.rectTransform.offsetMin = new Vector2(250f, -82f);
            speaker.rectTransform.offsetMax = new Vector2(-48f, -28f);
            speaker.characterSpacing = 0f;
            var line = MakeText(root.transform, "Line", "", 30f, UiPalette.Text);
            line.alignment = TextAlignmentOptions.TopLeft;
            line.textWrappingMode = TextWrappingModes.Normal;
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.offsetMin = new Vector2(250f, 36f);
            line.rectTransform.offsetMax = new Vector2(-48f, -92f);

            var component = root.GetComponent<NeroDialogueView>();
            var serialized = new SerializedObject(component);
            serialized.FindProperty("group").objectReferenceValue = group;
            serialized.FindProperty("portrait").objectReferenceValue = portrait;
            serialized.FindProperty("speaker").objectReferenceValue = speaker;
            serialized.FindProperty("line").objectReferenceValue = line;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[UiArtFactory] Nero taş tablet diyalog prefabı üretildi.");
        }

        static void PrepareSprite(string path, int border)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteImportMode != SpriteImportMode.Single ||
                           importer.mipmapEnabled || importer.filterMode != FilterMode.Point ||
                           importer.textureCompression != TextureImporterCompression.Uncompressed ||
                           importer.spriteBorder != new Vector4(border, border, border, border);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spriteBorder = new Vector4(border, border, border, border);
            if (changed) importer.SaveAndReimport();
        }

        static TMP_Text MakeText(Transform parent, string name, string value, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAtlasFactory.BodyPath);
            text.text = value;
            text.fontSize = 56f / 3f;
            text.color = color;
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.025f, 0.03f, 0.045f, 0.96f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
