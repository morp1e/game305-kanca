using System.Collections;
using System.Reflection;
using Game.Core;
using Game.Feedback;
using Game.Hook;
using Game.Input;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class HookFeedbackTests
    {
        GameObject floor, wall, player, hookVisual, cameraObject, reticle;
        PlayerInputReader input;
        GrappleHook hook;
        HookFeedback feedback;
        TrailRenderer trail;
        Vector2Event kickEvent;
        int kickCount;

        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static void SetField(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);

        [SetUp]
        public void Build()
        {
            floor = new GameObject("Floor") { layer = LayerMask.NameToLayer("Ground") };
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(60f, 1f);
            wall = new GameObject("GroundWall") { layer = LayerMask.NameToLayer("Ground") };
            wall.transform.position = new Vector3(6f, 4f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 8f);

            cameraObject = new GameObject("Camera"); cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var cam = cameraObject.AddComponent<Camera>(); cam.orthographic = true;
            hookVisual = new GameObject("GrappleHookVisual");
            reticle = new GameObject("Reticle");
            reticle.AddComponent<SpriteRenderer>();
            kickEvent = ScriptableObject.CreateInstance<Vector2Event>(); kickEvent.Register(_ => kickCount++);
            player = new GameObject("Player") { layer = LayerMask.NameToLayer("Player") };
            player.SetActive(false); player.transform.position = new Vector3(0f, 1f, 0f);
            player.AddComponent<Rigidbody2D>(); player.AddComponent<CapsuleCollider2D>().size = new Vector2(0.8f, 1.9f);
            input = player.AddComponent<PlayerInputReader>();
            var motor = player.AddComponent<PlayerMotor>(); hook = player.AddComponent<GrappleHook>(); feedback = player.AddComponent<HookFeedback>();
            SetField(motor, "tuning", ScriptableObject.CreateInstance<PlayerMovementTuning>()); SetField(motor, "input", input);
            SetField(hook, "tuning", ScriptableObject.CreateInstance<GrappleHookTuning>()); SetField(hook, "input", input);
            SetField(hook, "body", motor); SetField(hook, "hookVisual", hookVisual.transform); SetField(hook, "aimCamera", cam);
            SetField(hook, "reticle", reticle.transform);
            SetField(feedback, "hook", hook); SetField(feedback, "hookVisual", hookVisual.transform); SetField(feedback, "kickEvent", kickEvent);
            player.SetActive(true); trail = feedback.GetComponentInChildren<TrailRenderer>();
            Assert.That(hookVisual.activeSelf, Is.False, "InHand durumunda kanca görseli gizli olmalı");
            Assert.That(trail.time, Is.GreaterThanOrEqualTo(0.28f), "iz en az kancanın uçuş süresini kapsamalı");
        }

        [TearDown]
        public void Clean()
        {
            foreach (var go in new[] { player, hookVisual, reticle, wall, floor, cameraObject }) Object.Destroy(go);
            if (kickEvent != null) Object.Destroy(kickEvent);
        }

        [UnityTest]
        public IEnumerator SurfacePull_RaisesOneKickWithoutTrailAndShowsHook()
        {
            for (var i = 0; i < 30; i++) yield return new WaitForFixedUpdate();
            var screen = (Vector2)cameraObject.GetComponent<Camera>().WorldToScreenPoint(new Vector2(12f, 1f));
            SetField(input, "<PointerScreen>k__BackingField", screen);
            Vector3 trailStart = trail.transform.position;
            hookVisual.transform.position += Vector3.right;
            typeof(HookFeedback).GetMethod("UpdateTrailPosition", Private).Invoke(feedback, null);
            Assert.That(trail.transform.position, Is.EqualTo(hookVisual.transform.position),
                "iz yayıcısı her zaman kanca ucu konumunu izlemeli");
            hookVisual.transform.position -= Vector3.right;
            trail.transform.position = trailStart;
            bool sawThrown = false;
            bool sawThrownVisual = false;
            hook.StateChanged += state =>
            {
                if (state != HookState.Thrown) return;
                sawThrown = trail.emitting;
                sawThrownVisual = hookVisual.activeSelf;
            };
            typeof(GrappleHook).GetMethod("FireHook", Private).Invoke(hook, null);
            for (var i = 0; i < 100 && hook.State != HookState.InHand; i++) yield return new WaitForFixedUpdate();
            Assert.That(sawThrown, Is.False, "Thrown durumunda zincirin yanında ikinci bir iz çizilmemeli");
            Assert.That(sawThrownVisual, Is.True, "Thrown durumunda kanca görseli görünür olmalı");
            Assert.That(kickCount, Is.EqualTo(1), "yüzey çekiş itkisi bir kez yükseltilmeli");
            Assert.That(hook.State, Is.EqualTo(HookState.InHand));
            Assert.That(trail.emitting, Is.False, "InHand durumunda iz kapalı olmalı");
        }

        [UnityTest]
        public IEnumerator AimReticleIsHiddenAfterThrowUntilHookReturnsToHand()
        {
            var renderer = reticle.GetComponent<SpriteRenderer>();
            Assert.That(renderer.enabled, Is.True, "Nişangah eldeyken görünür olmalı");
            var changeState = typeof(GrappleHook).GetMethod("ChangeState", Private);
            changeState.Invoke(hook, new object[] { HookState.Thrown });
            Assert.That(renderer.enabled, Is.False, "Atıştan sonra nişan işareti hedefte kalmamalı");
            changeState.Invoke(hook, new object[] { HookState.Stuck });
            Assert.That(renderer.enabled, Is.False, "Tutunmada hedef işareti kanca ucunda görünmemeli");
            changeState.Invoke(hook, new object[] { HookState.Launch });
            Assert.That(renderer.enabled, Is.False, "Bırakışta hedef işareti görünmemeli");
            hook.ResetToHand();
            Assert.That(renderer.enabled, Is.True, "Kanca ele dönünce nişangah yeniden görünmeli");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AimLineIsHiddenUntilPointerMovesThenFades()
        {
            feedback.SetAimAlways(false);
            feedback.RefreshNow();
            var line = feedback.transform.Find("AimLine").GetComponent<LineRenderer>();
            Assert.That(feedback.AimVisibility, Is.EqualTo(0f), "nişan alınmazken çizgi görünmemeli");
            Assert.That(line.enabled, Is.False);
            var screen = (Vector2)cameraObject.GetComponent<Camera>().WorldToScreenPoint(new Vector2(4f, 3f));
            SetField(input, "<PointerScreen>k__BackingField", screen);
            feedback.RefreshNow();
            Assert.That(feedback.AimVisibility, Is.EqualTo(1f), "imleç hareket edince çizgi görünmeli");
            Assert.That(line.enabled, Is.True);
            Assert.That(line.startColor.a, Is.LessThan(1f), "çizgi düşük opaklıkta çizilmeli");
            Assert.That(line.endWidth, Is.LessThan(line.startWidth), "çizgi hedefe doğru incelmeli");

            var armRig = player.AddComponent<PlayerArmRig>();
            var armPivot = new GameObject("HookArmPivot").transform;
            armPivot.SetParent(player.transform, false);
            armPivot.localPosition = new Vector3(0.3f, 0.8f, 0f);
            var handTip = new GameObject("HandTip").transform;
            handTip.SetParent(armPivot, false);
            handTip.localPosition = new Vector3(0.55f, 0.1f, 0f);
            SetField(armRig, "hookArmPivot", armPivot);
            feedback.RefreshNow();
            Assert.That(Vector2.Distance(line.GetPosition(0), handTip.position), Is.LessThanOrEqualTo(0.1f),
                "nişan çizgisi zincirle aynı kanca eli noktasından başlamalı");
            Assert.That(Vector2.Distance(line.GetPosition(0), hookVisual.transform.position), Is.GreaterThan(0.1f),
                "test eli ayak/kanca görseli başlangıcından ayrı olmalı");
            yield return new WaitForSecondsRealtime(1f);
            feedback.RefreshNow();
            Assert.That(feedback.AimVisibility, Is.EqualTo(0f), "hareketsiz imleçte çizgi sönmeli");
            feedback.SetAimAlways(true);
            feedback.RefreshNow();
            Assert.That(feedback.AimVisibility, Is.EqualTo(1f), "ui.aimAlways seçeneği çizgiyi sürekli göstermeli");
        }
    }
}
