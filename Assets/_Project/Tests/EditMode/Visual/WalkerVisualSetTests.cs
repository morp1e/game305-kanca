using System;
using System.IO;
using System.Linq;
using Game.Editor.Import;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class WalkerVisualSetTests
    {
        const string SheetPath = "Assets/_Project/Art/Enemies/Walker/walker-sheet.png";

        [Serializable]
        sealed class WalkerSheetData
        {
            public int ppu;
            public int frameWidth;
            public int frameHeight;
            public int frames;
            public int columns;
            public float[] pivot;
            public string[] palette;
            public AnimationData[] animations;
        }

        [Serializable]
        sealed class AnimationData
        {
            public string name;
            public int start;
            public int count;
            public float fps;
            public bool loop;
            public int eventFrame;
        }

        [Test]
        public void WalkerSheetUsesSixteenPpuTwentyColorFramesAndBottomCenterPivot()
        {
            Assert.IsTrue(PixelSpriteImporter.ShouldProcessPixelTexture(SheetPath),
                "Walker sheet must use the project pixel import rules.");
            SpriteSheetSidecar importerData = ReadImporterSidecar();
            Assert.AreEqual(16, importerData.ppu);
            Assert.AreEqual(48, importerData.frameWidth);
            Assert.AreEqual(48, importerData.frameHeight);
            Assert.AreEqual(23, importerData.frames);
            Assert.AreEqual(23, importerData.columns);
            Assert.AreEqual(new[] { .5f, 0f }, importerData.pivot);

            WalkerSheetData data = JsonUtility.FromJson<WalkerSheetData>(File.ReadAllText(SheetPath + ".slice.json"));
            Assert.AreEqual(20, data.palette.Length);
            Assert.AreEqual(7, data.animations.Length);
            AssertAnimation(data, "idle", 0, 4, 8, true, -1);
            AssertAnimation(data, "walk", 4, 6, 12, true, -1);
            AssertAnimation(data, "windup", 10, 2, 5, false, -1);
            AssertAnimation(data, "attack", 12, 3, 3.75f, false, 1);
            AssertAnimation(data, "recover", 15, 2, 2, false, -1);
            AssertAnimation(data, "hurt", 17, 2, 12, false, -1);
            AssertAnimation(data, "death", 19, 4, 8, false, -1);

            byte[] png = File.ReadAllBytes(SheetPath);
            Assert.AreEqual(48 * 23, ReadPngDimension(png, 16));
            Assert.AreEqual(48, ReadPngDimension(png, 20));

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(ImageConversion.LoadImage(texture, png, false));
                Color32[] pixels = texture.GetPixels32();
                Color32[] opaque = pixels.Where(pixel => pixel.a == 255).ToArray();
                int colorCount = opaque
                    .Select(pixel => (pixel.r << 16) | (pixel.g << 8) | pixel.b)
                    .Distinct()
                    .Count();
                Assert.LessOrEqual(colorCount, 20);
                Assert.IsTrue(pixels.All(pixel => pixel.a == 0 || pixel.a == 255));
                Assert.IsTrue(opaque.All(pixel =>
                    !(pixel.r < 80 && pixel.g > 150 && pixel.b < 80 &&
                      pixel.g - pixel.r > 45 && pixel.g - pixel.b > 45)));
                Assert.IsTrue(opaque.Any(pixel => pixel.r == 183 && pixel.g == 198 && pixel.b == 137),
                    "Soluk yeşil göz rengi sheet'te korunmalı.");
                AssertFrameHeight(texture, 0, 40);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            Assert.AreEqual(23, sprites.Length);
            foreach (Sprite sprite in sprites)
            {
                Assert.AreEqual(48, sprite.rect.width);
                Assert.AreEqual(48, sprite.rect.height);
                Assert.AreEqual(16f, sprite.pixelsPerUnit, .001f);
                Vector2 normalizedPivot = new Vector2(
                    sprite.pivot.x / sprite.rect.width,
                    sprite.pivot.y / sprite.rect.height);
                Assert.That(normalizedPivot.x, Is.EqualTo(importerData.pivot[0]).Within(.001f));
                Assert.That(normalizedPivot.y, Is.EqualTo(importerData.pivot[1]).Within(.001f));
            }
        }

        static void AssertAnimation(WalkerSheetData data, string name, int start, int count, float fps,
            bool loop, int eventFrame)
        {
            AnimationData animation = data.animations.SingleOrDefault(row => row.name == name);
            Assert.IsNotNull(animation, "Eksik Walker klibi: " + name);
            Assert.AreEqual(start, animation.start, name + " başlangıç karesi");
            Assert.AreEqual(count, animation.count, name + " kare sayısı");
            Assert.AreEqual(fps, animation.fps, .001f, name + " FPS");
            Assert.AreEqual(loop, animation.loop, name + " loop");
            Assert.AreEqual(eventFrame, animation.eventFrame, name + " event frame");
        }

        static void AssertFrameHeight(Texture2D texture, int frame, int expectedHeight)
        {
            int lowest = texture.height;
            int highest = -1;
            for (int y = 0; y < texture.height; y++)
            for (int x = frame * 48; x < (frame + 1) * 48; x++)
            {
                if (texture.GetPixel(x, y).a <= 0f) continue;
                lowest = Mathf.Min(lowest, y);
                highest = Mathf.Max(highest, y);
            }
            Assert.AreEqual(expectedHeight, highest - lowest + 1, "Idle gövde yüksekliği");
        }

        static SpriteSheetSidecar ReadImporterSidecar()
        {
            string path = SpriteSheetSidecar.ResolvePath(SheetPath);
            Assert.IsTrue(SpriteSheetSidecar.TryParse(File.ReadAllText(path), out SpriteSheetSidecar sidecar));
            return sidecar;
        }

        static int ReadPngDimension(byte[] bytes, int offset)
        {
            return (bytes[offset] << 24) | (bytes[offset + 1] << 16) |
                   (bytes[offset + 2] << 8) | bytes[offset + 3];
        }
    }
}
