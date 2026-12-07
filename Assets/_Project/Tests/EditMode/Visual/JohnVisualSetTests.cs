using System.IO;
using System.Linq;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Visual
{
    public sealed class JohnVisualSetTests
    {
        const string SheetPath = "Assets/_Project/Art/Characters/John/Current/JohnSheet.png";
        const string SetPath = "Assets/_Project/Data/Visual/JohnVisualSet.asset";
        const string SocketPath = "Assets/_Project/Data/Visual/JohnCurrentSpriteSockets.asset";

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
            AssertClip(set, "idle", 6); AssertClip(set, "run_start", 2); AssertClip(set, "run", 8);
            AssertClip(set, "jump", 3); AssertClip(set, "fall", 2); AssertClip(set, "land", 2);
            AssertClip(set, "wall_slide", 4); AssertClip(set, "hurt", 3); AssertClip(set, "death", 6);
            AssertClip(set, "attack_1", 8); AssertClip(set, "attack_2", 4); AssertClip(set, "attack_3", 8); AssertClip(set, "air_attack", 7);
            AssertClip(set, "pull_hold", 1); AssertClip(set, "pull", 2); AssertClip(set, "air", 2);
            Assert.That(set.Find("pull_release"), Is.Not.Null, "legacy fallback is missing");
            Assert.That(set.Find("idle").fps, Is.EqualTo(8f));
            foreach (SpriteAnimClip clip in set.clips.Where(clip => clip.name != "idle"))
                Assert.That(clip.fps, Is.EqualTo(12f), clip.name);
            Assert.That(set.Find("attack_1").eventFrame, Is.EqualTo(3));
            Assert.That(set.Find("attack_2").eventFrame, Is.EqualTo(0));
            Assert.That(set.Find("attack_3").eventFrame, Is.EqualTo(4));
            Assert.That(set.Find("air_attack").eventFrame, Is.EqualTo(3));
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
            Assert.That(authored, Has.Length.EqualTo(49));
            foreach (Sprite frame in authored)
            {
                Assert.That(frame.rect.width, Is.EqualTo(96));
                Assert.That(frame.rect.height, Is.EqualTo(96));
                Assert.That(frame.pixelsPerUnit, Is.EqualTo(16f));
                if (PlayerAnimDriver.TrySourceFrameIndex(frame.name, out int index) && index >= 36 && index < 44)
                {
                    float[] hipX = { 47.75f,48f,47.83f,48.37f,47.9f,48.43f,47.97f,48.5f };
                    int[] footY = { 94,94,94,95,95,95,95,94 };
                    int offset = index - 36;
                    Assert.That(frame.pivot.x, Is.EqualTo(hipX[offset]).Within(.001f));
                    Assert.That(frame.pivot.y, Is.EqualTo(96f - footY[offset] - .5f).Within(.001f));
                }
                else
                {
                    Assert.That(frame.pivot.x, Is.EqualTo(48f).Within(.001f));
                    Assert.That(frame.pivot.y, Is.EqualTo(.5f).Within(.001f));
                }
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
                foreach (string clipName in new[] { "idle", "hurt", "pull_hold", "pull" })
                    foreach (Sprite sprite in set.Find(clipName).frames)
                        Assert.That(FootRow(texture, sprite), Is.EqualTo(95), clipName + " " + sprite.name);
                Assert.That(set.Find("attack_1").frames.Select(sprite => FootRow(texture, sprite)), Is.EqualTo(new[] {94,94,94,95,95,95,95,94}));
                Assert.That(set.Find("attack_2").frames.Select(sprite => FootRow(texture, sprite)), Is.EqualTo(new[] {94,95,95,94}));
                Assert.That(set.Find("attack_3").frames.Select(sprite => FootRow(texture, sprite)), Is.EqualTo(new[] {93,93,93,95,95,95,94,93}));
                Assert.That(FootRow(texture, set.Find("run_start").frames[0]), Is.EqualTo(92), "run_start airborne frame");
                Assert.That(FootRow(texture, set.Find("run_start").frames[1]), Is.EqualTo(95), "run_start grounded frame");
                Sprite[] run = set.Find("run").frames;
                for (int i = 0; i < run.Length; i++)
                {
                    int expected = i == 0 ? 92 : i == 4 ? 93 : 95;
                    Assert.That(FootRow(texture, run[i]), Is.EqualTo(expected), "run measured foot row " + i);
                }
            }
            finally { Object.DestroyImmediate(texture); }
        }

        [Test]
        public void V2SocketsPointAtOpaquePixelsForEveryAuthoredFrame()
        {
            SpriteSocketSet sockets = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>("Assets/_Project/Data/Visual/JohnCurrentSpriteSockets.asset");
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            Assert.That(sockets, Is.Not.Null);
            Assert.That(sockets.Frames, Has.Length.EqualTo(68));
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

        [Test]
        public void NewRunAndHookSocketsCarryMeasuredLeanAndPivotOffsets()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            SpriteSocketSet sockets = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(SocketPath);
            Assert.That(set.Find("run").frames, Has.Length.EqualTo(8));
            Assert.That(set.Find("run").fps, Is.EqualTo(12f));
            Assert.That(set.Find("pull_hold").fps, Is.EqualTo(12f));
            float[] lean = { 27f, 31f, 35f, 78.1f, 78.1f };
            Vector2[] hook = { new(60f,60.5f), new(58f,64.5f), new(56f,66.5f), new(71f,70.5f), new(71f,70.5f) };
            Vector2[] sword = { new(36f,69f), new(36f,69f), new(37f,69f), new(44f,67f), new(44f,67f) };
            int firstHookFrame = 56;
            for (int i = 0; i < lean.Length; i++)
            {
                int frame = firstHookFrame + i;
                Assert.That(sockets.TryGetSpriteLeanDegrees(frame, out float actualLean), Is.True);
                Assert.That(actualLean, Is.EqualTo(lean[i]).Within(.001f));
                Assert.That(sockets.TryGetPixel(frame, "hook_hand", out Vector2 actualHook), Is.True);
                Assert.That(actualHook, Is.EqualTo(hook[i]));
                Assert.That(sockets.TryGetPixel(frame, "sword_grip", out Vector2 actualSword), Is.True);
                Assert.That(actualSword, Is.EqualTo(sword[i]));
            }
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
