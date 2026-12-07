#if UNITY_EDITOR
using System.IO;
using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Player
{
    /// <summary>Hareket profillerini üretir ve profilleri Player prefablarına bağlar.</summary>
    public static class MovementProfilesFactory
    {
        const string ProfileFolder = "Assets/_Project/Data/Tuning/MovementProfiles";
        const string SourcePath = "Assets/_Project/Data/Tuning/PlayerMovementTuning.asset";
        const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        const string PlayerRigPrefabPath = "Assets/_Project/Prefabs/PlayerRig.prefab";
        const float CelesteScale = 5f / 3f;
        const float SelectedScale = 11f / 9f;

        [MenuItem("Tools/Necrosword/Tuning/Hareket Profillerini Kur")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(ProfileFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Data/Tuning", "MovementProfiles");
            PlayerMovementTuning source = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(SourcePath);
            if (source == null) throw new FileNotFoundException("PlayerMovementTuning bulunamadı", SourcePath);

            var profiles = new PlayerMovementTuning[5];
            var existed = new bool[profiles.Length];
            string[] names = { "Secilen", "Agir", "Orta", "CelesteOrani", "Mevcut" };
            for (int i = 0; i < profiles.Length; i++)
            {
                string path = ProfileFolder + "/" + names[i] + ".asset";
                profiles[i] = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(path);
                existed[i] = profiles[i] != null;
                if (profiles[i] == null)
                {
                    profiles[i] = ScriptableObject.CreateInstance<PlayerMovementTuning>();
                    AssetDatabase.CreateAsset(profiles[i], path);
                }
            }

            // Mevcut ilk kez üretildiğinde eski taban ayarlarını tutar, sonraki çalıştırmalarda karşılaştırma için korunur.
            if (!existed[4]) EditorUtility.CopySerialized(source, profiles[4]);

            EditorUtility.CopySerialized(profiles[4], profiles[0]);
            SetScaled(profiles[0], ScaledFields(SelectedScale));
            ConfigureHeavy(profiles[1]);
            ConfigureMedium(profiles[2]);
            EditorUtility.CopySerialized(profiles[4], profiles[3]);
            ConfigureCeleste(profiles[3]);
            EditorUtility.CopySerialized(profiles[0], source);
            foreach (PlayerMovementTuning profile in profiles) EditorUtility.SetDirty(profile);
            EditorUtility.SetDirty(source);
            BindPlayerPrefab(PlayerPrefabPath, profiles);
            BindPlayerPrefab(PlayerRigPrefabPath, profiles);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MovementProfilesFactory] Beş profil üretildi, taban tuning Seçilen ile eşitlendi ve Player prefablarına bağlandı.");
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
            SetScaled(tuning, ScaledFields(CelesteScale));
        }

        static (string name, float scale)[] ScaledFields(float scale) => new[]
        {
            ("maxRunSpeed", scale), ("runAccel", scale), ("runReduce", scale),
            ("overSpeedDecel", scale), ("jumpHBoost", scale), ("gravity", scale),
            ("maxFallSpeed", scale), ("halfGravThreshold", scale), ("jumpSpeed", scale),
            ("launchJumpBonus", scale), ("fastMaxFallSpeed", scale), ("fastMaxAccel", scale),
            ("wallSlideStartMax", scale), ("wallJumpHSpeed", scale), ("wallJumpCheckDist", scale)
        };

        static void SetScaled(PlayerMovementTuning tuning, params (string name, float scale)[] fields)
        {
            var serialized = new SerializedObject(tuning);
            foreach (var field in fields)
            {
                SerializedProperty property = serialized.FindProperty(field.name);
                property.floatValue *= field.scale;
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
                serialized.FindProperty("defaultProfile").objectReferenceValue = profiles[0];
                for (int i = 0; i < profiles.Length; i++)
                    serialized.FindProperty("profiles").GetArrayElementAtIndex(i).objectReferenceValue = profiles[i];
                serialized.FindProperty("profileNames").arraySize = 5;
                string[] labels = { "Seçilen", "Ağır", "Orta", "Celeste oranı", "Mevcut" };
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
