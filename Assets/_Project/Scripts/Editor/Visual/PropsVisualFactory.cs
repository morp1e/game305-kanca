using System;
using Game.Combat;
using Game.Feedback;
using Game.Hook;
using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Visual
{
    /// <summary>Props pixel görsellerini oyuncu prefab'ına bağlar.</summary>
    public static class PropsVisualFactory
    {
        const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        const string PlayerRigPrefabPath = "Assets/_Project/Prefabs/PlayerRig.prefab";
        const string HookHeadPath = "Assets/_Project/Art/Props/Hook/hook_head.png";
        const string ChainPath = "Assets/_Project/Art/Props/Hook/chain_link.png";
        const string DustPath = "Assets/_Project/Art/Props/Hook/impact_dust.png";
        const string SwordPath = "Assets/_Project/Art/Props/Sword/nero_sword.png";
        const string SlashPath = "Assets/_Project/Art/Props/Sword/slash_arc.png";

        [MenuItem("Tools/Necrosword/Content/Kanca ve Kılıç Görsellerini Bağla")]
        public static void Build()
        {
            ImportProps();
            foreach (string prefabPath in new[] { PlayerPrefabPath, PlayerRigPrefabPath })
            {
                GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    ConfigurePlayer(prefab);
                    PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefab);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ConfigurePlayer(GameObject player)
        {
            Sprite hookHead = LoadSprite(HookHeadPath, "hook_head");
            Sprite chainLink = LoadSprite(ChainPath, "chain_link");
            Sprite[] dustFrames = LoadFrames(DustPath, 3);
            Sprite swordSprite = LoadSprite(SwordPath, "nero_sword");
            Sprite[] slashFrames = LoadFrames(SlashPath, 3);

            GrappleHook hook = player.GetComponent<GrappleHook>();
            if (hook == null) hook = player.GetComponentInChildren<GrappleHook>(true);
            Transform hookVisual = GetAssignedTransform(hook, "hookVisual");
            if (hookVisual == null) throw new InvalidOperationException("Oyuncu prefab'ında hookVisual eksik.");
            SpriteRenderer hookRenderer = hookVisual.GetComponentInChildren<SpriteRenderer>();
            if (hookRenderer == null) hookRenderer = hookVisual.gameObject.AddComponent<SpriteRenderer>();
            hookRenderer.sprite = hookHead;
            hookVisual.localScale = Vector3.one;

            GrappleChainVisual chain = player.GetComponent<GrappleChainVisual>();
            if (chain == null) chain = player.GetComponentInChildren<GrappleChainVisual>(true);
            if (chain == null) throw new InvalidOperationException("Oyuncu prefab'ında GrappleChainVisual eksik.");
            var chainSerialized = new SerializedObject(chain);
            chainSerialized.FindProperty("hook").objectReferenceValue = hook;
            chainSerialized.FindProperty("endAnchor").objectReferenceValue = hookVisual;
            chainSerialized.FindProperty("linkSprite").objectReferenceValue = chainLink;
            chainSerialized.ApplyModifiedPropertiesWithoutUndo();
            chain.EnsureRenderer();

            HookImpactDustVisual dust = player.GetComponentInChildren<HookImpactDustVisual>();
            if (dust == null)
            {
                var dustObject = new GameObject("HookImpactDust");
                dustObject.transform.SetParent(player.transform, false);
                var dustRenderer = dustObject.AddComponent<SpriteRenderer>();
                dust = dustObject.AddComponent<HookImpactDustVisual>();
                dustRenderer.enabled = false;
            }
            SpriteRenderer impactDustRenderer = dust.GetComponent<SpriteRenderer>();
            if (impactDustRenderer != null) impactDustRenderer.sortingOrder = -2;
            var dustVisual = new SerializedObject(dust);
            dustVisual.FindProperty("hook").objectReferenceValue = hook;
            dustVisual.FindProperty("spriteRenderer").objectReferenceValue = dust.GetComponent<SpriteRenderer>();
            var dustArray = dustVisual.FindProperty("frames");
            AssignFrames(dustArray, dustFrames);
            dustVisual.ApplyModifiedPropertiesWithoutUndo();

            SwordVisual swordVisual = player.GetComponentInChildren<SwordVisual>();
            PlayerArmRig armRig = player.GetComponent<PlayerArmRig>();
            if (armRig == null) armRig = player.GetComponentInChildren<PlayerArmRig>(true);
            Transform swordArm = GetAssignedTransform(armRig, "swordArmPivot");
            Transform handTip = swordArm != null ? swordArm.Find("HandTip") : null;
            if (swordVisual == null || handTip == null)
                throw new InvalidOperationException("SwordVisual veya SwordArmPivot/HandTip eksik.");

            SpriteRenderer bladeRenderer = handTip.GetComponent<SpriteRenderer>();
            if (bladeRenderer == null) bladeRenderer = handTip.gameObject.AddComponent<SpriteRenderer>();
            bladeRenderer.sprite = swordSprite;
            SwordTuning tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>("Assets/_Project/Data/Tuning/SwordTuning.asset");
            if (tuning != null && tuning.bladeVisualScale <= 0f)
            {
                tuning.bladeVisualScale = 0.46666667f;
                EditorUtility.SetDirty(tuning);
            }
            float bladeScale = tuning != null ? Mathf.Max(0f, tuning.bladeVisualScale) : 0.46666667f;
            bladeRenderer.transform.localScale = Vector3.one * bladeScale;
            bladeRenderer.enabled = true;
            if (tuning != null)
            {
                tuning.bladeSprite = swordSprite;
                EditorUtility.SetDirty(tuning);
            }

            for (int i = 0; i < 3; i++) swordVisual.SetStepSprites(i, slashFrames);
            var swordSerialized = new SerializedObject(swordVisual);
            swordSerialized.FindProperty("bladeSpriteRenderer").objectReferenceValue = bladeRenderer;
            swordSerialized.FindProperty("bladeSprite").objectReferenceValue = swordSprite;
            swordSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ImportProps()
        {
            string[] paths = { HookHeadPath, ChainPath, DustPath, SwordPath, SlashPath };
            foreach (string path in paths)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(SwordPath) is TextureImporter swordImporter && !swordImporter.isReadable)
            {
                swordImporter.isReadable = true;
                swordImporter.SaveAndReimport();
            }
        }

        static Transform GetAssignedTransform(UnityEngine.Object target, string propertyName)
        {
            if (target == null) return null;
            return new SerializedObject(target).FindProperty(propertyName).objectReferenceValue as Transform;
        }

        static Sprite LoadSprite(string path, string name)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite && (sprite.name == name || sprite.name.StartsWith(name + "_", StringComparison.Ordinal)))
                    return sprite;
            throw new InvalidOperationException($"{path} içinde '{name}' sprite'ı bulunamadı.");
        }

        static Sprite[] LoadFrames(string path, int count)
        {
            var available = new System.Collections.Generic.List<Sprite>();
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite) available.Add(sprite);
            available.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
            if (available.Count < count)
                throw new InvalidOperationException($"{path} içinde {count} kare bekleniyordu, {available.Count} bulundu.");
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++) frames[i] = available[i];
            return frames;
        }

        static void AssignFrames(SerializedProperty property, Sprite[] frames)
        {
            property.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        }
    }
}
