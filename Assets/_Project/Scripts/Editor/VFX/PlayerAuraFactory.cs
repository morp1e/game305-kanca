using Game.Combat;
using Game.Dialogue;
using Game.Player;
using Game.VFX.PlayerAura;
using Game.Visual;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.VFX
{
    /// <summary>Oyuncu prefab'larına Nero temalı aura bileşenini ve renderer'ını bağlar.</summary>
    public static class PlayerAuraFactory
    {
        const string TuningPath = "Assets/_Project/Data/Tuning/PlayerAuraTuning.asset";
        const string MaterialPath = "Assets/_Project/Art/VFX/Aura/Mat_PlayerAura.mat";
        static readonly string[] PlayerPaths =
        {
            "Assets/_Project/Prefabs/Player.prefab",
            "Assets/_Project/Prefabs/PlayerRig.prefab"
        };

        [MenuItem("Tools/Necrosword/Content/Oyuncu Aurasini Kur")]
        public static void Build()
        {
            EnsureFolder("Assets/_Project/Art/VFX/Aura");
            EnsureFolder("Assets/_Project/Data/Tuning");
            PlayerAuraTuning tuning = AssetDatabase.LoadAssetAtPath<PlayerAuraTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<PlayerAuraTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            Shader shader = Shader.Find("Kanca/PlayerAura");
            if (shader == null) Debug.LogError("[PlayerAuraFactory] Kanca/PlayerAura shader bulunamadı.");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null && shader != null)
            {
                material = new Material(shader) { name = "Mat_PlayerAura" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            foreach (string path in PlayerPaths) BindPlayer(path, tuning, material);
            AssetDatabase.SaveAssets();
        }

        static void BindPlayer(string path, PlayerAuraTuning tuning, Material material)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;
            try
            {
                PlayerMotor motor = root.GetComponentInChildren<PlayerMotor>(true);
                SpriteAnimPlayer anim = root.GetComponentInChildren<SpriteAnimPlayer>(true);
                if (motor == null || anim == null)
                {
                    Debug.LogWarning($"[PlayerAuraFactory] Oyuncu motoru veya animasyonu bulunamadı: {path}");
                    return;
                }
                SpriteRenderer source = anim.GetComponent<SpriteRenderer>();
                if (source == null) return;
                Transform auraTransform = source.transform.Find("PlayerAuraRenderer");
                GameObject auraObject = auraTransform != null ? auraTransform.gameObject : new GameObject("PlayerAuraRenderer");
                if (auraTransform == null) auraObject.transform.SetParent(source.transform, false);
                auraObject.transform.localPosition = Vector3.zero;
                auraObject.transform.localRotation = Quaternion.identity;
                SpriteRenderer aura = auraObject.GetComponent<SpriteRenderer>();
                if (aura == null) aura = auraObject.AddComponent<SpriteRenderer>();
                aura.sortingLayerID = source.sortingLayerID;
                aura.sortingOrder = source.sortingOrder - 1;
                aura.sprite = source.sprite;
                aura.flipX = source.flipX;
                aura.flipY = source.flipY;
                aura.sharedMaterial = material;
                PlayerAura effect = motor.GetComponent<PlayerAura>();
                if (effect == null) effect = motor.gameObject.AddComponent<PlayerAura>();
                effect.Configure(source, aura, tuning, motor.GetComponent<LaunchStrikeWindow>(),
                    motor.GetComponent<SwordVoice>(), motor.GetComponent<PlayerHealth>(), material);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
