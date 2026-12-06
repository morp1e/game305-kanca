using System.Collections;
using System.Reflection;
using Game.Hook;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class GrappleHookPhysicsTests
    {
        GameObject floor, wall, player, hookVisual, cameraObject, tileFloor;
        PlayerInputReader input;
        PlayerMotor motor;
        GrappleHook hook;
        GrappleHookTuning tuning;

        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        [SetUp]
        public void Build()
        {
            floor = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(60f, 1f);

            wall = new GameObject("GroundWall") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.position = new Vector3(6f, 4f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 8f);

            cameraObject = new GameObject("Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var cam = cameraObject.AddComponent<Camera>();
            cam.orthographic = true;

            hookVisual = new GameObject("GrappleHookVisual");
            player = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            player.SetActive(false);
            player.transform.position = new Vector3(0f, 1f, 0f);
            player.AddComponent<Rigidbody2D>();
            player.AddComponent<CapsuleCollider2D>().size = new Vector2(0.8f, 1.9f);
            input = player.AddComponent<PlayerInputReader>();
            motor = player.AddComponent<PlayerMotor>();
            hook = player.AddComponent<GrappleHook>();
            tuning = ScriptableObject.CreateInstance<GrappleHookTuning>();
            SetField(motor, "tuning", ScriptableObject.CreateInstance<PlayerMovementTuning>());
            SetField(motor, "input", input);
            SetField(hook, "tuning", tuning);
            SetField(hook, "input", input);
            SetField(hook, "body", motor);
            SetField(hook, "hookVisual", hookVisual.transform);
            SetField(hook, "aimCamera", cam);
            player.SetActive(true);
        }

        [TearDown]
        public void Clean()
        {
            foreach (var go in new[] { player, hookVisual, wall, floor, cameraObject, tileFloor }) if (go != null) Object.Destroy(go);
            Object.Destroy(tuning);
        }

        void PointAt(Vector2 point)
        {
            input.SetPointerWorldOverride(point);
        }

        void FireAt(Vector2 point)
        {
            PointAt(point);
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);
        }

        void PressFireAgain()
        {
            SetField(input, "throwPressedAt", Time.realtimeSinceStartupAsDouble);
        }

        [UnityTest]
        public IEnumerator GroundWall_SticksPullsAndLaunchesAtSurface()
        {
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            FireAt(new Vector2(12f, 1f));
            bool stuck = false, pulling = false, launched = false;
            Vector2 launchVelocity = Vector2.zero;
            hook.StateChanged += state =>
            {
                if (state == HookState.Stuck) stuck = true;
                if (state == HookState.Pulling) pulling = true;
                if (state == HookState.InHand && pulling) { launched = true; launchVelocity = motor.Velocity; }
            };
            for (int i = 0; i < 120 && !launched; i++) yield return new WaitForFixedUpdate();
            Assert.That(stuck, Is.True, "kanca Ground duvarına saplanmadı");
            Assert.That(pulling, Is.True, "çekiş başlamadı");
            Assert.That(launched, Is.True, "duvar teması fırlamayla bitmedi");
            Assert.That(motor.Position.x, Is.LessThan(5.2f), "oyuncu duvara ulaşıp fırlamadı");
            Assert.That(launchVelocity.x, Is.GreaterThan(5f), "fırlama son çekiş yönünü korumadı");
            Assert.That(motor.ExternalControl, Is.False);
        }

        [DefaultExecutionOrder(10000)]
        sealed class RenderTimeHookProbe : MonoBehaviour
        {
            public GrappleHook hook;
            public Transform head;
            public PlayerMotor motor;
            public int pullingFrames;
            public float maxDrift;
            public float firstDistance = -1f, lastDistance = -1f;
            public Game.Feedback.GrappleChainVisual chain;
            public bool distanceMonotone = true;
            public int maxLinkCountError;
            public bool linkCountMonotone = true;
            int lastLinks = int.MaxValue;

            // Çizimden hemen önceki konum: oyuncunun gördüğü kanca başı.
            void LateUpdate()
            {
                if (hook == null || hook.State != HookState.Pulling) return;
                pullingFrames++;
                maxDrift = Mathf.Max(maxDrift, Vector2.Distance(head.position, hook.ActivePoint));
                float distance = Vector2.Distance(head.position, motor.transform.position);
                if (lastDistance >= 0f && distance > lastDistance + 1f / 16f) distanceMonotone = false;
                if (firstDistance < 0f) firstDistance = distance;
                lastDistance = distance;
                if (chain != null)
                {
                    chain.RefreshNow();
                    // Zincir her karede elden ankraja güncel mesafeyle çizilir: halka sayısı = ceil(|el - ankraj| / 0.5).
                    float chainLength = Vector2.Distance(hook.transform.position, hook.ActivePoint);
                    int expected = Game.Feedback.GrappleChainMath.LinkCount(chainLength, 0.5f);
                    maxLinkCountError = Mathf.Max(maxLinkCountError, Mathf.Abs(chain.VisibleLinkCount - expected));
                    if (chain.VisibleLinkCount > lastLinks) linkCountMonotone = false;
                    lastLinks = chain.VisibleLinkCount;
                }
            }
        }

        [UnityTest]
        public IEnumerator PlayerChildHookHead_StaysAtAnchorWhilePulling()
        {
            // Prefab'da kanca başı oyuncunun çocuğudur; çekişte oyuncuyla taşınırsa zincir sabit boylu çubuk olur.
            hookVisual.transform.SetParent(player.transform, true);
            var probe = new GameObject("HookProbe").AddComponent<RenderTimeHookProbe>();
            probe.hook = hook; probe.head = hookVisual.transform; probe.motor = motor;
            var chainVisual = player.AddComponent<Game.Feedback.GrappleChainVisual>();
            SetField(chainVisual, "hook", hook);
            SetField(chainVisual, "endAnchor", hookVisual.transform);
            chainVisual.EnsureRenderer();
            probe.chain = chainVisual;
            // Batchmode karesi uzun olabilir; sabit 1/60 sn kare, çekişin birçok çizim karesine yayılmasını sağlar.
            int previousCaptureRate = Time.captureFramerate;
            Time.captureFramerate = 60;
            try
            {
                for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
                FireAt(new Vector2(12f, 1f));
                bool left = false;
                for (int i = 0; i < 400; i++)
                {
                    yield return null;
                    if (hook.State != HookState.InHand) left = true;
                    else if (left) break;
                }
                Assert.That(probe.pullingFrames, Is.GreaterThan(1), "çekiş karesi gözlenmedi");
                Assert.That(probe.maxDrift, Is.LessThan(0.01f), "kanca başı çekişte saplandığı noktadan kaydı");
                Assert.That(probe.lastDistance, Is.LessThan(probe.firstDistance - 0.5f), "çekişte el ile kanca başı arası kısalmadı");
                Assert.That(probe.distanceMonotone, Is.True, "çekişte mesafe bir karede uzadı");
                Assert.That(probe.maxLinkCountError, Is.LessThanOrEqualTo(1), "zincir güncel el-ankraj mesafesiyle çizilmiyor");
                Assert.That(probe.linkCountMonotone, Is.True, "zincir çekişte kısalmak yerine uzadı");
            }
            finally
            {
                Time.captureFramerate = previousCaptureRate;
                Object.Destroy(probe.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator TriggerInFlightPath_IsIgnoredAndHookSticksToWallBehind()
        {
            // Checkpoint ve diken-dönüş bölgesi Default katmanında trigger'dır; Default pullableLayers içinde.
            // Proje ayarında queriesHitTriggers açık olduğu için kanca eskiden bu görünmez alana çarpıp geri dönüyordu.
            var zone = new GameObject("InvisibleTrigger") { layer = LayerMask.NameToLayer("Default") };
            zone.transform.position = new Vector3(3f, 1f, 0f);
            var box = zone.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1f, 4f);
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            bool stuck = false, returned = false;
            hook.StateChanged += state =>
            {
                if (state == HookState.Stuck) stuck = true;
                if (state == HookState.Returning) returned = true;
            };
            FireAt(new Vector2(12f, 1f));
            for (int i = 0; i < 30 && !stuck && !returned; i++) yield return new WaitForFixedUpdate();
            Assert.That(returned, Is.False, "kanca trigger'a çarpıp geri döndü");
            Assert.That(stuck, Is.True, "kanca trigger'ın arkasındaki duvara saplanmadı");
            Assert.That(hook.ActivePoint.x, Is.GreaterThan(5f), "saplanma noktası duvarda değil");
            Object.Destroy(zone);
        }

        [UnityTest]
        public IEnumerator NonHookableGroundCollider_ReturnsWithoutPulling()
        {
            wall.AddComponent<NonHookable>();
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            FireAt(new Vector2(12f, 1f));
            bool pulled = false;
            hook.StateChanged += state => { if (state == HookState.Pulling) pulled = true; };
            for (int i = 0; i < 100 && hook.State != HookState.InHand; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.InHand));
            Assert.That(pulled, Is.False);
            Assert.That(motor.ExternalControl, Is.False);
        }

        [UnityTest]
        public IEnumerator CompositeGround_ReceivesHookAndNonHookableCompositeRejectsIt()
        {
            Object.Destroy(floor);
            floor = null;
            tileFloor = new GameObject("Grid", typeof(Grid));
            GameObject mapObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
            mapObject.layer = LayerMask.NameToLayer("Ground");
            mapObject.transform.SetParent(tileFloor.transform, false);
            Tilemap map = mapObject.GetComponent<Tilemap>();
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.colliderType = Tile.ColliderType.Grid;
            for (int x = -12; x <= 12; x++) map.SetTile(new Vector3Int(x, -1, 0), tile);
            TilemapCollider2D tileCollider = mapObject.AddComponent<TilemapCollider2D>();
            tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            CompositeCollider2D composite = mapObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.generationType = CompositeCollider2D.GenerationType.Synchronous;
            (mapObject.GetComponent<Rigidbody2D>() ?? mapObject.AddComponent<Rigidbody2D>()).bodyType = RigidbodyType2D.Static;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();

            FireAt(new Vector2(0f, -5f));
            for (int i = 0; i < 90 && hook.State != HookState.Stuck; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Stuck), "kanca birleşik Ground tilemap'e saplanmalı");

            PressFireAgain();
            for (int i = 0; i < 90 && hook.State != HookState.InHand; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.InHand));
            mapObject.AddComponent<NonHookable>();
            Physics2D.SyncTransforms();
            FireAt(new Vector2(0f, -5f));
            bool pulled = false;
            hook.StateChanged += state => { if (state == HookState.Pulling) pulled = true; };
            for (int i = 0; i < 90 && hook.State != HookState.InHand; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.InHand));
            Assert.That(pulled, Is.False, "NonHookable bileşeni tilemap GameObject'inde kalmalı");
            Object.Destroy(tile);
        }

        [UnityTest]
        public IEnumerator EmptySpace_ReturnsAfterMaxRange()
        {
            tuning.maxRange = 4f;
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            FireAt(new Vector2(12f, 1f));
            bool returned = false;
            hook.StateChanged += state => { if (state == HookState.Returning) returned = true; };
            for (int i = 0; i < 100 && hook.State != HookState.InHand; i++) yield return new WaitForFixedUpdate();
            Assert.That(returned, Is.True, "menzil sonunda geri dönüş başlamadı");
            Assert.That(hook.State, Is.EqualTo(HookState.InHand));
            Assert.That(motor.ExternalControl, Is.False);
        }

        [UnityTest]
        public IEnumerator FireAgainWhileStuck_RecallsHook()
        {
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            FireAt(new Vector2(12f, 1f));
            for (int i = 0; i < 100 && hook.State != HookState.Stuck; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Stuck));
            PressFireAgain();
            for (int i = 0; i < 100 && hook.State != HookState.InHand; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.InHand));
            Assert.That(motor.ExternalControl, Is.False);
        }

        [UnityTest]
        public IEnumerator RigCursorLeftSetsFacingLeftWhileMovingRight()
        {
            var rigObject = new GameObject("ArmRig");
            var bodySprite = new GameObject("Body").transform; bodySprite.SetParent(player.transform, false);
            bodySprite.localPosition = new Vector3(0f, 4f, 0f);
            var aimCenter = new GameObject("AimCenter").transform; aimCenter.SetParent(player.transform, false);
            var hookPivot = MakeArm("HookArm", player.transform);
            var swordPivot = MakeArm("SwordArm", player.transform);
            var armRig = rigObject.AddComponent<PlayerArmRig>();
            var rigTuning = ScriptableObject.CreateInstance<PlayerRigTuning>();
            SetField(armRig, "tuning", rigTuning);
            SetField(armRig, "bodySprite", bodySprite);
            SetField(armRig, "aimCenter", aimCenter);
            SetField(armRig, "hookArmPivot", hookPivot);
            SetField(armRig, "swordArmPivot", swordPivot);
            SetField(armRig, "input", input);
            SetField(armRig, "aimCamera", cameraObject.GetComponent<Camera>());
            SetField(motor, "armRig", armRig);
            input.SetMoveXOverride(1f);
            PointAt(new Vector2(-4f, 1f));
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(input.MoveX, Is.EqualTo(1f));
            Assert.That(motor.Facing, Is.EqualTo(-1));
            Vector2 expectedShoulder = (Vector2)aimCenter.position + new Vector2(-rigTuning.backShoulderOffset.x, rigTuning.backShoulderOffset.y);
            Assert.That(Vector2.Distance(hookPivot.position, expectedShoulder), Is.LessThan(.001f), "kol omuz merkezi sprite konumundan etkilenmemeli");
            Object.Destroy(rigObject);
            Object.Destroy(rigTuning);
        }

        [UnityTest]
        public IEnumerator RigHookLaunchesFromHandTip()
        {
            var rigObject = new GameObject("ArmRig");
            var bodySprite = new GameObject("Body").transform; bodySprite.SetParent(player.transform, false);
            var hookPivot = MakeArm("HookArm", player.transform);
            var swordPivot = MakeArm("SwordArm", player.transform);
            hookPivot.localPosition = new Vector3(.4f, .5f, 0f);
            hookPivot.Find("HandTip").localPosition = new Vector3(.8f, 0f, 0f);
            var armRig = rigObject.AddComponent<PlayerArmRig>();
            SetField(armRig, "tuning", ScriptableObject.CreateInstance<PlayerRigTuning>());
            SetField(armRig, "bodySprite", bodySprite);
            SetField(armRig, "hookArmPivot", hookPivot);
            SetField(armRig, "swordArmPivot", swordPivot);
            SetField(armRig, "input", input);
            SetField(armRig, "aimCamera", cameraObject.GetComponent<Camera>());
            SetField(hook, "armRig", armRig);
            PointAt(new Vector2(8f, 1f));
            yield return null;
            Vector3 expected = hookPivot.Find("HandTip").position;
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);
            Assert.That(Vector2.Distance(hookVisual.transform.position, expected), Is.LessThan(.001f));
            Object.Destroy(rigObject);
        }

        static Transform MakeArm(string name, Transform parent)
        {
            var pivot = new GameObject(name).transform; pivot.SetParent(parent, false);
            var sprite = new GameObject("Sprite"); sprite.transform.SetParent(pivot, false); sprite.AddComponent<SpriteRenderer>();
            var tip = new GameObject("HandTip"); tip.transform.SetParent(pivot, false); tip.transform.localPosition = Vector3.right;
            return pivot;
        }
    }
}
