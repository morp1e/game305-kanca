using System;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Tests
{
    public class PixelFontAtlasTests
    {
        const string HeadPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jacquard 24 Bitmap.asset";
        const string BodyPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jersey 10 Bitmap.asset";
        const string Turkish = "ğĞüÜşŞıİöÖçÇ";

        [TestCase(HeadPath, 129)]
        [TestCase(BodyPath, 56)]
        public void FontAtlas_HasTurkishGlyphsAndPixelSettings(string path, int sampling)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            Assert.That(font, Is.Not.Null);
            Assert.That(font.faceInfo.pointSize, Is.EqualTo(sampling));
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(font.atlasRenderMode, Is.EqualTo(GlyphRenderMode.RASTER_HINTED));
            foreach (char c in Turkish)
            {
                Assert.That(font.characterLookupTable.TryGetValue(c, out var glyph), Is.True, "Missing " + c);
                Assert.That(glyph.glyph.glyphRect.width, Is.GreaterThan(0));
                Assert.That(glyph.glyph.glyphRect.height, Is.GreaterThan(0));
            }
            foreach (var texture in font.atlasTextures)
            {
                Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(texture.mipmapCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void EverySerializedTextSurface_UsesRoleFontAndNaturalIntegerMultiple()
        {
            var head = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeadPath);
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyPath);
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
            foreach (var guid in guids)
            {
                var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GUIDToAssetPath(guid));
                try { AssertRoles(root.GetComponentsInChildren<TMP_Text>(true), head, body); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes" });
            foreach (var guid in guids)
            {
                var scene = EditorSceneManager.OpenScene(AssetDatabase.GUIDToAssetPath(guid), OpenSceneMode.Additive);
                foreach (var root in scene.GetRootGameObjects()) AssertRoles(root.GetComponentsInChildren<TMP_Text>(true), head, body);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void AssertRoles(IEnumerable<TMP_Text> labels, TMP_FontAsset head, TMP_FontAsset body)
        {
            foreach (var text in labels)
            {
                // Başlık rolü yalnız oyun adı ve boss adıdır; "Subtitle" gövde fontundadır.
                bool heading = text.gameObject.name == "Title" ||
                    text.gameObject.name.IndexOf("bossname", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (text.text != null && text.text.IndexOf("NECROSWORD", StringComparison.OrdinalIgnoreCase) >= 0);
                var expected = heading ? head : body;
                Assert.That(text.font, Is.SameAs(expected), text.gameObject.name);
                float natural = heading ? 43f : 56f / 3f;
                Assert.That(text.fontSize / natural, Is.EqualTo(Mathf.Round(text.fontSize / natural)).Within(0.001f), text.gameObject.name);
                Assert.That(text.fontSize, Is.EqualTo(natural).Within(0.001f), text.gameObject.name);
            }
        }
    }
}
