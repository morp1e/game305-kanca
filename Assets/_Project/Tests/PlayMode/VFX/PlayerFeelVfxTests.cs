using System.Collections;
using System.IO;
using System.Reflection;
using Game.Combat;
using Game.Input;
using Game.Level;
using Game.Player;
using Game.VFX;
using Game.Hook;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.VFX
{
    public class PlayerFeelVfxTests
    {
        [UnityTest]
        public IEnumerator NonLethalDamageShowsWhiteFlashAndPooledImpact()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            bool hadReduceFlashing = PlayerPrefs.HasKey("a11y.reduceFlashing");
            int previousReduceFlashing = PlayerPrefs.GetInt("a11y.reduceFlashing", 0);
            PlayerPrefs.SetInt("a11y.reduceFlashing", 0);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            PlayerFeelVfx feel = player.GetComponent<PlayerFeelVfx>();
            SpriteRenderer bodyRenderer = player.transform.Find("Visual").GetComponent<SpriteRenderer>();
            Assert.IsNotNull(health);
            Assert.IsNotNull(feel);
            yield return null;

            health.TakeHit(new HitInfo(1f, Vector2.left, 0f, player));
            Assert.That(feel.Burst.TotalEmittedCount, Is.GreaterThan(0), "hasar darbe partikülü havuzdan çıkarılmalı");
            yield return null;
            Assert.That(bodyRenderer.enabled, Is.True, "ilk i-frame gizlenmesi kısa hasar flaşını kapatmamalı");
            Assert.That(bodyRenderer.color, Is.EqualTo(Color.white));
            Assert.That(bodyRenderer.sharedMaterial.name, Is.EqualTo("PlayerDamageFlashRuntime"), "sprite alfa silüeti beyaz flaş materyaliyle gösterilmeli");
            yield return new WaitForSeconds(feel.Tuning.damageFlashSeconds + 0.02f);
            Assert.That(bodyRenderer.color, Is.EqualTo(Color.white), "sprite tint başlangıç beyazına dönmeli");

            Object.Destroy(player);
            if (hadReduceFlashing) PlayerPrefs.SetInt("a11y.reduceFlashing", previousReduceFlashing);
            else PlayerPrefs.DeleteKey("a11y.reduceFlashing");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ParticleBurstReusesReleasedParticleObjects()
        {
            var host = new GameObject("ParticleBurstTest");
            var burst = host.AddComponent<ParticleBurst>();
            var texture = new Texture2D(2, 2);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(.5f, .5f), 16f);

            burst.Emit(sprite, Vector2.zero, 3, .05f, 1f, Color.white, 1f, 1f, 0);
            Assert.That(burst.ActiveParticleCount, Is.EqualTo(3));
            yield return new WaitForSeconds(.1f);
            Assert.That(burst.ActiveParticleCount, Is.Zero);
            Assert.That(burst.PooledParticleCount, Is.EqualTo(3));

            burst.Emit(sprite, Vector2.one, 3, .5f, 1f, Color.red, 1f, 1f, 2);
            Assert.That(burst.ActiveParticleCount, Is.EqualTo(3));
            Assert.That(burst.PooledParticleCount, Is.Zero);
            Assert.That(burst.TotalEmittedCount, Is.EqualTo(6));

            Object.Destroy(host);
            Object.Destroy(sprite);
            Object.Destroy(texture);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ActualPlayerPrefabKeepsPixelVisualAtUnitScaleDuringJumpFallLandingAndPull()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            GameObject floor = CreateFloor();
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab, new Vector3(0f, 4f, 0f), Quaternion.identity);
            Transform visual = player.transform.Find("Visual");
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerInputReader input = player.GetComponent<PlayerInputReader>();
            GrappleHook hook = player.GetComponent<GrappleHook>();
            Assert.IsNotNull(visual);
            Assert.IsNotNull(motor);
            hook.enabled = false;

            for (int step = 0; step < 8; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "serbest düşüş");
            }

            motor.Velocity = Vector2.down * 20f;
            for (int step = 0; step < 120 && !motor.IsGrounded; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "sert iniş");
            }

            Assert.IsTrue(motor.IsGrounded);
            input.SetJumpHeldOverride(true);
            input.TriggerJumpForTest();
            for (int step = 0; step < 12; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "zıplama");
            }

            typeof(GrappleHook).GetProperty("State").GetSetMethod(true)
                .Invoke(hook, new object[] { HookState.Pulling });
            typeof(GrappleHook).GetProperty("ActivePoint").GetSetMethod(true)
                .Invoke(hook, new object[] { (Vector2)player.transform.position + Vector2.right * 5f });
            motor.Velocity = Vector2.right * 20f;
            for (int step = 0; step < 8; step++)
            {
                yield return new WaitForFixedUpdate();
                AssertUnitScale(visual, "kanca çekişi");
            }

            Object.Destroy(player);
            Object.Destroy(floor);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ActualPlayerPrefabDeathKeepsOpaquePixelsAndTransformsStableOnEveryFrame()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.IsNotNull(prefab);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            Transform visual = player.transform.Find("Visual");
            SpriteRenderer bodyRenderer = visual.GetComponent<SpriteRenderer>();
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            PlayerFeelVfx feel = player.GetComponent<PlayerFeelVfx>();
            PlayerAnimDriver animDriver = visual.GetComponent<PlayerAnimDriver>();
            SpriteAnimPlayer animPlayer = visual.GetComponent<SpriteAnimPlayer>();
            RespawnController respawn = player.GetComponent<RespawnController>();
            Assert.IsNotNull(bodyRenderer);
            Assert.IsNotNull(health);
            Assert.IsNotNull(feel);
            Assert.IsNotNull(animDriver);
            Assert.IsNotNull(respawn);

            SpriteAnimSet visualSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>("Assets/_Project/Data/Visual/Player.asset");
            Assert.IsNotNull(visualSet);
            SpriteAnimClip idleClip = visualSet.Find("idle");
            Assert.IsNotNull(idleClip);
            OpaqueBounds idleOpaque = GetOpaqueBounds(idleClip.frames[0]);
            int maxDeathOpaqueWidth = Mathf.CeilToInt(idleOpaque.width * 2.5f);
            yield return null;
            Vector3 playerScale = player.transform.localScale;
            Vector3 visualScale = visual.localScale;
            int previousCaptureFramerate = Time.captureFramerate;
            Time.captureFramerate = 60;
            try
            {
                health.TakeHit(new HitInfo(health.MaxHealth, Vector2.zero, 0f, player));
                Assert.That(feel.Burst.TotalEmittedCount, Is.GreaterThan(0), "ölüm partikülleri ölüm animasyonu sırasında başlamalı");
                Assert.That(animDriver.ActiveClipName, Is.EqualTo("death"));
                Assert.That(animPlayer.GetClipDuration("death"), Is.GreaterThan(0f));

                var seenFrames = new System.Collections.Generic.HashSet<string>();
                for (int frame = 0; frame < 40 && respawn.IsDeathAnimationPending; frame++)
                {
                    yield return new WaitForFixedUpdate();
                    yield return null;
                    if (!respawn.IsDeathAnimationPending) break;
                    OpaqueBounds opaque = GetOpaqueBounds(bodyRenderer.sprite);
                    string spriteName = bodyRenderer.sprite != null ? bodyRenderer.sprite.name : "null";
                    Debug.Log($"JOHN_DEATH_FRAME frame={frame} sprite={spriteName} opaque={opaque.width}x{opaque.height} bottom={opaque.minY} idle={idleOpaque.width}x{idleOpaque.height} bottom={idleOpaque.minY}");
                    seenFrames.Add(spriteName);
                    Assert.That(opaque.height, Is.LessThanOrEqualTo(idleOpaque.height + 2), spriteName + " opak yükseklik");
                    Assert.That(opaque.width, Is.LessThanOrEqualTo(maxDeathOpaqueWidth),
                        spriteName + " opak genişlik (idle genişliğinin 2.5 katı üst sınır)");
                    Assert.That(opaque.minY, Is.EqualTo(idleOpaque.minY), spriteName + " opak ayak satırı");
                    Assert.That(player.transform.localScale, Is.EqualTo(playerScale), spriteName + " player scale");
                    Assert.That(visual.localScale, Is.EqualTo(visualScale), spriteName + " Visual scale");
                }

                Assert.That(seenFrames.Count, Is.EqualTo(3), "Üç gerçek John death karesinin tamamı gözlenmeli.");
            }
            finally
            {
                Time.captureFramerate = previousCaptureFramerate;
                Object.Destroy(player);
            }
        }

        static void AssertUnitScale(Transform visual, string phase)
        {
            Assert.That(visual.localScale.y, Is.EqualTo(1f).Within(.0001f), phase);
            Assert.That(Mathf.Abs(visual.localScale.x), Is.EqualTo(1f).Within(.0001f), phase);
        }

        struct OpaqueBounds
        {
            public int minX, minY, maxX, maxY;
            public int width => maxX - minX + 1;
            public int height => maxY - minY + 1;
        }

        static OpaqueBounds GetOpaqueBounds(Sprite sprite)
        {
            Assert.IsNotNull(sprite);
            Texture2D texture = sprite.texture;
            bool ownsTexture = false;
            bool readSourcePng = false;
            try
            {
                if (!texture.isReadable)
                {
                    string assetPath = AssetDatabase.GetAssetPath(sprite);
                    byte[] png = File.ReadAllBytes(Path.GetFullPath(assetPath));
                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    Assert.IsTrue(texture.LoadImage(png), "Sprite kaynak PNG olarak okunmalı: " + assetPath);
                    ownsTexture = true;
                    readSourcePng = true;
                }

                Rect rect = readSourcePng ? sprite.rect : sprite.textureRect;
                int left = Mathf.RoundToInt(rect.xMin);
                int bottom = Mathf.RoundToInt(rect.yMin);
                int right = Mathf.RoundToInt(rect.xMax);
                int top = Mathf.RoundToInt(rect.yMax);
                Color32[] pixels = texture.GetPixels32();
                int textureWidth = texture.width;
                var bounds = new OpaqueBounds
                {
                    minX = Mathf.RoundToInt(rect.width), minY = Mathf.RoundToInt(rect.height),
                    maxX = -1, maxY = -1
                };
                for (int y = bottom; y < top; y++)
                for (int x = left; x < right; x++)
                {
                    if (pixels[y * textureWidth + x].a == 0) continue;
                    bounds.minX = Mathf.Min(bounds.minX, x - left);
                    bounds.maxX = Mathf.Max(bounds.maxX, x - left);
                    bounds.minY = Mathf.Min(bounds.minY, y - bottom);
                    bounds.maxY = Mathf.Max(bounds.maxY, y - bottom);
                }
                Assert.That(bounds.width, Is.GreaterThan(0), sprite.name + " opak piksel içermeli");
                return bounds;
            }
            finally
            {
                if (ownsTexture) Object.DestroyImmediate(texture);
            }
        }

        [UnityTest]
        public IEnumerator HeavyLanding_EmitsDustAndLeavesColliderUnchanged_ReducedEffectsSuppressesDust()
        {
            var tuning = ScriptableObject.CreateInstance<FeelVfxTuning>();
            var movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            var texture = new Texture2D(2, 2);
            tuning.dustSprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
            tuning.lightLandingSpeed = 5f;
            tuning.heavyLandingSpeed = 12f;
            GameObject floor = CreateFloor();
            GameObject root = CreatePlayer(tuning, movementTuning, out PlayerMotor motor,
                out Rigidbody2D body, out BoxCollider2D collider, out PlayerFeelVfx feel);
            Vector2 colliderSize = collider.size;
            Vector2 colliderOffset = collider.offset;
            float maximumDownwardSpeed = 0f;

            Debug.Log($"[VFX fall] phase=full dt={Time.fixedDeltaTime} start={body.position} velocity={body.linearVelocity} threshold={tuning.heavyLandingSpeed}");
            yield return WaitForLanding(motor, body, feel, tuning.heavyLandingSpeed, value => maximumDownwardSpeed = value);

            Assert.That(maximumDownwardSpeed, Is.GreaterThanOrEqualTo(tuning.heavyLandingSpeed));
            Assert.That(feel.Burst.TotalEmittedCount, Is.GreaterThan(0));
            Assert.That(collider.size, Is.EqualTo(colliderSize));
            Assert.That(collider.offset, Is.EqualTo(colliderOffset));

            int emittedBeforeReducedFall = feel.Burst.TotalEmittedCount;
            tuning.reducedEffects = true;
            Object.Destroy(root);
            yield return null;
            GameObject reducedRoot = CreatePlayer(tuning, movementTuning, out PlayerMotor reducedMotor,
                out Rigidbody2D reducedBody, out BoxCollider2D reducedCollider, out PlayerFeelVfx reducedFeel);
            float reducedMaximumDownwardSpeed = 0f;
            Debug.Log($"[VFX fall] phase=reduced dt={Time.fixedDeltaTime} start={reducedBody.position} velocity={reducedBody.linearVelocity} threshold={tuning.heavyLandingSpeed}");
            yield return WaitForLanding(reducedMotor, reducedBody, reducedFeel, tuning.heavyLandingSpeed, value => reducedMaximumDownwardSpeed = value);

            Assert.That(reducedMaximumDownwardSpeed, Is.GreaterThanOrEqualTo(tuning.heavyLandingSpeed));
            Assert.That(reducedFeel.Burst.TotalEmittedCount, Is.EqualTo(0));
            Assert.That(reducedCollider.size, Is.EqualTo(colliderSize));
            Assert.That(reducedCollider.offset, Is.EqualTo(colliderOffset));

            Assert.That(emittedBeforeReducedFall, Is.GreaterThan(0));
            Object.Destroy(reducedRoot);
            Object.Destroy(floor);
            Object.Destroy(tuning.dustSprite);
            Object.Destroy(tuning);
            Object.Destroy(movementTuning);
            Object.Destroy(texture);
            yield return null;
        }

        static GameObject CreateFloor()
        {
            var floor = new GameObject("VfxTestFloor");
            floor.layer = LayerMask.NameToLayer("Ground");
            floor.transform.position = new Vector2(0f, -0.5f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f);
            return floor;
        }

        static GameObject CreatePlayer(FeelVfxTuning tuning, PlayerMovementTuning movementTuning,
            out PlayerMotor motor, out Rigidbody2D body, out BoxCollider2D collider, out PlayerFeelVfx feel)
        {
            var root = new GameObject("VfxPlayerTest");
            root.layer = LayerMask.NameToLayer("Player");
            root.SetActive(false);
            body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.position = new Vector2(0f, 4f);
            body.linearVelocity = Vector2.down * tuning.heavyLandingSpeed;
            collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.5f, 0.5f);
            motor = root.AddComponent<PlayerMotor>();
            SetField(motor, "tuning", movementTuning);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            feel = visual.AddComponent<PlayerFeelVfx>();
            SetField(feel, "tuning", tuning);
            root.SetActive(true);
            body.position = new Vector2(0f, 4f);
            body.linearVelocity = Vector2.down * tuning.heavyLandingSpeed;
            Physics2D.SyncTransforms();
            return root;
        }

        static IEnumerator WaitForLanding(PlayerMotor motor, Rigidbody2D body, PlayerFeelVfx feel,
            float threshold, System.Action<float> reportMaximum)
        {
            float maximumDownwardSpeed = 0f;
            for (int step = 0; step < 180 && !motor.IsGrounded; step++)
            {
                yield return new WaitForFixedUpdate();
                maximumDownwardSpeed = Mathf.Max(maximumDownwardSpeed, -body.linearVelocity.y);
                if (step % 10 == 0 || motor.IsGrounded)
                    Debug.Log($"[VFX fall sample] step={step} dt={Time.fixedDeltaTime} position={body.position} velocity={body.linearVelocity} grounded={motor.IsGrounded} maxDown={maximumDownwardSpeed} threshold={threshold}");
            }
            reportMaximum(maximumDownwardSpeed);
            Assert.That(motor.IsGrounded, Is.True, "Oyuncu beklenen test zeminine iniş yapmadı.");
            Assert.That(feel.Burst, Is.Not.Null);
        }

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
