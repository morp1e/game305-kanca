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
            Assert.That(font.atlasRenderMode, Is.EqualTo(GlyphRenderMode.RASTER));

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
    }
}
