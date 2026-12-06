using System.IO;
using System.Linq;
using Game.Player;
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
        const string SocketPath = "Assets/_Project/Data/Visual/JohnV2SpriteSockets.asset";

        [TestCase("Assets/_Project/Prefabs/Player.prefab")]
        [TestCase("Assets/_Project/Prefabs/PlayerRig.prefab")]
        public void PlayerPrefabsKeepV2AnimationAndSocketAssets(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            SpriteAnimSet expectedSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            SpriteSocketSet expectedSockets = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(SocketPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(expectedSet, Is.Not.Null);
            Assert.That(expectedSockets, Is.Not.Null);

            SpriteAnimPlayer[] animPlayers = prefab.GetComponentsInChildren<SpriteAnimPlayer>(true);
            PlayerArmRig[] armRigs = prefab.GetComponentsInChildren<PlayerArmRig>(true);
            PlayerAnimDriver[] drivers = prefab.GetComponentsInChildren<PlayerAnimDriver>(true);
            Assert.That(animPlayers, Is.Not.Empty, prefabPath + " animation players");
            Assert.That(armRigs, Is.Not.Empty, prefabPath + " arm rigs");
            Assert.That(drivers, Is.Not.Empty, prefabPath + " animation drivers");
            foreach (SpriteAnimPlayer anim in animPlayers)
                Assert.That(new SerializedObject(anim).FindProperty("set").objectReferenceValue, Is.SameAs(expectedSet), prefabPath + " animation set");
            foreach (PlayerArmRig rig in armRigs)
                Assert.That(rig.SocketSet, Is.SameAs(expectedSockets), prefabPath + " arm rig sockets");
            foreach (PlayerAnimDriver driver in drivers)
                Assert.That(new SerializedObject(driver).FindProperty("socketSet").objectReferenceValue, Is.SameAs(expectedSockets), prefabPath + " animation driver sockets");

            Assert.That(expectedSet.Find("run_start"), Is.Not.Null, prefabPath + " run_start clip");
        }

        [Test]
        public void SetHasAuthoredClipCountsAndNativePixelImportSettings()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            Assert.That(set, Is.Not.Null);
            Assert.That(set.visualScale, Is.EqualTo(1f));
            AssertClip(set, "idle", 6); AssertClip(set, "run_start", 2); AssertClip(set, "run", 6);
            AssertClip(set, "jump", 3); AssertClip(set, "fall", 2); AssertClip(set, "land", 2);
            AssertClip(set, "wall_slide", 4); AssertClip(set, "hurt", 3); AssertClip(set, "death", 6);
            AssertClip(set, "attack_1", 7); AssertClip(set, "attack_2", 7); AssertClip(set, "attack_3", 7); AssertClip(set, "air_attack", 7);
            AssertClip(set, "pull_hold", 1); AssertClip(set, "pull", 2); AssertClip(set, "air", 2);
            Assert.That(set.Find("pull_release"), Is.Not.Null, "legacy fallback is missing");
            Assert.That(set.Find("idle").fps, Is.EqualTo(8f));
            foreach (SpriteAnimClip clip in set.clips.Where(clip => clip.name != "idle"))
                Assert.That(clip.fps, Is.EqualTo(12f), clip.name);
            Assert.That(set.Find("attack_1").eventFrame, Is.EqualTo(3));
            Assert.That(set.Find("death").loop, Is.False);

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
            Sprite[] authored = set.clips.Where(clip => new[] { "idle", "run_start", "run", "jump", "fall", "land", "wall_slide", "hurt", "death", "attack_1", "pull_hold", "pull", "air" }
                .Contains(clip.name)).SelectMany(clip => clip.frames).Distinct().ToArray();
            Assert.That(authored, Has.Length.EqualTo(46));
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
                foreach (string clipName in new[] { "idle", "run_start", "hurt", "attack_1", "pull_hold", "pull" })
                    foreach (Sprite sprite in set.Find(clipName).frames)
                        Assert.That(FootRow(texture, sprite), Is.EqualTo(95), clipName + " " + sprite.name);
                Sprite[] run = set.Find("run").frames;
                for (int i = 0; i < run.Length; i++)
                    Assert.That(FootRow(texture, run[i]), Is.EqualTo(95), "run grounded alignment " + i);
            }
            finally { Object.DestroyImmediate(texture); }
        }

        [Test]
        public void V2SocketsPointAtOpaquePixelsForEveryAuthoredFrame()
        {
            SpriteSocketSet sockets = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>("Assets/_Project/Data/Visual/JohnV2SpriteSockets.asset");
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            Assert.That(sockets, Is.Not.Null);
            Assert.That(sockets.Frames, Has.Length.EqualTo(46));
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(SheetPath), false), Is.True);
                foreach (SpriteSocketSet.Frame socket in sockets.Frames)
                foreach (string name in new[] { "shoulder", "hook_hand", "sword_grip" })
                {
                    Assert.That(sockets.TryGetPixel(socket.index, name, out Vector2 point), Is.True);
                    Sprite sprite = set.clips.SelectMany(clip => clip.frames).First(frame => frame.name.EndsWith("_" + socket.index));
                    int x = Mathf.RoundToInt(sprite.rect.x) + Mathf.RoundToInt(point.x);
                    int y = Mathf.RoundToInt(sprite.rect.y) + 95 - Mathf.RoundToInt(point.y);
                    Assert.That(texture.GetPixel(x, y).a, Is.GreaterThan(.5f), name + " frame " + socket.index);
                }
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
