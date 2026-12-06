using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hook;
using Game.Input;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Game.Tests
{
    public class BrutePlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string BrutePrefabPath = "Assets/_Project/Prefabs/Enemies/Brute.prefab";
        GameObject bruteObject;
        GameObject playerObject;
        GameObject floorObject;
        GameObject farFloorObject;
        GameObject obstacleObject;
        GameObject floorGridObject;
        GameObject hookVisual;
        GameObject cameraObject;
        GameObject patrolObject;
        Tile groundTile;
        EnemyDefinition definition;
        GrappleHookTuning hookTuning;
        PlayerMovementTuning movementTuning;
        PlayerHealthTuning playerHealthTuning;
        GameEvent respawnEvent;
        EnemyDefinition runtimePatrolDefinition;
        BruteBrain brain;
        PlayerMotor motor;
        GrappleHook hook;
        bool ownsDefinition;
        SpriteAnimSet runtimeFlyerVisualSet;

        static void SetField(object target, string name, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private);
                if (field == null) continue;
                field.SetValue(target, value);
                return;
            }

            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        static T GetField<T>(object target, string name)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private);
                if (field != null) return (T)field.GetValue(target);
            }
            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        void BuildBrute(float telegraph = .05f, float active = .1f, float recover = .1f, float cooldown = .2f)
        {
            definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            ownsDefinition = true;
            definition.maxHealth = 5f;
            definition.gravityScale = 3f;
            definition.moveSpeed = 1.5f;
            definition.chaseSpeed = 1.5f;
            definition.detectionRadius = 8f;
            definition.loseTargetRadius = 10f;
            definition.groundLayers = LayerMask.GetMask("Ground");
            definition.noticeWaitDuration = .05f;
            definition.telegraphDuration = telegraph;
            definition.attackDuration = active;
            definition.recoverDuration = recover;
            definition.attackCooldown = cooldown;
            definition.attackRange = 2f;
            definition.attackBoxForward = 1f;
            definition.attackBoxSize = new Vector2(2f, 1.5f);
            definition.attackDamage = 1f;
            definition.shieldArcDegrees = 120f;
            definition.knockbackResistance = 1f;
            definition.attackTokenCost = 2;
            definition.turnAroundDelay = .35f;

            respawnEvent = ScriptableObject.CreateInstance<GameEvent>();
            bruteObject = new GameObject("Brute") { layer = LayerMask.NameToLayer("Enemy") };
            bruteObject.SetActive(false);
            bruteObject.AddComponent<Rigidbody2D>();
            bruteObject.AddComponent<BoxCollider2D>().size = new Vector2(1.3f, 2.4f);
            bruteObject.AddComponent<ContactDamage>();
            HookPullable pullable = bruteObject.AddComponent<HookPullable>();
            SetField(pullable, "weightClass", HookWeightClass.Heavy);
            brain = bruteObject.AddComponent<BruteBrain>();
            EnemyHealth health = bruteObject.GetComponent<EnemyHealth>();
            SetField(brain, "definition", definition);
            SetField(health, "definition", definition);
            SetField(health, "brain", brain);
            SetField(health, "playerRespawnEvent", respawnEvent);
            bruteObject.SetActive(true);
        }

        void BuildPlayerWithHook(bool buildFloor = true)
        {
            if (buildFloor)
            {
                floorObject = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
                floorObject.transform.position = new Vector2(0f, -1f);
                floorObject.AddComponent<BoxCollider2D>().size = new Vector2(30f, 1f);
            }
            cameraObject = new GameObject("Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;

            playerObject = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            playerObject.SetActive(false);
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.9f);
            PlayerInputReader input = playerObject.AddComponent<PlayerInputReader>();
            motor = playerObject.AddComponent<PlayerMotor>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            SetField(motor, "tuning", movementTuning);
            SetField(motor, "input", input);
            hook = playerObject.AddComponent<GrappleHook>();
            hookVisual = new GameObject("HookVisual");
            hookTuning = ScriptableObject.CreateInstance<GrappleHookTuning>();
            SetField(hook, "tuning", hookTuning);
            SetField(hook, "input", input);
            SetField(hook, "body", motor);
            SetField(hook, "hookVisual", hookVisual.transform);
            SetField(hook, "aimCamera", camera);
            playerObject.SetActive(true);
        }

        void BuildFactoryBruteFromPrefab()
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrutePrefabPath);
            Assert.That(prefab, Is.Not.Null, "Factory Brute prefab bulunmalı");
            bruteObject = Object.Instantiate(prefab);
            bruteObject.name = "Brute_TestInstance";
            brain = bruteObject.GetComponent<BruteBrain>();
            Assert.That(brain, Is.Not.Null, "Factory prefab BruteBrain taşımalı");
            EnemyDefinition sharedDefinition = brain.Definition;
            Assert.That(sharedDefinition, Is.Not.Null, "Factory prefab EnemyDefinition referansı taşımalı");
            definition = Object.Instantiate(sharedDefinition);
            SetField(brain, "definition", definition);
            EnemyHealth health = bruteObject.GetComponent<EnemyHealth>();
            if (health != null) SetField(health, "definition", definition);
            ownsDefinition = true;
#else
            Assert.Ignore("Brute prefab fixture'ı Editor AssetDatabase gerektirir.");
#endif
        }

        EnemyBrain BuildFactoryPatrolEnemy(string enemyName, bool startAtHome = false)
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/{enemyName}.prefab");
            Assert.That(prefab, Is.Not.Null, $"Factory {enemyName} prefab bulunmalı");
            Vector2 home = startAtHome ? new Vector2(0f, 1.2f) : new Vector2(-1.8f, 1.2f);
            patrolObject = Object.Instantiate(prefab, home, Quaternion.identity);
            EnemyBrain patrolBrain = patrolObject.GetComponent<EnemyBrain>();
            Assert.That(patrolBrain, Is.Not.Null, $"{enemyName} prefab EnemyBrain taşımalı");
            runtimePatrolDefinition = Object.Instantiate(patrolBrain.Definition);
            runtimePatrolDefinition.groundLayers = LayerMask.GetMask("Ground");
            SetField(patrolBrain, "definition", runtimePatrolDefinition);
            EnemyHealth patrolHealth = patrolObject.GetComponent<EnemyHealth>();
            if (patrolHealth != null) SetField(patrolHealth, "definition", runtimePatrolDefinition);
            SetField(patrolBrain, "<Home>k__BackingField", home);
            Vector2 position = startAtHome ? home : new Vector2(0f, 1.2f);
            patrolObject.transform.position = position;
            patrolObject.GetComponent<Rigidbody2D>().position = position;
            typeof(EnemyBrain).GetProperty("Facing", Private).SetValue(patrolBrain, 1);
            if (patrolObject.GetComponent<ContactDamage>() != null)
                patrolObject.GetComponent<ContactDamage>().enabled = false;
            return patrolBrain;
#else
            Assert.Ignore("Prefab patrol fixture'ı Editor AssetDatabase gerektirir.");
            return null;
