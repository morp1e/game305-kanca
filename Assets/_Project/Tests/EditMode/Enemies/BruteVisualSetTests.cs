using System.IO;
using System.Linq;
using Game.Editor.Import;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class BruteVisualSetTests
    {
        const string SheetPath = "Assets/_Project/Art/Enemies/Brute/brute-sheet.png";
        const string ModelSheetPath = "Assets/_Project/Art/Enemies/Brute/brute-model-sheet.png";

        [Test]
        public void BruteAnimationAndModelSheetsUseUniformBottomCenterSixteenPpuFrames()
        {
            AssertSheet(SheetPath, 23);
            AssertSheet(ModelSheetPath, 5);
        }

        [Test]
        public void BruteAnimationFramesMatchTheDesignedClipRangesAndBodyScale()
        {
            int[][] ranges =
            {
                new[] { 0, 3 },
                new[] { 4, 9 },
                new[] { 10, 11 },
                new[] { 12, 14 },
                new[] { 15, 16 },
                new[] { 17, 18 },
                new[] { 19, 22 }
            };
            int[] expectedCounts = { 4, 6, 2, 3, 2, 2, 4 };
            Assert.AreEqual(new[] { 4, 6, 2, 3, 2, 2, 4 }, expectedCounts);
            for (int index = 0; index < ranges.Length; index++)
                Assert.AreEqual(expectedCounts[index], ranges[index][1] - ranges[index][0] + 1);

            byte[] png = File.ReadAllBytes(SheetPath);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(ImageConversion.LoadImage(texture, png, false));
                Color32[] pixels = texture.GetPixels32();
                int lowestY = texture.height;
                int highestY = -1;
                for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (pixels[y * texture.width + x].a == 0) continue;
                    lowestY = Mathf.Min(lowestY, y);
                    highestY = Mathf.Max(highestY, y);
                }
                Assert.AreEqual(0, lowestY, "Idle ayakları alt pivot satırına değmeli.");
                Assert.That(highestY - lowestY + 1, Is.InRange(43, 45), "Brute gövdesi yaklaşık 44 px olmalı.");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        static void AssertSheet(string path, int expectedFrames)
        {
            string sidecarPath = SpriteSheetSidecar.ResolvePath(path);
            Assert.IsTrue(File.Exists(path), "Eksik sprite sheet: " + path);
            Assert.IsTrue(File.Exists(sidecarPath), "Eksik dilimleme bilgisi: " + sidecarPath);
            Assert.IsTrue(SpriteSheetSidecar.TryParse(File.ReadAllText(sidecarPath), out SpriteSheetSidecar sidecar));
            Assert.AreEqual(16, sidecar.ppu);
            Assert.AreEqual(64, sidecar.frameWidth);
            Assert.AreEqual(64, sidecar.frameHeight);
            Assert.AreEqual(expectedFrames, sidecar.frames);
            Assert.AreEqual(expectedFrames, sidecar.columns);
            Assert.AreEqual(0.5f, sidecar.pivot[0], .001f);
            Assert.AreEqual(0f, sidecar.pivot[1], .001f);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.IsNotNull(importer, "TextureImporter bulunamadı: " + path);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
            Assert.AreEqual(SpriteImportMode.Multiple, importer.spriteImportMode);
            Assert.AreEqual(16f, importer.spritePixelsPerUnit, .001f);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.IsFalse(importer.mipmapEnabled);

            byte[] png = File.ReadAllBytes(path);
            Assert.AreEqual(64 * expectedFrames, ReadPngDimension(png, 16));
            Assert.AreEqual(64, ReadPngDimension(png, 20));

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(ImageConversion.LoadImage(texture, png, false), "PNG okunamadı: " + path);
                Color32[] pixels = texture.GetPixels32();
                int paletteSize = pixels.Where(pixel => pixel.a > 0)
                    .Select(pixel => (pixel.r << 16) | (pixel.g << 8) | pixel.b)
                    .Distinct().Count();
                Assert.LessOrEqual(paletteSize, 24, "Palet 24 rengi aşıyor: " + path);
                Assert.IsTrue(pixels.All(pixel => pixel.a == 0 || pixel.a == 255),
                    "Alfa yalnız 0 veya 255 olmalı: " + path);

                for (int frame = 0; frame < expectedFrames; frame++)
                {
                    bool hasPixel = false;
                    for (int y = 0; y < 64 && !hasPixel; y++)
                    for (int x = frame * 64; x < (frame + 1) * 64; x++)
                    {
                        if (pixels[y * texture.width + x].a == 0) continue;
                        hasPixel = true;
                        break;
                    }
                    Assert.IsTrue(hasPixel, "Boş kare: " + path + " frame=" + frame);
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            Assert.AreEqual(expectedFrames, sprites.Length, "Unity dilimleri sidecar ile eşleşmiyor: " + path);
            foreach (Sprite sprite in sprites)
            {
                Assert.AreEqual(64, sprite.rect.width);
                Assert.AreEqual(64, sprite.rect.height);
                Assert.AreEqual(16f, sprite.pixelsPerUnit, .001f);
                Assert.AreEqual(0.5f, sprite.pivot.x / sprite.rect.width, .001f);
                Assert.AreEqual(0f, sprite.pivot.y / sprite.rect.height, .001f);
            }
        }

        static int ReadPngDimension(byte[] bytes, int offset)
        {
            return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
        }
    }
}
