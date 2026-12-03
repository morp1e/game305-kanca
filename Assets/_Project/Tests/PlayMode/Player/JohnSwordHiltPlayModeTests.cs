#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Player
{
    public sealed class JohnSwordHiltPlayModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator Base50PxFrame25UsesSameWorldPivotMeasurement()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab);
            player.GetComponent<Game.Hook.GrappleHook>().enabled = false;
            PlayerAnimDriver driver = player.GetComponentInChildren<PlayerAnimDriver>(true);
            PlayerArmRig rig = player.GetComponent<PlayerArmRig>();
            SpriteAnimPlayer anim = player.GetComponentInChildren<SpriteAnimPlayer>(true);
            SpriteRenderer body = anim.GetComponent<SpriteRenderer>();
            SpriteRenderer hiltRenderer = rig.SwordHandTip.GetComponent<SpriteRenderer>();
            SpriteAnimClip frame25 = FindClip(anim, "attack_1");
            body.sprite = frame25.frames[0];
            string basePoints = "{\"clips\":[{\"name\":\"attack_1\",\"frames\":[{\"frame\":25,\"x\":28,\"y\":17}]}]}";
            System.Type handPointFileType = typeof(PlayerAnimDriver).GetNestedType("HandPointFile", BindingFlags.NonPublic);
            object parsed = JsonUtility.FromJson(basePoints, handPointFileType);
            object oldClips = handPointFileType.GetField("clips", BindingFlags.Instance | BindingFlags.Public).GetValue(parsed);
            SetField(driver, "handPointClips", oldClips);
            SetField(driver, "attackClip", "attack_1");
            SetField(driver, "attackStep", 0);
            SetField(driver, "attackAimAngle", 0f);
            SetField(driver, "attackArc", 0f);
            SetField(driver, "attackRemaining", 10f);
            yield return null;
            Physics2D.SyncTransforms();
            typeof(PlayerAnimDriver).GetMethod("ApplySwordHandPose", Private).Invoke(driver, null);
            Physics2D.SyncTransforms();
            Vector2 base50Hand = body.transform.TransformPoint(PlayerAnimDriver.HandPointLocalPosition(28f, 17f, rig.Facing));
            float errorPixels = Vector2.Distance(hiltRenderer.transform.position, base50Hand) * 16f;
            Debug.Log($"SWORD_HILT_MEASURE version=6b42475-base50 clip=attack_1 frame=25 errorPx={errorPixels:F3}");
            Assert.That(errorPixels, Is.LessThanOrEqualTo(1f));
            Object.Destroy(player);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverySwordAttackFrameKeepsHiltWithinOnePixelOfPaintedHand()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.That(prefab, Is.Not.Null);
            LogAssert.Expect(LogType.Error,
                "[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.");
            GameObject player = Object.Instantiate(prefab);
            player.GetComponent<Game.Hook.GrappleHook>().enabled = false;
            PlayerAnimDriver driver = player.GetComponentInChildren<PlayerAnimDriver>(true);
            SpriteAnimPlayer anim = player.GetComponentInChildren<SpriteAnimPlayer>(true);
            PlayerArmRig rig = player.GetComponent<PlayerArmRig>();
            SpriteRenderer body = anim.GetComponent<SpriteRenderer>();
            Transform hand = rig.SwordHandTip;
            SpriteRenderer hiltRenderer = hand.GetComponent<SpriteRenderer>();
            Assert.That(hiltRenderer, Is.Not.Null);

            string[] clips = { "attack_1", "attack_2", "attack_3", "air_attack" };
            foreach (string clipName in clips)
            {
                SpriteAnimClip clip = FindClip(anim, clipName);
                Assert.That(clip, Is.Not.Null, clipName);
                SetField(driver, "attackClip", clipName);
                SetField(driver, "attackStep", clipName == "attack_1" ? 0 : clipName == "attack_2" ? 1 : clipName == "attack_3" ? 2 : 0);
                SetField(driver, "attackAimAngle", 0f);
                SetField(driver, "attackArc", 0f);
                SetField(driver, "attackRemaining", 10f);
                for (int i = 0; i < clip.frames.Length; i++)
                {
                    body.sprite = clip.frames[i];
                    yield return null;
                    Physics2D.SyncTransforms();
                    typeof(PlayerAnimDriver).GetMethod("ApplySwordHandPose", Private).Invoke(driver, null);
                    Physics2D.SyncTransforms();
                    int sourceFrame = int.Parse(clip.frames[i].name.Substring(clip.frames[i].name.LastIndexOf('_') + 1));
                    Vector2 paintedHand = PaintedHandWorld(driver, body, clipName, sourceFrame, rig.Facing);
                    float errorPixels = Vector2.Distance(hiltRenderer.transform.position, paintedHand) * 16f;
                    Debug.Log($"SWORD_HILT_MEASURE version=new clip={clipName} frame={sourceFrame} errorPx={errorPixels:F3}");
                    Assert.That(errorPixels, Is.LessThanOrEqualTo(1f), $"{clipName} frame {sourceFrame}: hilt-hand gap {errorPixels:F2}px");
                }
            }
            Object.Destroy(player);
            yield return null;
        }

        static Vector2 PaintedHandWorld(PlayerAnimDriver driver, SpriteRenderer body, string clipName, int frame, int facing)
        {
            TextAsset data = Resources.Load<TextAsset>("sword-hand-points");
            Assert.That(data, Is.Not.Null);
            HandPointFile parsed = JsonUtility.FromJson<HandPointFile>(data.text);
            foreach (HandPointClip clip in parsed.clips)
                if (clip.name == clipName)
                    foreach (HandPoint point in clip.frames)
                        if (point.frame == frame)
                            return body.transform.TransformPoint(PlayerAnimDriver.HandPointLocalPosition(point.x, point.y, facing));
            Assert.Fail($"{clipName} frame {frame} hand point is missing.");
            return Vector2.zero;
        }

        static SpriteAnimClip FindClip(SpriteAnimPlayer anim, string name)
        {
            SpriteAnimSet set = (SpriteAnimSet)typeof(SpriteAnimPlayer).GetField("set", Private).GetValue(anim);
            return set != null ? set.Find(name) : null;
        }

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        [System.Serializable] sealed class HandPointFile { public HandPointClip[] clips; }
        [System.Serializable] sealed class HandPointClip { public string name; public HandPoint[] frames; }
        [System.Serializable] sealed class HandPoint { public int frame; public float x; public float y; }
    }
}
#endif
