using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Tests
{
    public class PixelifyFontAtlasTests
    {
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Pixelify Sans Bitmap.asset";
        const string TurkishCharacters = "çğıİöşüÇĞÖŞÜ";

        [Test]
        public void NativeSizeRasterAtlas_ContainsTurkishCharactersAndUsesIntegerPixels()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Assert.That(font, Is.Not.Null);
            Assert.That(font.faceInfo.pointSize, Is.EqualTo(16f));
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(font.atlasRenderMode, Is.EqualTo(GlyphRenderMode.RASTER_HINTED));
            Assert.That(font.atlasTextures[0].mipmapCount, Is.EqualTo(1));

            foreach (char character in TurkishCharacters)
            {
                Assert.That(font.characterLookupTable.TryGetValue(character, out TMP_Character entry), Is.True,
                    "Missing Turkish character " + character);
                Assert.That(entry.glyph, Is.Not.Null, "Missing glyph " + character);
                var rect = entry.glyph.glyphRect;
                Assert.That(rect.width, Is.GreaterThan(0), "Empty bitmap " + character);
                Assert.That(rect.height, Is.GreaterThan(0), "Empty bitmap " + character);
                Assert.That(rect.width % 1, Is.Zero, "Half-pixel glyph width " + character);
                Assert.That(rect.height % 1, Is.Zero, "Half-pixel glyph height " + character);

                Texture2D texture = font.atlasTextures[entry.glyph.atlasIndex];
                Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                var atlasPixels = texture.GetPixels32();
                var alphaValues = new HashSet<byte>();
                for (int y = rect.y; y < rect.y + rect.height; y++)
                for (int x = rect.x; x < rect.x + rect.width; x++)
                    alphaValues.Add(atlasPixels[y * texture.width + x].a);
                Assert.That(alphaValues.IsSubsetOf(new HashSet<byte> { 0, 255 }), Is.True,
                    "Antialiased atlas pixels in " + character);
            }
        }

        [Test]
        public void SubtitleAndSignFonts_RenderAtIntegerDesignMultiplesAndPixelAlignedPositions()
        {
            var lines = AssetDatabase.LoadAssetAtPath<Game.Dialogue.SwordLineSet>("Assets/_Project/Data/Dialogue/SwordLines.asset");
            var subtitleFont = lines.Subtitles.font;
            Assert.That(lines.Subtitles.fontSizeReferencePixels / 4f / subtitleFont.faceInfo.pointSize, Is.EqualTo(1f));

            var hud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/GameHud.prefab");
            var bar = hud.GetComponentInChildren<Game.UI.NeroSubtitleBar>(true);
            Assert.That(bar, Is.Not.Null);
            var subtitlePlate = bar.GetComponent<UnityEngine.UI.Image>();
            Assert.That(subtitlePlate, Is.Not.Null);
            Assert.That(subtitlePlate.sprite, Is.Not.Null);
            Assert.That(subtitlePlate.color.a, Is.InRange(0.6f, 0.7f));
            Assert.That(bar.BarRect.anchoredPosition.x % 4f, Is.Zero);
            Assert.That(bar.BarRect.anchoredPosition.y % 4f, Is.Zero);
            Assert.That(bar.BarRect.sizeDelta.x % 4f, Is.Zero);
            Assert.That(bar.BarRect.sizeDelta.y % 4f, Is.Zero);

            var signFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Pixelify Sans Bitmap 8px.asset");
            var signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/TutorialSign.prefab");
            var signLabel = signPrefab.transform.Find("BoardMount/Message").GetComponent<TextMeshPro>();
            var signBoard = signPrefab.transform.Find("BoardMount/Board").GetComponent<SpriteRenderer>();
            Assert.That(signLabel.font, Is.SameAs(signFont));
            Assert.That(signBoard.color.a, Is.EqualTo(1f));
            Assert.That(signBoard.color.r, Is.LessThan(0.25f));
            Assert.That(signLabel.color.r, Is.GreaterThan(0.9f));
            Assert.That(signLabel.fontSize * signLabel.transform.localScale.x * 16f / 100f / signFont.faceInfo.pointSize, Is.EqualTo(1f));
            Assert.That(signLabel.transform.localPosition.x * 16f % 1f, Is.Zero);
            Assert.That(signLabel.transform.localPosition.y * 16f % 1f, Is.Zero);
        }
    }
}
