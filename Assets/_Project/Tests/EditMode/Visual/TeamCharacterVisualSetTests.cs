using System.IO;
using System.Linq;
using Game.Editor.Import;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Tests
{
    public sealed class TeamCharacterVisualSetTests
    {
        const string AnimSetsPath = "Assets/ThirdParty/GothicVania/anim-sets.json";
        const string JohnSheet = "Assets/_Project/Art/Characters/John/john-sheet.png";
        const string JohnSourceSheet = "tools/art-source/john-sheet.png";
        const string BansheeSheet = "Assets/_Project/Art/Enemies/Banshee/banshee-sheet.png";
        const string MuridSheet = "Assets/_Project/Art/Enemies/KanMuridi/kan-muridi-sheet.png";
        const string BulletSheet = "Assets/_Project/Art/Enemies/KanMuridi/kan-kuresi-sheet.png";
        const string PlayerPrefab = "Assets/_Project/Prefabs/Player.prefab";
        const string FlyerPrefab = "Assets/_Project/Prefabs/Enemies/Flyer.prefab";
        const string ProjectilePrefab = "Assets/_Project/Prefabs/Enemies/Projectile_Spit.prefab";
        const string ProjectileAnimation = "Assets/_Project/Data/Visual/SpitterProjectile.anim";

        [Test]
        public void JohnHasRuntimeClipsOnUniformBottomCenterSixteenPpuFrames()
        {
            AnimSetRow row = ReadSet("Assets/_Project/Data/Visual/Player.asset");
            AssertClips(row, "idle", "run", "jump", "fall", "land", "wall_slide", "hurt", "death", "pull_hold", "pull", "pull_release",
                "attack_1", "attack_2", "attack_3", "air_attack");
            Assert.AreEqual(1f, row.visualScale, .001f);
            Assert.AreEqual(41, ReadSidecar(JohnSheet).frames);
            AssertSheet(JohnSheet, new Vector2(.5f, 0f), 39, 41);

            var importer = AssetImporter.GetAtPath(JohnSheet) as TextureImporter;
            Assert.IsNotNull(importer);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,
                importer.GetPlatformTextureSettings("Standalone").textureCompression);

            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>("Assets/_Project/Data/Visual/Player.asset");
            Assert.AreEqual(2, set.Find("fall").frames.Length);
            Assert.AreNotEqual(set.Find("fall").frames[0], set.Find("fall").frames[1]);
        }

        [Test]
        public void JohnLocomotionFramesStayWithinTwoPixelsAndShareTheIdleFootline()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>("Assets/_Project/Data/Visual/Player.asset");
            Assert.IsNotNull(set);
            Sprite[] idle = set.Find("idle").frames;
            var idleBounds = ReadAlphaBounds(JohnSheet, idle[0]);
            int idleHeight = idleBounds.maxY - idleBounds.minY + 1;
            string[] movement = { "idle", "run", "jump", "fall", "wall_slide", "pull_hold", "pull", "pull_release", "hurt" };
            foreach (string clipName in movement)
            foreach (Sprite frame in set.Find(clipName).frames)
            {
                var bounds = ReadAlphaBounds(JohnSheet, frame);
                Assert.LessOrEqual(bounds.maxY - bounds.minY + 1, idleHeight + 2, clipName + " " + frame.name);
                Assert.AreEqual(idleBounds.minY, bounds.minY, clipName + " " + frame.name + " ayak tabanı");
            }
        }

        [Test]
        public void JohnDeathFramesUseOneSourceScaleAndStayWithinIdleHeightLimit()
        {
            SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>("Assets/_Project/Data/Visual/Player.asset");
            Sprite[] idle = set.Find("idle").frames;
            Sprite[] death = set.Find("death").frames;
            var idleBounds = ReadAlphaBounds(JohnSheet, idle[0]);
            int idleHeight = idleBounds.maxY - idleBounds.minY + 1;
            Assert.AreEqual(3, death.Length);

            var rows = new System.Text.StringBuilder("frame | width | height | foot row\n");
            for (int i = 0; i < death.Length; i++)
            {
                var bounds = ReadAlphaBounds(JohnSheet, death[i]);
                int width = bounds.maxX - bounds.minX + 1;
                int height = bounds.maxY - bounds.minY + 1;
                rows.Append(i).Append(" | ").Append(width).Append(" | ").Append(height)
                    .Append(" | ").Append(bounds.minY).Append('\n');
                Assert.LessOrEqual(height, idleHeight + 2, rows.ToString());
                Assert.AreEqual(idleBounds.minY, bounds.minY, "death karelerinin ayak satırı sabit kalmalı");
            }
            TestContext.WriteLine(rows.ToString());
        }

        [Test]
        public void JohnNaturalResolutionBaseFramesArePixelExactCopiesOfArtSource()
        {
            Texture2D generated = LoadPng(JohnSheet);
            Texture2D source = LoadPng(JohnSourceSheet);
            try
            {
                for (int frame = 0; frame < 20; frame++)
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    Assert.AreEqual(source.GetPixel(frame * 64 + x, y), generated.GetPixel(frame * 64 + x, y),
                        $"frame {frame}, ({x},{y})");
            }
            finally
            {
                Object.DestroyImmediate(generated);
                Object.DestroyImmediate(source);
            }
        }

        static Texture2D LoadPng(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false), path);
            return texture;
        }

        static (int minX, int maxX, int minY, int maxY) ReadAlphaBounds(string path, Sprite frame)
        {
            Texture2D texture = LoadPng(path);
            try
            {
                int x0 = Mathf.RoundToInt(frame.rect.x), y0 = Mathf.RoundToInt(frame.rect.y);
                int minX = 64, maxX = -1, minY = 64, maxY = -1;
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    if (texture.GetPixel(x0 + x, y0 + y).a > 0f)
                    {
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                    }
                return (minX, maxX, minY, maxY);
            }
            finally { Object.DestroyImmediate(texture); }
        }

        [Test]
        public void JohnPullAndFallClipsUseDistinctDesignedFrames()
        {
            AnimSetRow row = ReadSet("Assets/_Project/Data/Visual/Player.asset");
            Assert.AreEqual(new[] { 20, 20 }, row.clips.Single(clip => clip.name == "pull_hold").frames);
            Assert.AreEqual(new[] { 21, 22 }, row.clips.Single(clip => clip.name == "pull").frames);
            Assert.AreEqual(new[] { 23, 23 }, row.clips.Single(clip => clip.name == "pull_release").frames);
            Assert.AreEqual(new[] { 12, 12 }, row.clips.Single(clip => clip.name == "fall").frames);
            Assert.AreEqual(new[] { 12, 24 }, row.clips.Single(clip => clip.name == "fall").frameIndices);
        }

        [Test]
        public void BansheeHasFlightAttackAndDeathClipsAndCenteredBodyOffset()
        {
            AnimSetRow row = ReadSet("Assets/_Project/Data/Visual/Flyer.asset");
            AssertClips(row, "idle", "fly", "windup", "attack", "recover", "hurt", "death");
            Assert.AreEqual(-1.25f, row.visualOffset[1], .001f);
            Assert.IsFalse(row.spritesFaceLeft);
            AssertSheet(BansheeSheet, new Vector2(.5f, 0f), 46, 50);
        }

        [Test]
        public void KanMuridiHasSpitterClipsAndThreeFrameBloodSphere()
        {
            AnimSetRow row = ReadSet("Assets/_Project/Data/Visual/Spitter.asset");
            AssertClips(row, "idle", "walk", "windup", "attack", "recover", "hurt", "death");
            Assert.AreEqual(0, row.clips.Single(clip => clip.name == "attack").eventFrame);
            AssertSheet(MuridSheet, new Vector2(.5f, 0f), 42, 46);

            AnimSetRow projectile = ReadSet("Assets/_Project/Data/Visual/SpitterProjectile.asset");
            AssertClips(projectile, "fly");
            Assert.AreEqual(12f, projectile.clips.Single().fps, .001f);
            Assert.IsTrue(projectile.clips.Single().loop);
            AssertSheet(BulletSheet, new Vector2(.5f, .5f));
        }

        [Test]
        public void PlayerVisualKeepsColliderFloorAndHidesArmRigSprites()
        {
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
            Assert.IsNotNull(player);
            CapsuleCollider2D collider = player.GetComponent<CapsuleCollider2D>();
            Transform visual = player.transform.Find("Visual");
            Assert.IsNotNull(collider);
            Assert.IsNotNull(visual);
            Assert.AreEqual(collider.offset.y - collider.size.y * .5f, visual.localPosition.y, .001f);
            Assert.IsFalse(visual.Find("HookArm").GetComponentInChildren<SpriteRenderer>().enabled);
            Assert.IsFalse(visual.Find("SwordArm").GetComponentInChildren<SpriteRenderer>().enabled);
        }

        [Test]
        public void FlyerVisualOffsetCentersTheSpriteCanvasOnItsCollider()
        {
            GameObject flyer = AssetDatabase.LoadAssetAtPath<GameObject>(FlyerPrefab);
            Assert.IsNotNull(flyer);
            BoxCollider2D collider = flyer.GetComponent<BoxCollider2D>();
            Transform visual = flyer.transform.Find("Visual");
            AnimSetRow row = ReadSet("Assets/_Project/Data/Visual/Flyer.asset");
            float runtimeVisualY = visual.localPosition.y + row.visualOffset[1];
            float canvasCenterY = runtimeVisualY + ReadSidecar(BansheeSheet).frameHeight / 2f / 16f;
            Assert.AreEqual(collider.offset.y, canvasCenterY, .001f);
        }

        [Test]
        public void BloodSphereProjectilePrefabPlaysItsThreeFrameLoop()
        {
            GameObject projectile = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePrefab);
            Assert.IsNotNull(projectile);
            Animator animator = projectile.GetComponent<Animator>();
            Assert.IsNotNull(animator);
            AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(controller);
            Assert.AreEqual(1, controller.animationClips.Length);

            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ProjectileAnimation);
            Assert.IsNotNull(clip);
            Assert.AreEqual(12f, clip.frameRate, .001f);
            Assert.IsTrue(AnimationUtility.GetAnimationClipSettings(clip).loopTime);
            EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.AreEqual(1, bindings.Length);
            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            Assert.AreEqual(4, keys.Length);
            Assert.AreNotEqual(keys[0].value, keys[1].value);
            Assert.AreNotEqual(keys[1].value, keys[2].value);
            Assert.AreEqual(keys[0].value, keys[3].value);
            Assert.AreEqual(keys[0].value, projectile.GetComponent<SpriteRenderer>().sprite);
        }

        static AnimSetRow ReadSet(string setPath)
        {
            Assert.IsTrue(AnimSetJsonParser.TryParse(File.ReadAllText(AnimSetsPath), out AnimSetRow[] rows));
            return rows.Single(row => row.set == setPath);
        }

        static void AssertClips(AnimSetRow row, params string[] expected)
        {
            foreach (string name in expected)
            {
                AnimClipRow clip = row.clips.SingleOrDefault(candidate => candidate.name == name);
                Assert.IsNotNull(clip, "Eksik klip: " + name);
                Assert.AreEqual(2, clip.frames.Length, "Klip kare aralığı eksik: " + name);
                Assert.Greater(clip.fps, 0f, "Klip FPS değeri geçersiz: " + name);
                Assert.GreaterOrEqual(clip.frames[0], 0, "Klip başlangıcı negatif: " + name);
                Assert.GreaterOrEqual(clip.frames[1], clip.frames[0], "Klip aralığı ters: " + name);
            }
        }

        static void AssertSheet(string path, Vector2 expectedPivot, int minIdleHeight = 0, int maxIdleHeight = 0)
        {
            SpriteSheetSidecar sidecar = ReadSidecar(path);
            Assert.AreEqual(16, sidecar.ppu);
            Assert.AreEqual(64, sidecar.frameWidth);
            Assert.AreEqual(64, sidecar.frameHeight);
            Assert.AreEqual(sidecar.frames, sidecar.columns);
            Assert.AreEqual(expectedPivot.x, sidecar.pivot[0], .001f);
            Assert.AreEqual(expectedPivot.y, sidecar.pivot[1], .001f);

            byte[] png = File.ReadAllBytes(path);
            Assert.AreEqual(sidecar.frameWidth * sidecar.frames, ReadPngDimension(png, 16));
            Assert.AreEqual(sidecar.frameHeight, ReadPngDimension(png, 20));

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(ImageConversion.LoadImage(texture, png, false), "PNG okunamadı: " + path);
                Color32[] pixels = texture.GetPixels32();
                var colors = pixels.Where(pixel => pixel.a > 0)
                    .Select(pixel => (pixel.r << 16) | (pixel.g << 8) | pixel.b).Distinct().Count();
                Assert.LessOrEqual(colors, 24, "Karakter paleti 24 rengi aşıyor: " + path);
                Assert.IsTrue(pixels.All(pixel => pixel.a == 0 || pixel.a == 255), "Alfa 0 veya 255 olmalı: " + path);

                if (minIdleHeight > 0)
                {
                    int lowestY = sidecar.frameHeight;
                    int highestY = -1;
                    for (int y = 0; y < sidecar.frameHeight; y++)
                    for (int x = 0; x < sidecar.frameWidth; x++)
                    {
                        if (texture.GetPixel(x, y).a <= 0f) continue;
                        lowestY = Mathf.Min(lowestY, y);
                        highestY = Mathf.Max(highestY, y);
                    }
                    int height = highestY - lowestY + 1;
                    Assert.That(height, Is.InRange(minIdleHeight, maxIdleHeight), "Idle kare hedef boya uymuyor: " + path);
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            Assert.AreEqual(sidecar.frames, sprites.Length, "Unity sprite kare sayısı sidecar ile eşleşmiyor: " + path);
            foreach (Sprite sprite in sprites)
            {
                Assert.AreEqual(sidecar.frameWidth, sprite.rect.width);
                Assert.AreEqual(sidecar.frameHeight, sprite.rect.height);
                Assert.AreEqual(16f, sprite.pixelsPerUnit, .001f);
                Assert.AreEqual(expectedPivot.x, sprite.pivot.x / sprite.rect.width, .001f);
                Assert.AreEqual(expectedPivot.y, sprite.pivot.y / sprite.rect.height, .001f);
            }
            if (path == JohnSheet)
            for (int frame = 0; frame < sidecar.frames; frame++)
            {
                Sprite sprite = sprites.Single(candidate => candidate.name == $"john-sheet_{frame}");
                Assert.AreEqual(frame * sidecar.frameWidth, sprite.rect.x, $"frame {frame} x");
                Assert.AreEqual(0f, sprite.rect.y, $"frame {frame} y");
            }
        }

        static SpriteSheetSidecar ReadSidecar(string path)
        {
            string sidecarPath = SpriteSheetSidecar.ResolvePath(path);
            Assert.IsTrue(SpriteSheetSidecar.TryParse(File.ReadAllText(sidecarPath), out SpriteSheetSidecar sidecar));
            return sidecar;
        }

        static int ReadPngDimension(byte[] bytes, int offset)
        {
            return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
        }
    }
}
