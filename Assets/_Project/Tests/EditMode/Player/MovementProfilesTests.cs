using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class MovementProfilesTests
    {
        const string BasePath = "Assets/_Project/Data/Tuning/PlayerMovementTuning.asset";
        const string Folder = "Assets/_Project/Data/Tuning/MovementProfiles/";
        static readonly string[] PlayerPrefabPaths =
        {
            "Assets/_Project/Prefabs/Player.prefab",
            "Assets/_Project/Prefabs/PlayerRig.prefab"
        };
        static readonly string[] Paths = { "Secilen", "Agir", "Orta", "CelesteOrani", "Mevcut" };

        [Test]
        public void AssetsSurviveSerializationAndSelectedMatchesBaseFieldByField()
        {
            AssetDatabase.SaveAssets();
            var baseline = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(BasePath);
            Assert.That(baseline, Is.Not.Null);
            for (int i = 0; i < Paths.Length; i++)
            {
                string path = Folder + Paths[i] + ".asset";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var profile = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(path);
                Assert.That(profile, Is.Not.Null, path);
                if (i == 0) AssertSerializedFieldsEqual(profile, baseline);
            }
        }

        [Test]
        public void BothPlayerPrefabsBindTheFiveMovementProfiles()
        {
            for (int prefabIndex = 0; prefabIndex < PlayerPrefabPaths.Length; prefabIndex++)
            {
                string path = PlayerPrefabPaths[prefabIndex];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path);
                MovementProfileSwitcher switcher = prefab.GetComponentInChildren<MovementProfileSwitcher>(true);
                Assert.That(switcher, Is.Not.Null, path);
                Assert.That(switcher.Profiles, Has.Length.EqualTo(Paths.Length), path);
                PlayerMovementTuning selectedDefault = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(
                    Folder + Paths[0] + ".asset");
                Assert.That(switcher.DefaultProfile, Is.SameAs(selectedDefault), path + " default profile asset");
                for (int profileIndex = 0; profileIndex < Paths.Length; profileIndex++)
                {
                    PlayerMovementTuning expected = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(
                        Folder + Paths[profileIndex] + ".asset");
                    Assert.That(switcher.Profiles[profileIndex], Is.EqualTo(expected),
                        path + " profile " + Paths[profileIndex]);
                }
            }
        }

        [Test]
        public void BothPlayerPrefabsUseVersionSevenColliderAndKeepFeetAligned()
        {
            foreach (string path in PlayerPrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                CapsuleCollider2D collider = prefab.GetComponentInChildren<CapsuleCollider2D>(true);
                Assert.That(collider, Is.Not.Null, path);
                Assert.That(collider.direction, Is.EqualTo(CapsuleDirection2D.Vertical), path);
                Assert.That(collider.size, Is.EqualTo(new Vector2(0.8f, 1.9f)), path);
                Assert.That(collider.offset, Is.EqualTo(Vector2.zero), path);
            }
        }

        [TestCase(false, false, false, false)]
        [TestCase(false, true, false, false)]
        [TestCase(false, true, true, true)]
        [TestCase(true, false, false, true)]
        public void SwitcherBuildPolicyKeepsEditorAndDevelopmentOnly(bool isEditor, bool isDebugBuild,
            bool isDevelopmentBuild, bool expected)
        {
            Assert.That(MovementProfileSwitcher.IsEnabledForBuild(isEditor, isDebugBuild, isDevelopmentBuild),
                Is.EqualTo(expected));
        }

        [Test]
        public void ReleaseStartupUsesSelectedProfileAssetInsteadOfSavedChoice()
        {
            var selected = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + "Secilen.asset");
            var heavy = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + "Agir.asset");
            var profiles = new[] { heavy, selected };

            int releaseIndex = MovementProfileSwitcher.ResolveStartupProfileIndex(profiles, selected,
                savedIndex: 0, allowSavedSelection: false);
            int developmentIndex = MovementProfileSwitcher.ResolveStartupProfileIndex(profiles, selected,
                savedIndex: 0, allowSavedSelection: true);

            Assert.That(profiles[releaseIndex], Is.SameAs(selected));
            Assert.That(profiles[developmentIndex], Is.SameAs(heavy));
        }

        [Test]
        public void SelectedMovementMatchesChosenRunSpeedAndJumpTargets()
        {
            const float dt = 0.02f;
            var selected = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + Paths[0] + ".asset");
            Assert.That(selected.MaxRunSpeed, Is.EqualTo(13.75f).Within(0.0001f));
            for (int i = 0; i < Paths.Length; i++)
            {
                PlayerMovementTuning p = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + Paths[i] + ".asset");
                float height = JumpPreviewMath.SimulateHeight(p.JumpSpeed, p.Gravity, p.HalfGravThreshold,
                    p.MaxFallSpeed, p.VarJumpTime, p.CoyoteTime, p.JumpBufferTime, dt, true, p.FallGravityMult);
                float apex = JumpPreviewMath.SimulateTimeToApex(p.JumpSpeed, p.Gravity, p.HalfGravThreshold,
                    p.MaxFallSpeed, p.VarJumpTime, p.CoyoteTime, p.JumpBufferTime, dt, p.FallGravityMult);
                float airtime = JumpPreviewMath.SimulateAirTime(p.JumpSpeed, p.Gravity, p.HalfGravThreshold,
                    p.MaxFallSpeed, p.VarJumpTime, p.CoyoteTime, p.JumpBufferTime, dt, true, p.FallGravityMult);
                float reach = JumpPreviewMath.SimulateHorizontalReach(p, dt, true);
                if (i == 0)
                {
                    Assert.That(height, Is.EqualTo(4.4f).Within(4.4f * 0.02f), Paths[i] + " height");
                    Assert.That(apex, Is.EqualTo(0.38f).Within(0.02f), Paths[i] + " apex time");
                    Assert.That(airtime, Is.EqualTo(0.64f).Within(0.03f), Paths[i] + " airtime");
                }
                TestContext.WriteLine($"{Paths[i]} run={p.MaxRunSpeed:F3}u/s ({p.MaxRunSpeed / 2.5f:F3}C/s) height={height:F3}u apex={apex:F3}s airtime={airtime:F3}s reach={reach:F3} tiles maxFall={p.MaxFallSpeed:F3}u/s fastFall={p.FastMaxFallSpeed:F3}u/s");
            }
        }

        [Test]
        public void SelectedProfileScalesCurrentFieldsAndPreservesUnscaledFields()
        {
            var current = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + Paths[4] + ".asset");
            var selected = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + Paths[0] + ".asset");
            const float ratio = 11f / 9f;
            string[] scaled = { "maxRunSpeed", "runAccel", "runReduce", "overSpeedDecel", "jumpHBoost", "gravity",
                "maxFallSpeed", "fastMaxFallSpeed", "fastMaxAccel", "halfGravThreshold", "jumpSpeed", "wallJumpHSpeed",
                "wallSlideStartMax", "wallJumpCheckDist", "launchJumpBonus" };
            var baseSerialized = new SerializedObject(current);
            var scaledSerialized = new SerializedObject(selected);
            foreach (string field in scaled)
                Assert.That(scaledSerialized.FindProperty(field).floatValue,
                    Is.EqualTo(baseSerialized.FindProperty(field).floatValue * ratio).Within(0.0001f), field);
            string[] times = { "varJumpTime", "coyoteTime", "jumpBufferTime", "wallSlideTime", "wallJumpForceTime",
                "ceilingVarJumpGrace", "wallSpeedRetentionTime", "airMult", "groundCheckDistance", "cornerCorrectionPx",
                "fallGravityMult" };
            foreach (string field in times)
                Assert.That(scaledSerialized.FindProperty(field).floatValue,
                    Is.EqualTo(baseSerialized.FindProperty(field).floatValue).Within(0.0001f), field);
        }

        [Test]
        public void CelesteProfileStillScalesCurrentProfileByFiveThirds()
        {
            var current = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + Paths[4] + ".asset");
            var celeste = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + Paths[3] + ".asset");
            const float ratio = 5f / 3f;
            string[] scaled = { "maxRunSpeed", "runAccel", "runReduce", "overSpeedDecel", "jumpHBoost", "gravity",
                "maxFallSpeed", "fastMaxFallSpeed", "fastMaxAccel", "halfGravThreshold", "jumpSpeed", "wallJumpHSpeed",
                "wallSlideStartMax", "wallJumpCheckDist", "launchJumpBonus" };
            var source = new SerializedObject(current);
            var result = new SerializedObject(celeste);
            foreach (string field in scaled)
                Assert.That(result.FindProperty(field).floatValue,
                    Is.EqualTo(source.FindProperty(field).floatValue * ratio).Within(0.0001f), field);
        }

        [Test]
        public void NeutralFallMultiplierPreservesExistingJumpSimulation()
        {
            var p0 = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(Folder + Paths[4] + ".asset");
            float oldValue = JumpPreviewMath.SimulateHeight(p0.JumpSpeed, p0.Gravity, p0.HalfGravThreshold,
                p0.MaxFallSpeed, p0.VarJumpTime, p0.CoyoteTime, p0.JumpBufferTime, 0.02f, true);
            float neutral = JumpPreviewMath.SimulateHeight(p0.JumpSpeed, p0.Gravity, p0.HalfGravThreshold,
                p0.MaxFallSpeed, p0.VarJumpTime, p0.CoyoteTime, p0.JumpBufferTime, 0.02f, true, 1f);
            Assert.That(p0.FallGravityMult, Is.EqualTo(1f));
            Assert.That(neutral, Is.EqualTo(oldValue));
        }

        static void AssertSerializedFieldsEqual(Object expected, Object actual)
        {
            var a = new SerializedObject(expected).GetIterator();
            var b = new SerializedObject(actual).GetIterator();
            bool enter = true;
            while (a.Next(enter) && b.Next(enter))
            {
                enter = false;
                if (a.propertyPath == "m_Script" || a.propertyPath == "m_Name" || a.propertyPath == "m_ObjectHideFlags") continue;
                Assert.That(a.propertyPath, Is.EqualTo(b.propertyPath));
                switch (a.propertyType)
                {
                    case SerializedPropertyType.Float: Assert.That(b.floatValue, Is.EqualTo(a.floatValue), a.propertyPath); break;
                    case SerializedPropertyType.Boolean: Assert.That(b.boolValue, Is.EqualTo(a.boolValue), a.propertyPath); break;
                    case SerializedPropertyType.Integer: Assert.That(b.intValue, Is.EqualTo(a.intValue), a.propertyPath); break;
                    case SerializedPropertyType.String: Assert.That(b.stringValue, Is.EqualTo(a.stringValue), a.propertyPath); break;
                    case SerializedPropertyType.ObjectReference: Assert.That(b.objectReferenceValue, Is.EqualTo(a.objectReferenceValue), a.propertyPath); break;
                }
            }
        }
    }
}