#endif
        }

        IEnumerator AssertPatrolTurnsOnceAtLimit(string enemyName)
        {
            EnemyAttackCoordinator.Reset();
            BuildBoxFloor(0f, 60f);
            PlayerHealth target = BuildStationaryTarget(new Vector2(8f, 1.2f));
            EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName);
            SetField(patrolBrain, "player", target);
            Physics2D.SyncTransforms();

            int previousFacing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
            int changes = 0;
            bool checkedStoppedIdle = false;
            int sampleSteps = Mathf.CeilToInt(2f / Time.fixedDeltaTime);
            for (int step = 0; step < sampleSteps; step++)
            {
                yield return new WaitForFixedUpdate();
                int facing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
                if (facing != previousFacing)
                {
                    changes++;
                    previousFacing = facing;
                    yield return new WaitForFixedUpdate();
                    EnemyAnimator animator = patrolObject.GetComponent<EnemyAnimator>();
                    string clip = (string)typeof(EnemyAnimator).GetField("activeClipName", Private).GetValue(animator);
                    Assert.That(clip, Is.EqualTo("idle"), $"{enemyName} dönüş beklemesinde idle oynamalı");
                    checkedStoppedIdle = true;
                }
            }

            Assert.That(changes, Is.EqualTo(1), $"{enemyName} 2 saniyede sınırda yalnız bir kez yön değiştirmeli");
            Assert.That(checkedStoppedIdle, Is.True, "dönüş sonrası durmuş animasyon örneklenmeli");
        }

        IEnumerator AssertZeroRangeEnemyStaysOnWatch(string enemyName)
        {
            BuildBoxFloor(0f, 60f);
            EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
            patrolBrain.Definition.patrolRange = 0f;
            patrolBrain.ResetBrain();
            Physics2D.SyncTransforms();
            int initialFacing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
            float initialX = patrolObject.transform.position.x;
            int changes = 0;
            int previousFacing = initialFacing;
            int sampleSteps = Mathf.CeilToInt(2f / Time.fixedDeltaTime);

            for (int step = 0; step < sampleSteps; step++)
            {
                yield return new WaitForFixedUpdate();
                int facing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
                if (facing != previousFacing) changes++;
                previousFacing = facing;
            }

            int finalFacing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
            EnemyAnimator animator = patrolObject.GetComponent<EnemyAnimator>();
            string clip = (string)typeof(EnemyAnimator).GetField("activeClipName", Private).GetValue(animator);
            Assert.That(changes, Is.Zero, $"{enemyName} nöbetçiyken yön değiştirmemeli");
            Assert.That(finalFacing, Is.EqualTo(initialFacing), $"{enemyName} nöbetçiyken dönmemeli");
            Assert.That(patrolObject.GetComponent<Rigidbody2D>().linearVelocity.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(patrolObject.transform.position.x, Is.EqualTo(initialX).Within(.01f));
            Assert.That(clip, Is.EqualTo("idle"), $"{enemyName} nöbetçiyken idle oynamalı");
        }

        IEnumerator AssertClosedTwoWallSegmentBecomesSentinel(string enemyName)
        {
            BuildBoxFloor(0f, 20f);
            floorGridObject = new GameObject("PatrolSqueezeWalls");
            foreach (float x in new[] { -.8f, .8f })
            {
                GameObject wall = new GameObject("Wall") { layer = LayerMask.NameToLayer("Ground") };
                wall.transform.position = new Vector2(x, 1.2f);
                wall.transform.SetParent(floorGridObject.transform, true);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 3f);
            }
            EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
            SetField(patrolBrain, "player", null);
            Physics2D.SyncTransforms();

            int previousFacing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
            int changes = 0;
            int sampleSteps = Mathf.CeilToInt(4f / Time.fixedDeltaTime);
            for (int step = 0; step < sampleSteps; step++)
            {
                yield return new WaitForFixedUpdate();
                int facing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
                if (facing != previousFacing) changes++;
                previousFacing = facing;
            }

            EnemyAnimator animator = patrolObject.GetComponent<EnemyAnimator>();
            string clip = (string)typeof(EnemyAnimator).GetField("activeClipName", Private).GetValue(animator);
            Assert.That(patrolBrain.IsPatrolSentinel, Is.True, $"{enemyName} yetersiz segmentte nöbetçi olmalı");
            Assert.That(changes, Is.Zero, $"{enemyName} nöbetçiyken yön sabit kalmalı");
            Assert.That(patrolObject.GetComponent<Rigidbody2D>().linearVelocity.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(clip, Is.EqualTo("idle"), $"{enemyName} kısa segment nöbetçisiyken idle oynamalı");
        }

        IEnumerator AssertOpenSegmentContinuesBesideReverseWall(string enemyName)
        {
            BuildBoxFloor(0f, 60f);
            floorGridObject = new GameObject("PatrolReverseWall");
            GameObject wall = new GameObject("ReverseWall") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.position = new Vector2(-.8f, 1.2f);
            wall.transform.SetParent(floorGridObject.transform, true);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.8f, 3f);
            EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
            SetField(patrolBrain, "player", null);
            Physics2D.SyncTransforms();

            int previousFacing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
            Assert.That(previousFacing, Is.EqualTo(1), "test sağa bakan devriye ile başlamalı");
            int changes = 0;
            float startX = patrolObject.transform.position.x;
            float segmentLength = patrolBrain.PatrolSegment.y - patrolBrain.PatrolSegment.x;
            float observationDuration = segmentLength * 1.5f / patrolBrain.Definition.moveSpeed +
                patrolBrain.Definition.minTurnInterval * 2f + 1f;
            int sampleSteps = Mathf.CeilToInt(observationDuration / Time.fixedDeltaTime);
            for (int step = 0; step < sampleSteps; step++)
            {
                yield return new WaitForFixedUpdate();
                int facing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(patrolBrain);
                if (facing != previousFacing) changes++;
                previousFacing = facing;
            }

            EnemyAnimator animator = patrolObject.GetComponent<EnemyAnimator>();
            Assert.That(patrolBrain.IsPatrolSentinel, Is.False, $"{enemyName} açık segment nöbetçi olmamalı");
            Assert.That(changes, Is.GreaterThanOrEqualTo(2), $"{enemyName} 4 saniyede iki ucu gezmeli");
            Assert.That(Mathf.Abs(patrolObject.transform.position.x - startX), Is.GreaterThan(.3f), "yol açıkken devriye hareket etmeli");
        }

        IEnumerator AssertFlyerWithZeroRangeStaysStationary()
        {
            EnemyBrain flyer = BuildFactoryPatrolEnemy("Flyer", true);
            SpriteAnimSet source = flyer.Definition.visualSet;
            SpriteAnimClip sourceIdle = source.Find("idle");
            SpriteAnimClip sourceFly = source.Find("fly");
            Assert.That(sourceIdle, Is.Not.Null, "factory Flyer idle klibi taşımalı");
            Assert.That(sourceFly, Is.Not.Null, "factory Flyer fly klibi taşımalı");
            runtimeFlyerVisualSet = ScriptableObject.CreateInstance<SpriteAnimSet>();
            runtimeFlyerVisualSet.clips = new[] { CopyClip(sourceIdle), CopyClip(sourceFly) };
            flyer.Definition.visualSet = runtimeFlyerVisualSet;
            flyer.Definition.patrolRange = .05f;
            SetField(flyer, "player", null);
            Physics2D.SyncTransforms();
            Vector3 start = patrolObject.transform.position;
            int initialFacing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(flyer);
            int changes = 0;
            int previousFacing = initialFacing;
            int sampleSteps = Mathf.CeilToInt(2f / Time.fixedDeltaTime);
            for (int step = 0; step < sampleSteps; step++)
            {
                yield return new WaitForFixedUpdate();
                int facing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(flyer);
                if (facing != previousFacing) changes++;
                previousFacing = facing;
            }

            EnemyAnimator animator = patrolObject.GetComponent<EnemyAnimator>();
            string clip = (string)typeof(EnemyAnimator).GetField("activeClipName", Private).GetValue(animator);
            Assert.That(changes, Is.Zero, "sıfır aralıklı Flyer yön değiştirmemeli");
            Assert.That(patrolObject.transform.position.x, Is.EqualTo(start.x).Within(.01f));
            Assert.That(patrolObject.transform.position.y, Is.EqualTo(start.y).Within(.01f));
            Assert.That(clip, Is.EqualTo("idle"), "idle klibi varsa nöbetçi Flyer idle kullanmalı");
        }

        static SpriteAnimClip CopyClip(SpriteAnimClip source)
        {
            return new SpriteAnimClip { name = source.name, frames = source.frames, fps = source.fps,
                loop = source.loop, eventFrame = source.eventFrame };
        }

        [UnityTest]
        public IEnumerator FactoryFlyerWithoutIdleClipUsesFlyClipWhenStationary()
        {
            EnemyBrain flyer = BuildFactoryPatrolEnemy("Flyer", true);
            SpriteAnimClip sourceFly = flyer.Definition.visualSet.Find("fly");
            Assert.That(sourceFly, Is.Not.Null);
            runtimeFlyerVisualSet = ScriptableObject.CreateInstance<SpriteAnimSet>();
            runtimeFlyerVisualSet.clips = new[]
            {
                new SpriteAnimClip { name = sourceFly.name, frames = sourceFly.frames, fps = sourceFly.fps,
                    loop = sourceFly.loop, eventFrame = sourceFly.eventFrame }
            };
            flyer.Definition.visualSet = runtimeFlyerVisualSet;
            flyer.Definition.patrolRange = .05f;
            SetField(flyer, "player", null);
            Physics2D.SyncTransforms();
            for (int step = 0; step < 15; step++) yield return new WaitForFixedUpdate();

            EnemyAnimator animator = patrolObject.GetComponent<EnemyAnimator>();
            string clip = (string)typeof(EnemyAnimator).GetField("activeClipName", Private).GetValue(animator);
            SpriteAnimPlayer animPlayer = patrolObject.GetComponentInChildren<SpriteAnimPlayer>(true);
            Assert.That(clip, Is.EqualTo("fly"), "idle klibi olmayan nöbetçi Flyer fly kullanmalı");
            Assert.That(animPlayer.CurrentSpriteName, Is.Not.EqualTo(sourceFly.frames[0].name),
                "fly klibi sabit fizik adımlarında yeniden başlatılmamalı");
        }

        [UnityTest]
        public IEnumerator FactoryBrutePatrolTurnsOnceAndIdlesAtLimit()
        {
            yield return AssertPatrolTurnsOnceAtLimit("Brute");
        }

        [UnityTest]
        public IEnumerator FactoryWalkerPatrolTurnsOnceAndIdlesAtLimit()
        {
            yield return AssertPatrolTurnsOnceAtLimit("Walker");
        }

        [UnityTest]
        public IEnumerator RealWalkerAndBruteVisitBothMeasuredPatrolEndsWithoutRapidTurns()
        {
            foreach (string enemyName in new[] { "Walker", "Brute" })
            foreach (float speed in new[] { 1f, 2f, 5f, 8f })
            foreach (float requestedSegment in new[] { 1f, 1.4f, 4f })
            {
                BuildBoxFloor(0f, 60f);
                EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
                SetField(patrolBrain, "player", null);
                patrolBrain.Definition.moveSpeed = speed;
                patrolBrain.Definition.patrolProbeStep = .02f;
                patrolBrain.Definition.patrolRange = requestedSegment * .5f + .02f;
                patrolBrain.Definition.patrolEndDwell = .6f;
                patrolBrain.Definition.minTurnInterval = 1f;
                patrolBrain.ResetBrain();
                Physics2D.SyncTransforms();
                Vector2 segment = patrolBrain.PatrolSegment;
                float segmentLength = segment.y - segment.x;
                Assert.That(segmentLength, Is.GreaterThanOrEqualTo(patrolBrain.Definition.minPatrolSegment),
                    $"{enemyName}, speed {speed}, requested segment {requestedSegment}");
                Assert.That(segmentLength, Is.EqualTo(requestedSegment).Within(.08f),
                    $"{enemyName}, speed {speed}, requested segment {requestedSegment}");

                var positionLog = new System.Collections.Generic.List<Vector2>();
                var turnTimes = new System.Collections.Generic.List<float>();
                int previousFacing = patrolBrain.DebugFacing;
                float duration = segmentLength * 2f / speed + 2.5f;
                int steps = Mathf.CeilToInt(duration / Time.fixedDeltaTime);
                for (int step = 0; step < steps; step++)
                {
                    yield return new WaitForFixedUpdate();
                    Vector2 position = patrolObject.transform.position;
                    positionLog.Add(position);
                    int facing = patrolBrain.DebugFacing;
                    if (facing != previousFacing) turnTimes.Add(Time.time);
                    previousFacing = facing;
                }

                float minimumTurnInterval = float.PositiveInfinity;
                for (int i = 1; i < turnTimes.Count; i++)
                    minimumTurnInterval = Mathf.Min(minimumTurnInterval, turnTimes[i] - turnTimes[i - 1]);
                bool visitedLeft = positionLog.Exists(point => Mathf.Abs(point.x - segment.x) < .3f);
                bool visitedRight = positionLog.Exists(point => Mathf.Abs(point.x - segment.y) < .3f);
                string sweepResult = $"PATROL_SWEEP enemy={enemyName} speed={speed:F1} segment={segmentLength:F2} minTurnInterval={(float.IsPositiveInfinity(minimumTurnInterval) ? -1f : minimumTurnInterval):F3}s turns={turnTimes.Count} left={visitedLeft} right={visitedRight}";
                TestContext.Progress.WriteLine(sweepResult);
                Debug.Log(sweepResult);
                Assert.That(turnTimes.Count, Is.GreaterThanOrEqualTo(2),
                    $"{enemyName}, speed {speed}, segment {segmentLength}: iki dönüş ölçülebilmeli");
                Assert.That(minimumTurnInterval + .001f, Is.GreaterThanOrEqualTo(patrolBrain.Definition.minTurnInterval),
                    $"{enemyName}, speed {speed}, segment {segmentLength}: en küçük dönüş aralığı {minimumTurnInterval:F4}s");

                Assert.That(visitedLeft, Is.True,
                    $"{enemyName} sol segment ucuna ulaşmalı, speed {speed}, segment {segmentLength}");
                Assert.That(visitedRight, Is.True,
                    $"{enemyName} sağ segment ucuna ulaşmalı, speed {speed}, segment {segmentLength}");
                for (int i = 0; i < positionLog.Count; i++)
                    Assert.That(positionLog[i].y, Is.GreaterThan(.7f), $"{enemyName} zeminden düşmemeli, örnek {i}");

                Object.DestroyImmediate(patrolObject);
                patrolObject = null;
                Object.DestroyImmediate(runtimePatrolDefinition);
                runtimePatrolDefinition = null;
                Object.DestroyImmediate(floorObject);
                floorObject = null;
            }
        }

        [UnityTest]
        public IEnumerator RealWalkerAndBrutePatrolBothEdgesWhenStartingFacingTheReverseEdge()
        {
            foreach (string enemyName in new[] { "Walker", "Brute" })
            {
                BuildBoxFloor(0f, 6f);
                EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
                SetField(patrolBrain, "player", null);
                patrolBrain.Definition.patrolRange = 1.25f;
                patrolBrain.ResetBrain();
                typeof(EnemyBrain).GetProperty("Facing", Private).SetValue(patrolBrain, -1);
                Physics2D.SyncTransforms();
                Vector2 segment = patrolBrain.PatrolSegment;
                Assert.That(segment.y - segment.x, Is.GreaterThanOrEqualTo(patrolBrain.Definition.minPatrolSegment));

                var visited = new System.Collections.Generic.List<Vector2>();
                for (int step = 0; step < Mathf.CeilToInt(4f / Time.fixedDeltaTime); step++)
                {
                    yield return new WaitForFixedUpdate();
                    visited.Add(patrolObject.transform.position);
                }
                Assert.That(visited.Exists(point => Mathf.Abs(point.x - segment.x) < .3f), Is.True, $"{enemyName} left edge");
                Assert.That(visited.Exists(point => Mathf.Abs(point.x - segment.y) < .3f), Is.True, $"{enemyName} right edge");
                Assert.That(visited.TrueForAll(point => point.y > .7f), Is.True, $"{enemyName} stays on the two-edge platform");
                Object.DestroyImmediate(patrolObject); patrolObject = null;
                Object.DestroyImmediate(runtimePatrolDefinition); runtimePatrolDefinition = null;
                Object.DestroyImmediate(floorObject); floorObject = null;
            }
        }

        [UnityTest]
        public IEnumerator RealWalkerAndBruteCrossIndividualGroundColliderSeams()
        {
            foreach (string enemyName in new[] { "Walker", "Brute" })
            {
                floorGridObject = new GameObject("PerTileGround");
                for (int x = -8; x < 8; x++)
                {
                    GameObject tile = new GameObject("GroundTile") { layer = LayerMask.NameToLayer("Ground") };
                    tile.transform.SetParent(floorGridObject.transform);
                    tile.transform.position = new Vector2(x + .5f, -.5f);
                    tile.AddComponent<BoxCollider2D>().size = Vector2.one;
                }
                EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
                SetField(patrolBrain, "player", null);
                patrolBrain.Definition.patrolRange = 1.5f;
                patrolBrain.ResetBrain();
                Physics2D.SyncTransforms();
                Vector2 segment = patrolBrain.PatrolSegment;
                Assert.That(segment.y - segment.x, Is.GreaterThanOrEqualTo(patrolBrain.Definition.minPatrolSegment));
                var visited = new System.Collections.Generic.List<Vector2>();
                float observationDuration = (segment.y - segment.x) * 1.5f / patrolBrain.Definition.moveSpeed +
                    patrolBrain.Definition.minTurnInterval * 2f + 1f;
                for (int step = 0; step < Mathf.CeilToInt(observationDuration / Time.fixedDeltaTime); step++)
                {
                    yield return new WaitForFixedUpdate();
                    visited.Add(patrolObject.transform.position);
                }
                Assert.That(visited.Exists(point => Mathf.Abs(point.x - segment.x) < .3f), Is.True, $"{enemyName} left end across seams");
                Assert.That(visited.Exists(point => Mathf.Abs(point.x - segment.y) < .3f), Is.True, $"{enemyName} right end across seams");
                Assert.That(visited.TrueForAll(point => point.y > .7f), Is.True, $"{enemyName} stays grounded across seams");
                Object.DestroyImmediate(patrolObject); patrolObject = null;
                Object.DestroyImmediate(runtimePatrolDefinition); runtimePatrolDefinition = null;
                Object.DestroyImmediate(floorGridObject); floorGridObject = null;
            }
        }

        [UnityTest]
        public IEnumerator ReturnFromAnotherPlatformCreatesANewHomeAndPatrolSegment()
        {
            BuildBoxFloor(0f, 4f);
            EnemyBrain patrolBrain = BuildFactoryPatrolEnemy("Walker", true);
            SetField(patrolBrain, "player", null);
            Vector2 oldSegment = patrolBrain.PatrolSegment;
            floorObject.SetActive(false);
            farFloorObject = new GameObject("RemotePlatform") { layer = LayerMask.NameToLayer("Ground") };
            farFloorObject.transform.position = new Vector2(6f, -.5f);
            farFloorObject.AddComponent<BoxCollider2D>().size = new Vector2(4f, 1f);
            Rigidbody2D body = patrolObject.GetComponent<Rigidbody2D>();
            body.position = new Vector2(6f, 1.2f);
            patrolObject.transform.position = body.position;
            Physics2D.SyncTransforms();
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            change.Invoke(patrolBrain, new object[] { EnemyState.Return, "test unreachable home" });
            for (int i = 0; i < 80 && patrolBrain.CurrentState == EnemyState.Return; i++)
                yield return new WaitForFixedUpdate();
            Assert.That(patrolBrain.CurrentState, Is.EqualTo(EnemyState.Patrol));
            Assert.That(patrolBrain.PatrolSegment.x, Is.GreaterThan(oldSegment.y));
            Assert.That(patrolBrain.PatrolSegment.y, Is.GreaterThan(patrolBrain.PatrolSegment.x));
        }

        [UnityTest]
        public IEnumerator RealWalkerAndBruteRecoverTowardTheSegmentAfterAnOutsideSpawnOrPush()
        {
            foreach (string enemyName in new[] { "Walker", "Brute" })
            {
                BuildBoxFloor(0f, 60f);
                EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
                SetField(patrolBrain, "player", null);
                Physics2D.SyncTransforms();
                Vector2 segment = patrolBrain.PatrolSegment;
                Rigidbody2D body = patrolObject.GetComponent<Rigidbody2D>();
                body.position = new Vector2(segment.y + .3f, body.position.y);
                patrolObject.transform.position = body.position;
                Physics2D.SyncTransforms();

                int previousFacing = patrolBrain.DebugFacing;
                int changes = 0;
                float startX = body.position.x;
                int steps = Mathf.CeilToInt(2f / Time.fixedDeltaTime);
                for (int step = 0; step < steps; step++)
                {
                    yield return new WaitForFixedUpdate();
                    int facing = patrolBrain.DebugFacing;
                    if (facing != previousFacing) changes++;
                    previousFacing = facing;
                }
                Assert.That(changes, Is.LessThanOrEqualTo(1), $"{enemyName} segment dışındaki spawn tek yöne toparlanmalı");
                Assert.That(patrolObject.transform.position.x, Is.LessThan(startX - .3f), "Walker ve Brute en yakın uçtan segmente dönmeli");

                Object.DestroyImmediate(patrolObject);
                patrolObject = null;
                Object.DestroyImmediate(runtimePatrolDefinition);
                runtimePatrolDefinition = null;
                Object.DestroyImmediate(floorObject);
                floorObject = null;
            }
        }

        [UnityTest]
        public IEnumerator RealWalkerAndBruteRecoverFromAThreeTenthsUnitShoveAfterTurning()
        {
            foreach (string enemyName in new[] { "Walker", "Brute" })
            {
                BuildBoxFloor(0f, 60f);
                EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
                SetField(patrolBrain, "player", null);
                Physics2D.SyncTransforms();
                int originalFacing = patrolBrain.DebugFacing;
                float deadline = Time.time + 3f;
                while (patrolBrain.DebugFacing == originalFacing && Time.time < deadline)
                    yield return new WaitForFixedUpdate();
                Assert.That(patrolBrain.DebugFacing, Is.Not.EqualTo(originalFacing), "önce segment ucunda dönüş görülmeli");
                int turnedFacing = patrolBrain.DebugFacing;
                Rigidbody2D body = patrolObject.GetComponent<Rigidbody2D>();
                body.linearVelocity = Vector2.zero;
                body.position += Vector2.right * originalFacing * .3f;
                patrolObject.transform.position = body.position;
                float shovedX = body.position.x;
                Physics2D.SyncTransforms();

                int changes = 0;
                int previousFacing = turnedFacing;
                int steps = Mathf.CeilToInt(1.2f / Time.fixedDeltaTime);
                for (int step = 0; step < steps; step++)
                {
                    yield return new WaitForFixedUpdate();
                    int facing = patrolBrain.DebugFacing;
                    if (facing != previousFacing) changes++;
                    previousFacing = facing;
                }
                Assert.That(changes, Is.Zero, $"{enemyName} 0,3 u itilme ikinci dönüş üretmemeli");
                Assert.That(patrolObject.transform.position.x, Is.LessThan(shovedX - .1f),
                    $"{enemyName} itildikten sonra segment boyunca hareket etmeli");

                Object.DestroyImmediate(patrolObject);
                patrolObject = null;
                Object.DestroyImmediate(runtimePatrolDefinition);
                runtimePatrolDefinition = null;
                Object.DestroyImmediate(floorObject);
                floorObject = null;
            }
        }

        [UnityTest]
        public IEnumerator RealWalkerAndBruteBecomeSentinelsOnOneTilePedestals()
        {
            foreach (string enemyName in new[] { "Walker", "Brute" })
            {
                BuildBoxFloor(0f, 1f);
                EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
                SetField(patrolBrain, "player", null);
                patrolBrain.Definition.patrolRange = 2f;
                patrolBrain.ResetBrain();
                Physics2D.SyncTransforms();
                Assert.That(patrolBrain.IsPatrolSentinel, Is.True, $"{enemyName} tek karo üstünde kısa segmentte nöbetçi olmalı");
                float startX = patrolObject.transform.position.x;
                int startFacing = patrolBrain.DebugFacing;
                int steps = Mathf.CeilToInt(4f / Time.fixedDeltaTime);
                for (int step = 0; step < steps; step++)
                {
                    yield return new WaitForFixedUpdate();
                    Assert.That(patrolBrain.DebugFacing, Is.EqualTo(startFacing), $"{enemyName} nöbetçiyken yön sabit kalmalı");
                    Assert.That(patrolObject.transform.position.x, Is.EqualTo(startX).Within(.2f), $"{enemyName} platformdan yürümemeli");
                    Assert.That(patrolObject.transform.position.y, Is.GreaterThan(.7f), $"{enemyName} zeminden düşmemeli");
                }
                Object.DestroyImmediate(patrolObject);
                patrolObject = null;
                Object.DestroyImmediate(runtimePatrolDefinition);
                runtimePatrolDefinition = null;
                Object.DestroyImmediate(floorObject);
                floorObject = null;
            }
        }

        [UnityTest]
        public IEnumerator RealWalkerAndBruteReprobeAfterAClosingWallIsRemoved()
        {
            foreach (string enemyName in new[] { "Walker", "Brute" })
            {
                BuildBoxFloor(0f, 60f);
                GameObject wall = new GameObject("TemporaryPatrolWall") { layer = LayerMask.NameToLayer("Ground") };
                wall.transform.position = new Vector2(.8f, 1.2f);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 3f);
                EnemyBrain patrolBrain = BuildFactoryPatrolEnemy(enemyName, true);
                SetField(patrolBrain, "player", null);
                patrolBrain.Definition.patrolRange = 2f;
                patrolBrain.ResetBrain();
                Physics2D.SyncTransforms();
                float clippedRight = patrolBrain.PatrolSegment.y;
                Assert.That(clippedRight, Is.LessThan(.5f), "başlangıçta sağ uç duvarla kırpılmalı");

                float start = Time.time;
                float measuredOpenRight = clippedRight;
                int previousFacing = patrolBrain.DebugFacing;
                var changesBySecond = new int[4];
                int steps = Mathf.CeilToInt(4f / Time.fixedDeltaTime);
                for (int step = 0; step < steps; step++)
                {
                    yield return new WaitForFixedUpdate();
                    float elapsed = Time.time - start;
                    if (elapsed >= 1.2f && wall != null)
                    {
                        Object.DestroyImmediate(wall);
                        wall = null;
                        Physics2D.SyncTransforms();
                    }
                    int facing = patrolBrain.DebugFacing;
                    if (facing != previousFacing)
                    {
                        int second = Mathf.Clamp(Mathf.FloorToInt(elapsed), 0, changesBySecond.Length - 1);
                        changesBySecond[second]++;
                        previousFacing = facing;
                    }
                    measuredOpenRight = patrolBrain.PatrolSegment.y;
                    Assert.That(patrolObject.transform.position.y, Is.GreaterThan(.7f), $"{enemyName} zeminden düşmemeli");
                }

                Assert.That(measuredOpenRight, Is.GreaterThan(clippedRight + .5f), "açılan yol yeniden ölçülmeli");
                for (int second = 0; second < changesBySecond.Length; second++)
                    Assert.That(changesBySecond[second], Is.LessThanOrEqualTo(1), $"{enemyName}, saniye {second}");
                Assert.That(Mathf.Abs(patrolObject.transform.position.x), Is.GreaterThan(.1f), "açılan segmentte devriye sürmeli");

                if (wall != null) Object.DestroyImmediate(wall);
                Object.DestroyImmediate(patrolObject);
                patrolObject = null;
                Object.DestroyImmediate(runtimePatrolDefinition);
                runtimePatrolDefinition = null;
                Object.DestroyImmediate(floorObject);
                floorObject = null;
            }
        }

        [UnityTest]
        public IEnumerator WalkerSearchesLastSeenPositionThenReturnsToHomeSegment()
        {
            BuildBoxFloor(0f, 60f);
            PlayerHealth target = BuildStationaryTarget(new Vector2(5f, .9f));
            EnemyBrain patrolBrain = BuildFactoryPatrolEnemy("Walker", true);
            SetField(patrolBrain, "player", target);
            patrolBrain.Definition.attackRange = 0f;
            patrolBrain.Definition.tooCloseDistance = 0f;
            patrolBrain.Definition.loseGrace = .1f;
            patrolBrain.Definition.memoryDuration = 3f;
            patrolBrain.Definition.searchDuration = .2f;
            patrolBrain.Definition.leashDistance = 10f;
            patrolBrain.ResetBrain();
            Physics2D.SyncTransforms();

            float deadline = Time.time + 10f;
            while (patrolBrain.CurrentState != EnemyState.Chase && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(patrolBrain.CurrentState, Is.EqualTo(EnemyState.Chase), "oyuncu algılanınca Walker kovalamalı");
            playerObject.transform.position = new Vector2(8f, .9f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Vector2 lastSeen = patrolBrain.LastSeenPosition;
            Assert.That(lastSeen.x, Is.EqualTo(8f).Within(.1f));
            playerObject.transform.position = new Vector2(12f, .9f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            while (patrolBrain.CurrentState != EnemyState.Search && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(patrolBrain.CurrentState, Is.EqualTo(EnemyState.Search), "hedef kaybı Search başlatmalı");
            while (patrolBrain.CurrentState != EnemyState.Return && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(patrolBrain.CurrentState, Is.EqualTo(EnemyState.Return), "Search bitince Return başlamalı");
            Assert.That(patrolBrain.ReturnTargetX, Is.EqualTo(patrolBrain.PatrolSegment.y).Within(.2f),
                "home dışındaysa Return segmentin en yakın ucunu hedeflemeli");
            SetField(patrolBrain, "player", null);
            float expectedReturn = patrolBrain.ReturnTargetX;
            while (patrolBrain.CurrentState != EnemyState.Patrol && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            Assert.That(patrolBrain.CurrentState, Is.EqualTo(EnemyState.Patrol), "home ulaşıldığında devriye tekrar başlamalı");
            Assert.That(Mathf.Abs(patrolObject.transform.position.x - expectedReturn), Is.LessThan(.3f));
        }

        [Test]
        public void InvalidRuntimeTransitionIsRejectedAndRecordedOnlyWhenAllowed()
        {
            BuildFactoryPatrolEnemy("Walker", true);
            EnemyBrain patrolBrain = patrolObject.GetComponent<EnemyBrain>();
            LogAssert.Expect(LogType.Error,
                "Geçersiz düşman durumu geçişi: WalkerBrain Patrol -> Attack. Neden: regression test");
            typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null)
                .Invoke(patrolBrain, new object[] { EnemyState.Attack, "regression test" });
            Assert.That(patrolBrain.CurrentState, Is.EqualTo(EnemyState.Patrol));
            Assert.That(patrolBrain.TransitionHistory.Count, Is.Zero);
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            change.Invoke(patrolBrain, new object[] { EnemyState.Notice, "ring test" });
            for (int i = 0; i < 10; i++)
            {
                change.Invoke(patrolBrain, new object[] { EnemyState.Chase, "ring test" });
                change.Invoke(patrolBrain, new object[] { EnemyState.Notice, "ring test" });
            }
            Assert.That(patrolBrain.TransitionHistory.Count, Is.EqualTo(16));
            Assert.That(patrolBrain.TransitionHistory[0].Reason, Is.EqualTo("ring test"));
        }

        [UnityTest]
        public IEnumerator FactoryBruteWithZeroRangeStaysStationaryAndIdle()
        {
            yield return AssertZeroRangeEnemyStaysOnWatch("Brute");
        }

        [UnityTest]
        public IEnumerator FactoryWalkerWithZeroRangeStaysStationaryAndIdle()
        {
            yield return AssertZeroRangeEnemyStaysOnWatch("Walker");
        }

        [UnityTest]
        public IEnumerator FactoryBruteTwoWallShortSegmentUsesSentinelContract()
        {
            yield return AssertClosedTwoWallSegmentBecomesSentinel("Brute");
        }

        [UnityTest]
        public IEnumerator FactoryWalkerTwoWallShortSegmentUsesSentinelContract()
        {
            yield return AssertClosedTwoWallSegmentBecomesSentinel("Walker");
        }

        [UnityTest]
        public IEnumerator FactoryBrutePatrolsOpenSegmentBesideReverseWall()
        {
            yield return AssertOpenSegmentContinuesBesideReverseWall("Brute");
        }

        [UnityTest]
        public IEnumerator FactoryWalkerPatrolsOpenSegmentBesideReverseWall()
        {
            yield return AssertOpenSegmentContinuesBesideReverseWall("Walker");
        }

        [UnityTest]
        public IEnumerator FactoryFlyerWithZeroRangeStaysStationaryAndIdleOrFly()
        {
            yield return AssertFlyerWithZeroRangeStaysStationary();
        }

        [UnityTest]
        public IEnumerator FactoryBruteOnlyDamagesOnceAtAttackFrame()
        {
            yield return AssertBruteDamagesOnceAtAttackFrame(true);
        }

        [UnityTest]
        public IEnumerator FactoryBruteFallsBackWhenAnimationPlayerDisabled()
        {
            yield return AssertBruteDamagesOnceAtAttackFrame(false);
        }

        IEnumerator AssertBruteDamagesOnceAtAttackFrame(bool animationPlayerEnabled)
        {
            EnemyAttackCoordinator.Reset();
            BuildFactoryTileFloor();
            BuildPlayerWithHook(false);
            playerObject.transform.position = new Vector2(1.6f, .9f);
            Rigidbody2D playerBody = playerObject.GetComponent<Rigidbody2D>();
            playerBody.position = playerObject.transform.position;
            motor.ExternalControl = true;
            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            playerHealthTuning.maxHealth = 20f;
            playerHealthTuning.invulnerabilitySeconds = 0f;
            playerHealthTuning.knockbackSpeed = Vector2.zero;
            playerHealthTuning.damageHitstop = 0f;
            SetField(playerHealth, "tuning", playerHealthTuning);
            BuildFactoryBruteFromPrefab();
            SpriteAnimPlayer animPlayer = bruteObject.GetComponentInChildren<SpriteAnimPlayer>(true);
            Assert.That(animPlayer, Is.Not.Null, "factory Brute animasyon oynatıcısı taşımalı");
            animPlayer.enabled = animationPlayerEnabled;
            SetField(brain, "player", playerHealth);
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            definition.noticeWaitDuration = .02f;
            definition.telegraphDuration = .08f;
            definition.attackDuration = .3f;
            definition.recoverDuration = .2f;
            definition.attackCooldown = 2f;
            brain.ResetBrain();
            Physics2D.SyncTransforms();

            SpriteAnimClip attackClip = definition.visualSet.Find("attack");
            float eventOffset = definition.attackDuration * attackClip.eventFrame / attackClip.frames.Length;
            float attackStarted = -1f;
            float firstDamageAt = -1f;
            int hitCount = 0;
            int attackCount = 0;
            brain.StateChanged += (_, next) =>
            {
                if (next == EnemyState.Attack) { attackStarted = Time.time; attackCount++; }
            };
            playerHealth.Damaged += () => { hitCount++; if (firstDamageAt < 0f) firstDamageAt = Time.time; };

            float deadline = Time.time + 4f;
            while (hitCount == 0 && Time.time < deadline) yield return new WaitForFixedUpdate();
            Assert.That(attackCount, Is.EqualTo(1), "hedef yalnızca bir saldırı salınımına girmeli");
            Assert.That(hitCount, Is.EqualTo(1), "tek salınım oyuncuya en fazla bir isabet vermeli");
            Assert.That(firstDamageAt, Is.GreaterThanOrEqualTo(attackStarted + eventOffset - .025f),
                "hasar attack klibinin kare 1 olayından önce gelmemeli");
            while (brain.CurrentState == EnemyState.Attack && Time.time < deadline)
                yield return new WaitForFixedUpdate();
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.That(hitCount, Is.EqualTo(1), "Attack durumu boyunca isabet kilidi ikinci hasarı engellemeli");
        }

        [UnityTest]
        public IEnumerator FactoryBruteLocksFacingDuringTelegraph()
        {
            EnemyAttackCoordinator.Reset();
            BuildFactoryTileFloor();
            PlayerHealth target = BuildStationaryTarget(new Vector2(1.6f, .9f));
            BuildFactoryBruteFromPrefab();
            SetField(brain, "player", target);
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            definition.noticeWaitDuration = .02f;
            definition.telegraphDuration = .3f;
            definition.attackCooldown = 2f;
            Physics2D.SyncTransforms();

            int lockedFacing = 0;
            bool sawTelegraph = false;
            brain.StateChanged += (_, next) =>
            {
                if (next == EnemyState.Telegraph)
                {
                    sawTelegraph = true;
                    lockedFacing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(brain);
                    target.transform.position = new Vector2(-2f, .9f);
                    target.GetComponent<Rigidbody2D>().position = target.transform.position;
                }
            };

            float deadline = Time.time + 3f;
            while (!sawTelegraph && Time.time < deadline) yield return new WaitForFixedUpdate();
            Assert.That(sawTelegraph, Is.True, "Brute Telegraph'a ulaşmalı");
            while (brain.CurrentState == EnemyState.Telegraph && Time.time < deadline)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(brain), Is.EqualTo(lockedFacing),
                    "Brute Telegraph boyunca saldırı yönünü korumalı");
            }
            Assert.That(typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(brain), Is.EqualTo(lockedFacing));
        }

        [UnityTest]
        public IEnumerator FactoryBruteShieldIsInvisibleAndKeepsBlockedSparkAnchor()
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrutePrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Transform shield = prefab.transform.Find("Shield");
            Assert.That(shield, Is.Not.Null, "Brute prefabında görünmez Shield çıpası kalmalı");
            Assert.That(shield.GetComponent<SpriteRenderer>(), Is.Null, "Shield renderer taşımamalı");
            patrolObject = Object.Instantiate(prefab);
            shield = patrolObject.transform.Find("Shield");
            EnemyVisualFeedback feedback = patrolObject.GetComponent<EnemyVisualFeedback>();
            Assert.That(feedback, Is.Not.Null);
            ParticleSystem sparks = shield.GetComponentInChildren<ParticleSystem>(true);
            Assert.That(sparks, Is.Not.Null, "blok kıvılcımları çıpa altında üretilmeli");
            var main = sparks.main;
            main.startLifetime = .5f;
            typeof(EnemyVisualFeedback).GetMethod("OnSwordBlocked", Private)
                .Invoke(feedback, new object[] { (Vector2)patrolObject.transform.position, Vector2.right });
            Assert.That(sparks.particleCount, Is.GreaterThan(0), "blok olayı kıvılcım üretmeli");
            yield return null;
#else
            Assert.Ignore("Prefab doğrulaması Editor AssetDatabase gerektirir.");
#endif
        }

        PlayerHealth BuildStationaryTarget(Vector2 position)
        {
            BuildPlayerWithHook(false);
            playerObject.transform.position = position;
            Rigidbody2D playerBody = playerObject.GetComponent<Rigidbody2D>();
            playerBody.position = position;
            motor.ExternalControl = true;
            playerObject.GetComponent<PlayerInputReader>().SetMoveXOverride(0f);

            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            playerHealthTuning.maxHealth = 5f;
            playerHealthTuning.knockbackSpeed = Vector2.zero;
            playerHealthTuning.damageHitstop = 0f;
            SetField(playerHealth, "tuning", playerHealthTuning);
            return playerHealth;
        }

        void BuildBoxFloor(float centerX, float width)
        {
            floorObject = new GameObject("Ground") { layer = LayerMask.NameToLayer("Ground") };
            floorObject.transform.position = new Vector2(centerX, -.5f);
            floorObject.AddComponent<BoxCollider2D>().size = new Vector2(width, 1f);
        }

        IEnumerator WaitForBruteToStop(Vector2 startPosition, float minimumTravel)
        {
            bool enteredChase = false;
            bool movedTowardTarget = false;
            brain.StateChanged += (_, next) => enteredChase |= next == EnemyState.Chase;

            float deadline = Time.time + 4f;
            Rigidbody2D body = bruteObject.GetComponent<Rigidbody2D>();
            while (Time.time < deadline)
            {
                movedTowardTarget |= body.position.x >= startPosition.x + minimumTravel;
                if (enteredChase && movedTowardTarget && Mathf.Abs(body.linearVelocity.x) < .05f)
                    break;
                yield return new WaitForFixedUpdate();
            }

            Assert.That(enteredChase, Is.True, "Factory Brute önce Chase durumuna geçmeli");
            Assert.That(movedTowardTarget, Is.True, "Brute hedefe doğru yaklaşmalı");
            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Chase));
            Assert.That(Mathf.Abs(body.linearVelocity.x), Is.LessThan(.05f), "engel önünde yatay hız sıfırlanmalı");

            Vector2 stoppedPosition = body.position;
            for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();

            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Chase), "hedef görünürken Brute Chase'te beklemeli");
            Assert.That(body.position.x, Is.EqualTo(stoppedPosition.x).Within(.03f), "Brute engele basmamalı");
            Assert.That(body.position.y, Is.EqualTo(startPosition.y).Within(.15f), "Brute boşluğa düşmemeli");
            int facing = (int)typeof(EnemyBrain).GetProperty("Facing", Private).GetValue(brain);
            Assert.That(facing, Is.EqualTo(1), "Brute beklerken oyuncuya dönük kalmalı");
        }

        void ApplyFactoryBruteValues()
        {
            definition.maxHealth = 5f;
            definition.gravityScale = 3f;
            definition.moveSpeed = 1.5f;
            definition.chaseSpeed = 1.5f;
            definition.detectionRadius = 6f;
            definition.loseTargetRadius = 8f;
            definition.preferredSpacing = 3.5f;
            definition.spacingTolerance = .25f;
            definition.waitMoveSpeed = .75f;
            definition.noticeWaitDuration = .15f;
            definition.telegraphDuration = .6f;
            definition.attackDuration = .2f;
            definition.recoverDuration = 1.5f;
            definition.attackCooldown = 1.5f;
            definition.attackDamage = 2f;
            definition.attackRange = 2f;
            definition.attackBoxForward = 1f;
            definition.attackBoxSize = new Vector2(2f, 1.5f);
            definition.shieldArcDegrees = 120f;
            definition.knockbackResistance = 1f;
        }

        void BuildFactoryTileFloor()
        {
            floorGridObject = new GameObject("Grid", typeof(Grid));
            floorObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer))
            {
                layer = LayerMask.NameToLayer("Ground")
            };
            floorObject.transform.SetParent(floorGridObject.transform, false);

            Tilemap tilemap = floorObject.GetComponent<Tilemap>();
            groundTile = ScriptableObject.CreateInstance<Tile>();
            groundTile.colliderType = Tile.ColliderType.Grid;
            for (int x = -20; x <= 20; x++)
                tilemap.SetTile(new Vector3Int(x, -1, 0), groundTile);

            floorObject.AddComponent<TilemapCollider2D>();
            Physics2D.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator FactoryBruteFromFiveUnitsTelegraphsAndDamagesIdlePlayer()
        {
            EnemyAttackCoordinator.Reset();
            BuildBrute();
            ApplyFactoryBruteValues();
            BuildPlayerWithHook(false);
            BuildFactoryTileFloor();

            bruteObject.transform.position = new Vector2(5f, 1.2f);
            typeof(EnemyBrain).GetProperty("Facing", Private).SetValue(brain, -1);
            playerObject.transform.position = new Vector2(0f, .9f);
            Rigidbody2D playerBody = playerObject.GetComponent<Rigidbody2D>();
            playerBody.position = playerObject.transform.position;
            PlayerInputReader input = playerObject.GetComponent<PlayerInputReader>();
            input.SetMoveXOverride(0f);

            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            playerHealthTuning.maxHealth = 5f;
            playerHealthTuning.invulnerabilitySeconds = 1f;
            playerHealthTuning.knockbackSpeed = Vector2.zero;
            playerHealthTuning.damageHitstop = 0f;
            SetField(playerHealth, "tuning", playerHealthTuning);
            SetField(brain, "player", playerHealth);
            bruteObject.GetComponent<ContactDamage>().enabled = false;

            bool sawTelegraph = false;
            brain.StateChanged += (_, next) => sawTelegraph |= next == EnemyState.Telegraph;
            Physics2D.SyncTransforms();

            yield return new WaitForFixedUpdate();
            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(5f), "temas hasarı kapalı olmalı");

            float deadline = Time.time + 5f;
            while (Time.time < deadline && playerHealth.CurrentHealth >= 5f)
                yield return new WaitForFixedUpdate();

            Assert.That(sawTelegraph, Is.True, "fabrika değerleriyle Brute telegraph'a geçmeli");
            Assert.That(playerHealth.CurrentHealth, Is.LessThan(5f),
                "5 birimden yaklaşan Brute saldırısı oyuncuya hasar vermeli");
        }

        [UnityTest]
        public IEnumerator HeavyHookPullsPlayerTowardFactoryBrute()
        {
            Time.timeScale = 1f;
            BuildFactoryBruteFromPrefab();
            BuildPlayerWithHook();
            bruteObject.transform.position = new Vector2(4f, .7f);
            playerObject.transform.position = new Vector2(0f, .4f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();

            Assert.That(bruteObject.layer, Is.EqualTo(LayerMask.NameToLayer("Enemy")));
            HookPullable pullable = bruteObject.GetComponent<HookPullable>();
            Assert.That(pullable, Is.Not.Null, "prefab HookPullable taşımalı");
            Assert.That(pullable.WeightClass, Is.EqualTo(HookWeightClass.Heavy),
                "Heavy değeri gerçek Brute prefabından gelmeli");
            Assert.That(pullable.Body, Is.SameAs(bruteObject.GetComponent<Rigidbody2D>()),
                "prefab HookPullable gerçek Rigidbody'yi kullanmalı");
            Assert.That((hookTuning.pullableLayers.value & (1 << bruteObject.layer)), Is.Not.Zero,
                "Factory Enemy katmanı varsayılan ağır/hedef maskesinde olmalı");

            Vector2 start = motor.Position;
            PlayerInputReader input = playerObject.GetComponent<PlayerInputReader>();
            input.SetPointerWorldOverride(bruteObject.transform.position);
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);

            float deadline = Time.time + 2f;
            while (Time.time < deadline && hook.State != HookState.Pulling)
                yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Pulling), "kanca Brute collider'ına tutunmalı");
            Assert.That(hook.ActivePullable, Is.SameAs(pullable));
            yield return new WaitForFixedUpdate();
            Assert.That(motor.Position.x, Is.GreaterThan(start.x), "ağır hedef oyuncuyu kendine çekmeli");
        }

        [UnityTest]
        public IEnumerator FactoryBruteChaseStopsAtWallWithoutPushingIntoIt()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            BuildBoxFloor(0f, 20f);
            PlayerHealth playerHealth = BuildStationaryTarget(new Vector2(4f, 5f));
            BuildFactoryBruteFromPrefab();
            SetField(brain, "player", playerHealth);
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            brain.ResetBrain();

            obstacleObject = new GameObject("Wall") { layer = LayerMask.NameToLayer("Ground") };
            obstacleObject.transform.position = new Vector2(1.2f, 1.2f);
            BoxCollider2D wallCollider = obstacleObject.AddComponent<BoxCollider2D>();
            wallCollider.size = new Vector2(.2f, 1.2f);
            Vector2 wallStart = obstacleObject.transform.position;
            Vector2 start = bruteObject.transform.position;
            Physics2D.SyncTransforms();

            yield return WaitForBruteToStop(start, .1f);

            Collider2D bruteCollider = bruteObject.GetComponent<Collider2D>();
            Assert.That(bruteCollider.bounds.max.x,
                Is.LessThanOrEqualTo(wallCollider.bounds.min.x + .03f), "Brute duvar collider'ına basmamalı");
            Assert.That((Vector2)obstacleObject.transform.position, Is.EqualTo(wallStart), "duvar itilmemeli");
        }

        [UnityTest]
        public IEnumerator FactoryBruteChaseStopsAtGroundGapWithoutFalling()
        {
            Time.timeScale = 1f;
            EnemyAttackCoordinator.Reset();
            BuildBoxFloor(-2f, 6f);
            farFloorObject = new GameObject("FarGround") { layer = LayerMask.NameToLayer("Ground") };
            farFloorObject.transform.position = new Vector2(5f, -.5f);
            farFloorObject.AddComponent<BoxCollider2D>().size = new Vector2(4f, 1f);
            PlayerHealth playerHealth = BuildStationaryTarget(new Vector2(4f, .9f));
            BuildFactoryBruteFromPrefab();
            SetField(brain, "player", playerHealth);
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            Vector2 start = bruteObject.transform.position;
            Physics2D.SyncTransforms();

            yield return WaitForBruteToStop(start, .1f);

            Assert.That(bruteObject.GetComponent<Collider2D>().bounds.max.x,
                Is.LessThanOrEqualTo(floorObject.GetComponent<Collider2D>().bounds.max.x + .15f),
                "Brute boşluğa belirgin biçimde taşmamalı");
        }

        [UnityTest]
        public IEnumerator NextTelegraphWaitsForRecoverAndAttackCooldown()
        {
            BuildBrute(.04f, .08f, .1f, .2f);
            BuildPlayerWithHook();
            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            SetField(playerHealth, "tuning", playerHealthTuning);
            SetField(brain, "player", playerHealth);
            bruteObject.GetComponent<ContactDamage>().enabled = false;
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            playerObject.transform.position = new Vector2(1.6f, .9f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            motor.ExternalControl = true;
            Physics2D.SyncTransforms();

            float recoverStarted = -1f;
            float secondTelegraph = -1f;
            int telegraphs = 0;
            brain.StateChanged += (previous, next) =>
            {
                if (next == EnemyState.Recover && recoverStarted < 0f) recoverStarted = Time.time;
                if (next == EnemyState.Telegraph && ++telegraphs == 2) secondTelegraph = Time.time;
            };

            float deadline = Time.time + 3f;
            while (secondTelegraph < 0f && Time.time < deadline) yield return new WaitForFixedUpdate();

            Assert.That(secondTelegraph, Is.GreaterThanOrEqualTo(recoverStarted + definition.recoverDuration + definition.attackCooldown - .03f),
                "ikinci telegraph Recover ve cooldown tamamlanmadan başlamamalı");
        }

        [Test]
        public void HurtStunnedPulledAndDeadReleaseBruteTokenAndHitLockFromTelegraphAndAttack()
        {
            EnemyAttackCoordinator.Reset();
            BuildBrute();
            SetField(brain, "player", null);
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            EnemyState[] interruptions = { EnemyState.Hurt, EnemyState.Stunned, EnemyState.Pulled, EnemyState.Dead };
            foreach (EnemyState phase in new[] { EnemyState.Telegraph, EnemyState.Attack })
            {
                foreach (EnemyState interruption in interruptions)
                {
                    change.Invoke(brain, new object[] { EnemyState.Patrol, "test reset" });
                    change.Invoke(brain, new object[] { EnemyState.Notice, "test acquire" });
                    change.Invoke(brain, new object[] { EnemyState.Telegraph, "test acquire" });
                    if (phase == EnemyState.Attack)
                        change.Invoke(brain, new object[] { EnemyState.Attack, "test attack" });
                    SetField(brain, "attackHitConsumed", true);
                    Assert.That(EnemyAttackCoordinator.ActiveCount, Is.EqualTo(2), $"{phase} token cost before {interruption}");

                    change.Invoke(brain, new object[] { interruption, "test interruption" });

                    Assert.That(EnemyAttackCoordinator.ActiveCount, Is.Zero, $"{phase}->{interruption} token release");
                    Assert.That(GetField<bool>(brain, "attackHitConsumed"), Is.False, $"{phase}->{interruption} hit lock release");
                }
            }
        }

        [UnityTest]
        public IEnumerator ReturnReengagesOnlyAfterCooldownWithoutRestoringHealth()
        {
            BuildBrute();
            BuildPlayerWithHook(false);
            PlayerHealth target = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            SetField(target, "tuning", playerHealthTuning);
            SetField(brain, "player", target);
            definition.gravityScale = 0f;
            definition.reactionDelay = 0f;
            definition.reengageCooldown = .75f;
            bruteObject.GetComponent<Rigidbody2D>().gravityScale = 0f;
            playerObject.transform.position = new Vector2(3f, 1f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            EnemyHealth health = bruteObject.GetComponent<EnemyHealth>();
            SetField(health, "health", 4f);
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            float enteredAt = Time.time;
            float chaseAt = -1f;
            brain.StateChanged += (_, next) => { if (next == EnemyState.Chase && chaseAt < 0f) chaseAt = Time.time; };
            change.Invoke(brain, new object[] { EnemyState.Return, "test return" });

            for (int i = 0; i < 50 && chaseAt < 0f; i++)
            {
                yield return new WaitForFixedUpdate();
                if (Time.time - enteredAt < .7f) Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Return));
                Assert.That(health.Health, Is.EqualTo(4f));
            }

            Assert.That(chaseAt, Is.GreaterThanOrEqualTo(enteredAt + .75f - Time.fixedDeltaTime));
            Assert.That(health.Health, Is.EqualTo(4f));
        }

        [UnityTest]
        public IEnumerator ChaseWithoutHorizontalProgressEntersSearch()
        {
            BuildBrute();
            BuildPlayerWithHook(false);
            PlayerHealth target = playerObject.AddComponent<PlayerHealth>();
            playerHealthTuning = ScriptableObject.CreateInstance<PlayerHealthTuning>();
            SetField(target, "tuning", playerHealthTuning);
            SetField(brain, "player", target);
            definition.gravityScale = 0f;
            definition.reactionDelay = 0f;
            definition.stuckTime = .2f;
            definition.stuckMinProgress = .05f;
            definition.chaseSpeed = 0f;
            bruteObject.GetComponent<Rigidbody2D>().gravityScale = 0f;
            playerObject.transform.position = new Vector2(5f, 1f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            change.Invoke(brain, new object[] { EnemyState.Notice, "test chase" });
            change.Invoke(brain, new object[] { EnemyState.Chase, "test chase" });

            for (int i = 0; i < 30 && brain.CurrentState == EnemyState.Chase; i++)
                yield return new WaitForFixedUpdate();

            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Search));
        }

        [UnityTest]
        public IEnumerator BruteWaitsAtPreferredDistanceWhileAttackTokensAreOccupied()
        {
            BuildBoxFloor(0f, 20f);
            BuildBrute();
            BuildStationaryTarget(new Vector2(1.5f, .9f));
            SetField(brain, "player", playerObject.GetComponent<PlayerHealth>());
            bruteObject.transform.position = new Vector2(0f, 1.2f);
            bruteObject.GetComponent<Rigidbody2D>().position = bruteObject.transform.position;
            definition.preferredSpacing = 3.5f;
            definition.spacingTolerance = .2f;
            definition.waitMoveSpeed = .75f;
            EnemyAttackCoordinator.Reset();
            object occupyingBruteToken = new object();
            Assert.That(EnemyAttackCoordinator.TryAcquire(occupyingBruteToken, 2), Is.True);
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            change.Invoke(brain, new object[] { EnemyState.Wait, "test occupied pool" });
            float startX = bruteObject.transform.position.x;

            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();

            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Wait));
            Assert.That(EnemyAttackCoordinator.ActiveCost, Is.EqualTo(2));
            Assert.That(bruteObject.transform.position.x, Is.LessThan(startX - .05f),
                "jeton bekleyen Brute hedefe çok yakınken mesafe açmalı");
        }

        [UnityTest]
        public IEnumerator BruteDelaysTurningTowardRearPlayerAndDoesNotBlockDuringTurn()
        {
            BuildBoxFloor(0f, 20f);
            BuildFactoryBruteFromPrefab();
            BuildStationaryTarget(new Vector2(4f, 1.2f));
            SetField(brain, "player", playerObject.GetComponent<PlayerHealth>());
            definition.turnAroundDelay = .35f;
            typeof(EnemyBrain).GetProperty("Facing", Private).SetValue(brain, 1);
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            change.Invoke(brain, new object[] { EnemyState.Notice, "test chase" });
            change.Invoke(brain, new object[] { EnemyState.Chase, "test chase" });
            yield return new WaitForFixedUpdate();

            playerObject.transform.position = new Vector2(-1.5f, 1.2f);
            playerObject.GetComponent<Rigidbody2D>().position = playerObject.transform.position;
            yield return new WaitForFixedUpdate();
            Assert.That(brain.DebugFacing, Is.EqualTo(1), "Brute turn-around delay keeps the old direction");
            bool rearWasBlocked = brain.BlocksHit(
                new HitInfo(1f, Vector2.right, 0f, playerObject.GetComponent<PlayerHealth>()));
            Assert.That(rearWasBlocked, Is.False, "pending rear-facing direction must not block its hit");

            for (int i = 0; i < 30 && brain.DebugFacing == 1; i++) yield return new WaitForFixedUpdate();
            Assert.That(brain.DebugFacing, Is.EqualTo(-1), $"state={brain.CurrentState}, pending={GetField<int>(brain, "pendingFacing")}, timer={GetField<float>(brain, "turnAroundRemaining")}");
        }

        [Test]
        public void PlayerRespawnClearsBruteAttackAndCooldownState()
        {
            BuildBrute();
            SetField(brain, "player", null);
            definition.resetOnPlayerRespawn = true;
            EnemyHealth health = bruteObject.GetComponent<EnemyHealth>();
            SetField(brain, "attackHitEventRemaining", .1f);
            SetField(brain, "cooldownRemaining", 1.5f);
            var change = typeof(EnemyBrain).GetMethod("ChangeState", Private, null,
                new[] { typeof(EnemyState), typeof(string) }, null);
            change.Invoke(brain, new object[] { EnemyState.Notice, "test setup" });
            change.Invoke(brain, new object[] { EnemyState.Telegraph, "test setup" });
            change.Invoke(brain, new object[] { EnemyState.Attack, "test setup" });

            respawnEvent.Raise();

            Assert.That(health.IsDead, Is.False);
            Assert.That(brain.CurrentState, Is.EqualTo(EnemyState.Patrol));
            Assert.That(GetPrivateFloat(brain, "attackHitEventRemaining"), Is.Zero);
            Assert.That(GetPrivateFloat(brain, "cooldownRemaining"), Is.Zero);
        }

        static float GetPrivateFloat(object target, string name)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private);
                if (field != null) return (float)field.GetValue(target);
            }

            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        [TearDown]
        public void Clean()
        {
            foreach (GameObject obj in new[]
                { bruteObject, patrolObject, playerObject, floorObject, farFloorObject, obstacleObject, floorGridObject, hookVisual, cameraObject })
                if (obj != null) Object.DestroyImmediate(obj);
            if (groundTile != null) Object.DestroyImmediate(groundTile);
            if (ownsDefinition && definition != null) Object.Destroy(definition);
            if (hookTuning != null) Object.Destroy(hookTuning);
            if (movementTuning != null) Object.Destroy(movementTuning);
            if (playerHealthTuning != null) Object.Destroy(playerHealthTuning);
            if (respawnEvent != null) Object.Destroy(respawnEvent);
            if (runtimePatrolDefinition != null) Object.DestroyImmediate(runtimePatrolDefinition);
            if (runtimeFlyerVisualSet != null) Object.DestroyImmediate(runtimeFlyerVisualSet);
            EnemyAttackCoordinator.Reset();
            Time.timeScale = 1f;
        }
    }
}
