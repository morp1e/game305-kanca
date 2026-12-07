using Game.Feedback;
using Game.Hook;
using Game.VFX;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.VFX
{
    /// <summary>Applies presentation tuning through Unity's serialized asset and prefab APIs.</summary>
    public static class VfxPolishSetup
    {
        [MenuItem("Tools/Necrosword/Content/VFX Sunum Ayarlarini Uygula")]
        public static void Apply()
        {
            ConfigureFeelTuning();
            ConfigureAimTuning();
            ConfigurePlayerPrefab("Assets/_Project/Prefabs/Player.prefab");
            ConfigurePlayerPrefab("Assets/_Project/Prefabs/PlayerRig.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("[VfxPolishSetup] B12/B21/B22/B13 tuning ve prefab görselleri güncellendi.");
        }

        static void ConfigureFeelTuning()
        {
            var asset = AssetDatabase.LoadAssetAtPath<FeelVfxTuning>("Assets/_Project/Data/Tuning/FeelVfxTuning.asset");
            if (asset == null) return;
            asset.damageFlashColor = Color.white;
            asset.damageFlashSeconds = 0.04f;
            asset.damageParticleCount = 5;
            asset.damageParticleColor = new Color(1f, 0.78f, 0.72f, 1f);
            asset.damageParticleLifetime = 0.22f;
            asset.damageParticleSpeed = 1.4f;
            asset.hitParticleCount = 5;
            asset.metalHitColor = new Color(1f, 0.9f, 0.58f, 1f);
            asset.fleshHitColor = new Color(0.48f, 0.12f, 0.31f, 1f);
            asset.hitParticleLifetime = 0.18f;
            asset.hitParticleSpeed = 1.8f;
            asset.deathDimAlpha = 0.22f;
            asset.deathDimDuration = 0.55f;
            EditorUtility.SetDirty(asset);
        }

        static void ConfigureAimTuning()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HookAimTuning>("Assets/_Project/Resources/HookAimTuning.asset");
            if (asset == null) return;
            asset.rangeEndMarkerSize = 0.35f;
            EditorUtility.SetDirty(asset);
        }

        static void ConfigurePlayerPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;
            try
            {
                foreach (HookFeedback feedback in root.GetComponentsInChildren<HookFeedback>(true))
                {
                    var serialized = new SerializedObject(feedback);
                    SerializedProperty tuning = serialized.FindProperty("tuning");
                    SetColor(tuning, "lineColor", new Color(0.9f, 0.96f, 1f, 1f));
                    SetColor(tuning, "lineOutlineColor", new Color(0.035f, 0.025f, 0.07f, 1f));
                    SetInt(tuning, "textureWidth", 4);
                    SetInt(tuning, "dashLength", 2);
                    SetInt(tuning, "dotLength", 2);
                    SetFloat(tuning, "lineWidth", 2f / 16f);
                    SetFloat(tuning, "lineEndWidthMultiplier", 0.5f);
                    SetFloat(tuning, "aimAlpha", 0.8f);
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(feedback);
                }

                foreach (GrappleChainVisual chain in root.GetComponentsInChildren<GrappleChainVisual>(true))
                {
                    var serialized = new SerializedObject(chain);
                    serialized.FindProperty("width").floatValue = 8f / 16f;
                    serialized.FindProperty("tint").colorValue = new Color(0.92f, 0.96f, 1f, 1f);
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(chain);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void SetColor(SerializedProperty parent, string name, Color value)
        {
            if (parent == null) return;
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null) property.colorValue = value;
        }
        static void SetInt(SerializedProperty parent, string name, int value)
        {
            if (parent == null) return;
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null) property.intValue = value;
        }
        static void SetFloat(SerializedProperty parent, string name, float value)
        {
            if (parent == null) return;
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property != null) property.floatValue = value;
        }
    }
}
