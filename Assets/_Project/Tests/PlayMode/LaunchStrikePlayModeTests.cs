using System;
using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Enemies;
using Game.Hook;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class LaunchStrikePlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject player;
        GameObject cameraObject;
        GameObject hookVisual;
        GameObject target;
        GameObject floor;
        GameObject wall;
        PlayerInputReader input;
        PlayerMotor motor;
        GrappleHook hook;
        SwordAttack attack;
        LaunchStrikeWindow window;
        SwordTuning swordTuning;
        GrappleHookTuning hookTuning;
        TrainingDummyTuning dummyTuning;
        PlayerMovementTuning movementTuning;
        EnemyDefinition enemyDefinition;

        static void SetField(object instance, string name, object value)
        {
            for (var type = instance.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, Private);
                if (field != null)
                {
                    field.SetValue(instance, value);
                    return;
                }
            }

            throw new MissingFieldException(instance.GetType().Name, name);
        }

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            floor = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector2(0f, -0.5f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(60f, 1f);
            wall = new GameObject("GroundWall") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.position = new Vector2(6f, 4f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 8f);

            cameraObject = new GameObject("AimCamera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;

            player = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            player.SetActive(false);
            player.transform.position = new Vector2(0f, 1f);
            player.AddComponent<Rigidbody2D>().gravityScale = 0f;
            player.AddComponent<CapsuleCollider2D>().size = new Vector2(.8f, 1.9f);
            input = player.AddComponent<PlayerInputReader>();
            motor = player.AddComponent<PlayerMotor>();
            hook = player.AddComponent<GrappleHook>();
            attack = player.AddComponent<SwordAttack>();
            window = player.AddComponent<LaunchStrikeWindow>();
            hookVisual = new GameObject("HookVisual");

            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            hookTuning = ScriptableObject.CreateInstance<GrappleHookTuning>();
            hookTuning.throwSpeed = 30f;
            hookTuning.maxRange = 12f;
            hookTuning.impactFreeze = 0f;
            hookTuning.pullSpeed = 30f;
            hookTuning.arriveDistance = .3f;
            hookTuning.exitSpeedMult = 1f;
            hookTuning.exitUpMult = 1f;
            hookTuning.hookableLayers = LayerMask.GetMask("Ground");
            swordTuning = ScriptableObject.CreateInstance<SwordTuning>();
            swordTuning.lingerWindow = 0f;
            swordTuning.aimAssistDegrees = 0f;
            swordTuning.groundAttacks = new[]
            {
                PlayModeAttackFactory.Create("LaunchStrikeFirst", 1, 180, 80),
                PlayModeAttackFactory.Create("LaunchStrikeSecond", 1, 180, 80),
                PlayModeAttackFactory.Create("LaunchStrikeThird", 1, 180, 80)
            };
            foreach (AttackDefinition definition in swordTuning.groundAttacks)
            {
                definition.hitstopFrames = 0;
                definition.stun = .1f;
            }
            dummyTuning = ScriptableObject.CreateInstance<TrainingDummyTuning>();

            SetField(motor, "tuning", movementTuning);
            SetField(motor, "input", input);
            SetField(hook, "tuning", hookTuning);
            SetField(hook, "input", input);
            SetField(hook, "body", motor);
            SetField(hook, "hookVisual", hookVisual.transform);
            SetField(hook, "aimCamera", camera);
            SetField(attack, "tuning", swordTuning);
            SetField(attack, "input", input);
            SetField(attack, "body", motor);
            SetField(attack, "aimCamera", camera);
            SetField(window, "tuning", swordTuning);
            player.SetActive(true);
            motor.ExternalControl = true;
            motor.Velocity = Vector2.zero;
            input.SetPointerWorldOverride(new Vector2(5f, 1f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in new[] { player, cameraObject, hookVisual, target, floor, wall })
                if (go != null) Object.DestroyImmediate(go);
            foreach (HitstopService service in Object.FindObjectsByType<HitstopService>(FindObjectsSortMode.None))
                Object.DestroyImmediate(service.gameObject);
            if (swordTuning != null && swordTuning.groundAttacks != null)
                foreach (AttackDefinition definition in swordTuning.groundAttacks)
                    if (definition != null) Object.DestroyImmediate(definition);
            foreach (ScriptableObject asset in new ScriptableObject[] { movementTuning, hookTuning, swordTuning, dummyTuning, enemyDefinition })
                if (asset != null) Object.DestroyImmediate(asset);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator HookPullsPlayerToStoneAndFirstStrikeDealsOneAndAHalfDamage()
        {
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();

            input.SetPointerWorldOverride(new Vector2(12f, 1f));
            motor.ExternalControl = false;
            FireHook();
            bool stuck = false;
            bool pulling = false;
            bool launched = false;
            hook.StateChanged += state =>
            {
                if (state == HookState.Stuck) stuck = true;
                if (state == HookState.Pulling) pulling = true;
                if (state == HookState.Launch) launched = true;
            };
            for (int i = 0; i < 180 && !launched; i++) yield return new WaitForFixedUpdate();
            Debug.Log($"[LaunchStrike probe] test=stone hookState={hook.State} position={motor.Position} stuck={stuck} pulling={pulling} launched={launched}");
            Assert.IsTrue(stuck, "kanca Ground duvarına saplanmalı");
            Assert.IsTrue(pulling, "kanca çekişi başlamalı");
            Assert.IsTrue(launched, "çekiş fırlamayla sonuçlanmalı");
            Assert.IsTrue(window.IsActive, "fırlama geçişi pencereyi açmalı");

            target = MakeDummy(motor.Position + Vector2.right * 1.1f);
            TrainingDummy dummy = target.GetComponent<TrainingDummy>();
            yield return null;
            float initialHealth = dummy.Health;
            int hitCount = 0;
            int finisherFeedbackCount = 0;
            float baseDamage = swordTuning.groundAttacks[0].damage;
            attack.HitOccurred += (_, _, _) => hitCount++;
            attack.LaunchStrikeHitOccurred += (_, _, _) => finisherFeedbackCount++;
            Debug.Log($"[LaunchStrike probe] test=stone initialHealth={initialHealth} baseDamage={baseDamage} position={motor.Position} window={window.Remaining}");
            input.TriggerAttackForTest();
            for (int i = 0; i < 40 && hitCount == 0; i++) yield return new WaitForFixedUpdate();
            Debug.Log($"[LaunchStrike probe] test=stone finalHealth={dummy.Health} hitCount={hitCount} lastLaunch={attack.LastHitWasLaunchStrike}");
            Assert.AreEqual(1, hitCount, "tek hedef tek kez vurulmalı");
            Assert.That(dummy.Health, Is.EqualTo(1.5f).Within(.02f));
            Assert.IsTrue(attack.LastHitWasLaunchStrike, "isabet finisher geri bildirimi taşımalı");
            Assert.AreEqual(1, finisherFeedbackCount, "fırlama bitirici geri bildirim olayı bir kez çıkmalı");
            Assert.IsFalse(window.IsActive, "ilk isabet fırsatı tüketmeli");
        }

        [UnityTest]
        public IEnumerator DisabledWindowDoesNotReopenWhenHookLaunches()
        {
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            input.SetPointerWorldOverride(new Vector2(12f, 1f));
            motor.ExternalControl = false;
            FireHook();
            for (int i = 0; i < 100 && hook.State != HookState.Pulling; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Pulling));
            window.enabled = false;
            for (int i = 0; i < 100 && hook.State != HookState.Launch; i++) yield return new WaitForFixedUpdate();
            Assert.That(hook.State, Is.EqualTo(HookState.Launch));
            Assert.IsFalse(window.IsActive);
            window.enabled = true;
            Assert.IsFalse(window.IsActive);
        }

        [UnityTest]
        public IEnumerator ExpiredWindowDealsNormalDamage()
        {
            OpenOpportunity();
            yield return new WaitForSeconds(.5f);
            target = MakeDummy(new Vector2(1.2f, 1f));
            TrainingDummy dummy = target.GetComponent<TrainingDummy>();
            yield return null;
            float initialHealth = dummy.Health;
            int hitCount = 0;
            float baseDamage = swordTuning.groundAttacks[0].damage;
            attack.HitOccurred += (_, _, _) => hitCount++;
            Debug.Log($"[LaunchStrike probe] test=expired initialHealth={initialHealth} baseDamage={baseDamage} position={motor.Position} window={window.Remaining}");
            input.TriggerAttackForTest();
            for (int i = 0; i < 40 && hitCount == 0; i++) yield return new WaitForFixedUpdate();
            Debug.Log($"[LaunchStrike probe] test=expired finalHealth={dummy.Health} hitCount={hitCount} lastLaunch={attack.LastHitWasLaunchStrike}");
            Assert.AreEqual(1, hitCount, "normal vuruş sayısı bir olmalı");
            Assert.That(dummy.Health, Is.EqualTo(2f).Within(.02f));
            Assert.IsFalse(attack.LastHitWasLaunchStrike);
        }

        [UnityTest]
        public IEnumerator FrontBruteShieldBlocksLaunchStrikeAndConsumesWindow()
        {
            BuildBrute(new Vector2(1.2f, 1f));
            OpenOpportunity();
            EnemyHealth health = target.GetComponent<EnemyHealth>();
            input.TriggerAttackForTest();
            for (int i = 0; i < 40 && health.Health >= enemyDefinition.maxHealth; i++) yield return new WaitForFixedUpdate();
            Assert.That(health.Health, Is.EqualTo(enemyDefinition.maxHealth));
            Assert.IsFalse(window.IsActive, "engellenen temas da pencereyi tüketmeli");
            Assert.IsFalse(attack.LastHitWasLaunchStrike, "kalkan teması bonuslu isabet sayılmamalı");
            yield return null;
        }

        [UnityTest]
        public IEnumerator OnePullBonusesOnlyFirstOfTwoHits()
        {
            OpenOpportunity();
            target = MakeDummy(new Vector2(1.2f, 1f));
            TrainingDummy first = target.GetComponent<TrainingDummy>();
            yield return null;
            float firstInitialHealth = first.Health;
            int firstHitCount = 0;
            attack.HitOccurred += (_, _, _) => firstHitCount++;
            Debug.Log($"[LaunchStrike probe] test=two-hit-first initialHealth={firstInitialHealth} baseDamage={swordTuning.groundAttacks[0].damage} position={motor.Position} window={window.Remaining}");
            input.TriggerAttackForTest();
            for (int i = 0; i < 40 && firstHitCount == 0; i++) yield return new WaitForFixedUpdate();
            Debug.Log($"[LaunchStrike probe] test=two-hit-first finalHealth={first.Health} hitCount={firstHitCount} lastLaunch={attack.LastHitWasLaunchStrike}");
            Assert.That(first.Health, Is.EqualTo(1.5f).Within(.02f));
            Object.DestroyImmediate(target);
            target = null;

            for (int i = 0; i < 30 && attack.IsSwinging; i++) yield return new WaitForFixedUpdate();
            target = MakeDummy(new Vector2(1.2f, 1f));
            TrainingDummy second = target.GetComponent<TrainingDummy>();
            yield return null;
            float secondInitialHealth = second.Health;
            int secondHitCount = 0;
            attack.HitOccurred += (_, _, _) => secondHitCount++;
            Debug.Log($"[LaunchStrike probe] test=two-hit-second initialHealth={secondInitialHealth} baseDamage={swordTuning.groundAttacks[1].damage} position={motor.Position} window={window.Remaining}");
            input.TriggerAttackForTest();
            for (int i = 0; i < 40 && secondHitCount == 0; i++) yield return new WaitForFixedUpdate();
            Debug.Log($"[LaunchStrike probe] test=two-hit-second finalHealth={second.Health} hitCount={secondHitCount} lastLaunch={attack.LastHitWasLaunchStrike}");
            Assert.AreEqual(1, secondHitCount, "ikinci normal hedef tek kez vurulmalı");
            Assert.That(second.Health, Is.EqualTo(2f).Within(.02f));
            Assert.IsFalse(window.IsActive);
        }

        void OpenOpportunity()
        {
            window.OpenForTest(swordTuning.launchStrikeWindow);
        }

        void FireHook() => typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);

        GameObject MakeDummy(Vector2 position)
        {
            var go = new GameObject("TrainingDummy") { layer = LayerMask.NameToLayer("Enemy") };
            go.transform.position = position;
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            go.AddComponent<BoxCollider2D>().size = new Vector2(.5f, 1f);
            TrainingDummy dummy = go.AddComponent<TrainingDummy>();
            SetField(dummy, "tuning", dummyTuning);
            return go;
        }

        void BuildBrute(Vector2 position)
        {
            enemyDefinition = ScriptableObject.CreateInstance<EnemyDefinition>();
            enemyDefinition.maxHealth = 5f;
            enemyDefinition.gravityScale = 0f;
            enemyDefinition.shieldArcDegrees = 120f;
            enemyDefinition.groundLayers = LayerMask.GetMask("Ground");
            enemyDefinition.knockbackResistance = 1f;
            target = new GameObject("Brute") { layer = LayerMask.NameToLayer("Enemy") };
            target.SetActive(false);
            target.transform.position = position;
            target.AddComponent<Rigidbody2D>();
            target.AddComponent<BoxCollider2D>().size = new Vector2(1.3f, 2.4f);
            target.AddComponent<ContactDamage>();
            BruteBrain brain = target.AddComponent<BruteBrain>();
            EnemyHealth health = target.GetComponent<EnemyHealth>();
            SetField(brain, "definition", enemyDefinition);
            SetField(health, "definition", enemyDefinition);
            SetField(health, "brain", brain);
            target.SetActive(true);
            // Oyuncu Brute'un solunda; bu testte kalkan açıkça saldırgana dönük başlar.
            typeof(EnemyBrain).GetProperty("Facing", Private).SetValue(brain, -1);
        }
    }
}
