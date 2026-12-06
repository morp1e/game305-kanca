using System.IO;
using System.Linq;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Visual
{
    public sealed class JohnV2VisualSetTests
    {
        const string SheetPath = "Assets/_Project/Art/Characters/John/v2/john-v2-sheet.png";
        const string SetPath = "Assets/_Project/Data/Visual/JohnVisualSet_v2.asset";

        [Test]
        public void SetHasAuthoredClipCountsAndNativePixelImportSettings()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            Assert.That(set, Is.Not.Null);
            Assert.That(set.visualScale, Is.EqualTo(1f));
            AssertClip(set, "idle", 6); AssertClip(set, "run_start", 2); AssertClip(set, "run", 6);
            AssertClip(set, "jump", 3); AssertClip(set, "fall", 2); AssertClip(set, "land", 2);
            AssertClip(set, "wall_slide", 4); AssertClip(set, "hurt", 3); AssertClip(set, "death", 7);
            foreach (string missingArt in new[] { "attack_1", "attack_2", "attack_3", "air_attack", "pull_hold", "pull", "air", "pull_release" })
                Assert.That(set.Find(missingArt), Is.Not.Null, missingArt + " legacy fallback is missing");
            Assert.That(set.Find("idle").fps, Is.EqualTo(8f));
            foreach (SpriteAnimClip clip in set.clips.Where(clip => clip.name != "idle"))
                Assert.That(clip.fps, Is.EqualTo(12f), clip.name);

            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(16f));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.mipmapEnabled, Is.False);
        }

        [Test]
        public void AuthoredFramesUseNinetySixPixelPivotAndOpaqueAlphaOnly()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            Sprite[] authored = set.clips.Where(clip => new[] { "idle", "run_start", "run", "jump", "fall", "land", "wall_slide", "hurt", "death" }
                .Contains(clip.name)).SelectMany(clip => clip.frames).Distinct().ToArray();
            Assert.That(authored, Has.Length.EqualTo(35));
            foreach (Sprite frame in authored)
            {
                Assert.That(frame.rect.width, Is.EqualTo(96));
                Assert.That(frame.rect.height, Is.EqualTo(96));
                Assert.That(frame.pixelsPerUnit, Is.EqualTo(16f));
                Assert.That(frame.pivot.x, Is.EqualTo(48f).Within(.001f));
                Assert.That(frame.pivot.y, Is.EqualTo(.5f).Within(.001f));
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(SheetPath), false), Is.True);
                foreach (Color32 pixel in texture.GetPixels32()) Assert.That(pixel.a, Is.EqualTo(0).Or.EqualTo(255));
                foreach (Sprite frame in set.Find("death").frames)
                    Assert.That(OpaquePixelCount(texture, frame), Is.GreaterThan(0), frame.name + " death opak piksel");
            }
            finally { Object.DestroyImmediate(texture); }
        }

        [Test]
        public void GroundedIdleRunAndHurtFramesKeepMeasuredFootRowAt95()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(SheetPath), false), Is.True);
                foreach (string clipName in new[] { "idle", "run_start", "hurt" })
                    foreach (Sprite sprite in set.Find(clipName).frames)
                        Assert.That(FootRow(texture, sprite), Is.EqualTo(95), clipName + " " + sprite.name);
                Sprite[] run = set.Find("run").frames;
                for (int i = 0; i < run.Length; i++)
                    Assert.That(FootRow(texture, run[i]), Is.EqualTo(i == 1 ? 92 : 95), "run " + i + " (documented airborne pose exception)");
            }
            finally { Object.DestroyImmediate(texture); }
        }

        static int FootRow(Texture2D texture, Sprite sprite)
        {
            int x0 = Mathf.RoundToInt(sprite.rect.x), y0 = Mathf.RoundToInt(sprite.rect.y);
            int foot = -1;
            for (int y = 0; y < 96; y++)
                for (int x = 0; x < 96; x++)
                    if (texture.GetPixel(x0 + x, y0 + 95 - y).a > .5f) foot = y;
            return foot;
        }

        static int OpaquePixelCount(Texture2D texture, Sprite sprite)
        {
            int x0 = Mathf.RoundToInt(sprite.rect.x), y0 = Mathf.RoundToInt(sprite.rect.y), count = 0;
            for (int y = 0; y < 96; y++)
                for (int x = 0; x < 96; x++)
                    if (texture.GetPixel(x0 + x, y0 + y).a > .5f) count++;
            return count;
        }

        static void AssertClip(SpriteAnimSet set, string name, int count) =>
            Assert.That(set.Find(name)?.frames, Has.Length.EqualTo(count), name);
    }
}
