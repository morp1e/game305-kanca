using System.Collections;
using Game.CameraRig;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode.Camera
{
    public class CameraRigPlayModeTests
    {
        GameObject playerObject;
        GameObject targetObject;
        GameObject shakeObject;
        CameraTuning tuning;
        bool hadShakePreference;
        bool hadReducedPreference;
        float oldShakePreference;
        int oldReducedPreference;

        [SetUp]
        public void SetUp()
        {
            hadShakePreference = PlayerPrefs.HasKey(ShakePreferenceMath.ShakeKey);
            hadReducedPreference = PlayerPrefs.HasKey(ShakePreferenceMath.ReducedKey);
            oldShakePreference = PlayerPrefs.GetFloat(ShakePreferenceMath.ShakeKey, 1f);
            oldReducedPreference = PlayerPrefs.GetInt(ShakePreferenceMath.ReducedKey, 0);
            tuning = ScriptableObject.CreateInstance<CameraTuning>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (playerObject != null) Object.Destroy(playerObject);
            if (targetObject != null) Object.Destroy(targetObject);
            if (shakeObject != null) Object.Destroy(shakeObject);
            if (tuning != null) Object.Destroy(tuning);
            RestorePreference(ShakePreferenceMath.ShakeKey, hadShakePreference, oldShakePreference);
            if (hadReducedPreference) PlayerPrefs.SetInt(ShakePreferenceMath.ReducedKey, oldReducedPreference);
            else PlayerPrefs.DeleteKey(ShakePreferenceMath.ReducedKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReversingRunDirectionMovesCameraTargetSmoothly()
        {
            playerObject = new GameObject("Player");
            var body = playerObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            playerObject.AddComponent<BoxCollider2D>();
            targetObject = new GameObject("CameraTarget");
            var target = targetObject.AddComponent<CameraFollowTarget>();
            target.Configure(playerObject.transform, body, null, tuning);

            body.linearVelocity = Vector2.right * 8f;
            float runStart = Time.time;
            yield return new WaitForSeconds(0.25f);
            float runElapsed = Time.time - runStart;
            float expectedLookAhead = CameraRigMath.LookAheadDistance(body.linearVelocity.x,
                tuning.LookAheadFullSpeed, tuning.LookAheadDistance) *
                (1f - Mathf.Exp(-tuning.LookAheadResponse * runElapsed));
            float expectedRun = SnapMath.Snap(playerObject.transform.position.x + expectedLookAhead,
                1f / tuning.PixelsPerUnit);
            float beforeTurn = target.transform.position.x;
            Debug.Log($"Camera probe run elapsed={runElapsed:F4}s frameDt={Time.deltaTime:F5}s velocity={body.linearVelocity.x:F2} playerX={playerObject.transform.position.x:F3} expectedLookAhead={expectedLookAhead:F3} expectedTargetX={expectedRun:F3} actualTargetX={beforeTurn:F3} threshold=0.250");
            Assert.That(runElapsed, Is.GreaterThanOrEqualTo(0.2f));
            Assert.That(expectedRun, Is.GreaterThan(0.25f));
            Assert.That(beforeTurn, Is.GreaterThan(0.25f));

            body.linearVelocity = Vector2.left * 8f;
            yield return null;
            float firstTurnFrame = target.transform.position.x;
            Debug.Log($"Camera probe turn firstFrame dt={Time.deltaTime:F5}s velocity={body.linearVelocity.x:F2} targetX={firstTurnFrame:F3} priorX={beforeTurn:F3}");
            Assert.That(firstTurnFrame, Is.GreaterThan(0f));
            Assert.That(Mathf.Abs(firstTurnFrame - beforeTurn), Is.LessThan(beforeTurn));

            float turnStart = Time.time;
            yield return new WaitForSeconds(0.12f);
            float turnElapsed = Time.time - turnStart;
            float afterTurn = target.transform.position.x;
            Debug.Log($"Camera probe turn elapsed={turnElapsed:F4}s frameDt={Time.deltaTime:F5}s velocity={body.linearVelocity.x:F2} targetX={afterTurn:F3} priorX={beforeTurn:F3}");
            Assert.That(afterTurn, Is.LessThan(beforeTurn));
            Assert.That(afterTurn, Is.GreaterThan(-beforeTurn));
        }

        [Test]
        public void ReducedEffectsPreferenceMakesShakeAmplitudeZero()
        {
            PlayerPrefs.SetFloat(ShakePreferenceMath.ShakeKey, 1f);
            PlayerPrefs.SetInt(ShakePreferenceMath.ReducedKey, 1);
            float amplitude = ShakePreferenceMath.Amplitude(1f, tuning.ShakeExponent,
                PlayerPrefs.GetFloat(ShakePreferenceMath.ShakeKey, 1f),
                PlayerPrefs.GetInt(ShakePreferenceMath.ReducedKey, 0) == 1);

            Assert.That(amplitude, Is.Zero);
        }

        [Test]
        public void ProjectCameraTuningCapsShakeAtQuarterUnitAndOnePointFiveDegrees()
        {
            CameraTuning projectTuning = AssetDatabase.LoadAssetAtPath<CameraTuning>(
                "Assets/_Project/Data/Tuning/CameraTuning.asset");
            Assert.That(projectTuning, Is.Not.Null);
            Assert.That(projectTuning.MaxShakeOffset, Is.EqualTo(.25f).Within(.0001f));
            Assert.That(projectTuning.MaxShakeAngle, Is.EqualTo(1.5f).Within(.0001f));
        }

        static void RestorePreference(string key, bool existed, float value)
        {
            if (existed) PlayerPrefs.SetFloat(key, value);
            else PlayerPrefs.DeleteKey(key);
        }
    }
}
