#if UNITY_EDITOR
using System.IO;
using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Player
{
    /// <summary>Dört profil asset'ini üretir ve profilleri Player prefabına bağlar.</summary>
    public static class MovementProfilesFactory
    {
        const string ProfileFolder = "Assets/_Project/Data/Tuning/MovementProfiles";
        const string SourcePath = "Assets/_Project/Data/Tuning/PlayerMovementTuning.asset";
        const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        const string PlayerRigPrefabPath = "Assets/_Project/Prefabs/PlayerRig.prefab";
        const float CelesteScale = 5f / 3f;

        [MenuItem("Tools/Kanca/Hareket Profillerini Kur")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(ProfileFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Data/Tuning", "MovementProfiles");
            PlayerMovementTuning source = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(SourcePath);
            if (source == null) throw new FileNotFoundException("PlayerMovementTuning bulunamadı", SourcePath);

            var profiles = new PlayerMovementTuning[4];
            AssetDatabase.DeleteAsset(ProfileFolder + "/Ağır.asset");
            string[] names = { "Mevcut", "Agir", "Orta", "CelesteOrani" };
            for (int i = 0; i < profiles.Length; i++)
            {
                string path = ProfileFolder + "/" + names[i] + ".asset";
                profiles[i] = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(path);
                if (profiles[i] == null)
                {
                    profiles[i] = ScriptableObject.CreateInstance<PlayerMovementTuning>();
                    AssetDatabase.CreateAsset(profiles[i], path);
                }
                EditorUtility.CopySerialized(source, profiles[i]);
            }

            ConfigureHeavy(profiles[1]);
            ConfigureMedium(profiles[2]);
            ConfigureCeleste(profiles[3]);
            foreach (PlayerMovementTuning profile in profiles) EditorUtility.SetDirty(profile);
            BindPlayerPrefab(PlayerPrefabPath, profiles);
            BindPlayerPrefab(PlayerRigPrefabPath, profiles);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MovementProfilesFactory] Dört profil üretildi ve Player ile PlayerRig prefablarına bağlandı.");
        }

        static void ConfigureHeavy(PlayerMovementTuning tuning)
        {
            Set(tuning, ("maxRunSpeed", 6.25f), ("runAccel", 125f * 6.25f / 11.25f),
                ("runReduce", 50f * 6.25f / 11.25f), ("jumpSpeed", 8.06f), ("gravity", 36.7f),
                ("halfGravThreshold", 0f), ("varJumpTime", 0.2f), ("fallGravityMult", 1.15f),
                ("maxFallSpeed", 15f), ("fastMaxFallSpeed", 22.5f), ("fastMaxAccel", 28.125f),
                ("coyoteTime", 0.1f), ("jumpBufferTime", 0.1f));
        }

        static void ConfigureMedium(PlayerMovementTuning tuning)
        {
            Set(tuning, ("maxRunSpeed", 8.75f), ("runAccel", 125f * 8.75f / 11.25f),
                ("runReduce", 50f * 8.75f / 11.25f), ("jumpSpeed", 13f), ("gravity", 60f),
                ("halfGravThreshold", 0f), ("varJumpTime", 0.14f), ("fallGravityMult", 1.3f),
                ("maxFallSpeed", 25f), ("fastMaxFallSpeed", 37.5f), ("fastMaxAccel", 46.875f),
                ("coyoteTime", 0.1f), ("jumpBufferTime", 0.12f));
        }

        static void ConfigureCeleste(PlayerMovementTuning tuning)
        {
            SetScaled(tuning, ("maxRunSpeed", 1f), ("runAccel", 1f), ("runReduce", 1f),
                ("overSpeedDecel", 1f), ("jumpHBoost", 1f), ("gravity", 1f),
                ("maxFallSpeed", 1f), ("halfGravThreshold", 1f), ("jumpSpeed", 1f),
                ("launchJumpBonus", 1f), ("fastMaxFallSpeed", 1f), ("fastMaxAccel", 1f),
                ("wallSlideStartMax", 1f), ("wallJumpHSpeed", 1f), ("wallJumpCheckDist", 1f));
        }

        static void SetScaled(PlayerMovementTuning tuning, params (string name, float scale)[] fields)
        {
            var serialized = new SerializedObject(tuning);
            foreach (var field in fields)
            {
                SerializedProperty property = serialized.FindProperty(field.name);
                property.floatValue *= CelesteScale * field.scale;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Set(PlayerMovementTuning tuning, params (string name, float value)[] fields)
        {
            var serialized = new SerializedObject(tuning);
            foreach (var field in fields) serialized.FindProperty(field.name).floatValue = field.value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BindPlayerPrefab(string prefabPath, PlayerMovementTuning[] profiles)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) throw new FileNotFoundException("Oyuncu prefabı bulunamadı", prefabPath);
            try
            {
                PlayerMotor motor = root.GetComponentInChildren<PlayerMotor>(true);
                if (motor == null)
                    throw new System.InvalidOperationException("Oyuncu prefabında PlayerMotor yok: " + prefabPath);
                GameObject player = motor.gameObject;
                MovementProfileSwitcher switcher = player.GetComponent<MovementProfileSwitcher>();
                if (switcher == null) switcher = player.AddComponent<MovementProfileSwitcher>();
                var serialized = new SerializedObject(switcher);
                serialized.FindProperty("profiles").arraySize = profiles.Length;
                for (int i = 0; i < profiles.Length; i++)
                    serialized.FindProperty("profiles").GetArrayElementAtIndex(i).objectReferenceValue = profiles[i];
                serialized.FindProperty("profileNames").arraySize = 4;
                string[] labels = { "Mevcut", "Ağır", "Orta", "Celeste oranı" };
                for (int i = 0; i < labels.Length; i++)
                    serialized.FindProperty("profileNames").GetArrayElementAtIndex(i).stringValue = labels[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
#endif
