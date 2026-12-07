using Game.Combat;
using UnityEditor;
using UnityEngine;
using System.Linq;

namespace Game.Editor.Combat
{
    public static class AttackDefinitionFactory
    {
        const string Root = "Assets/_Project/Data/Combat/Attacks";
        const string TuningPath = "Assets/_Project/Data/Tuning/SwordTuning.asset";
        [MenuItem("Tools/Necrosword/Content/Combat/Build All Player Combat Data")]
        public static void BuildAllPlayerCombatData()
        {
            BuildPlayerAttacks();
            BuildCombatHurtboxes();
        }

        [MenuItem("Tools/Necrosword/Content/Combat/Build Player Attack Definitions")]
        public static void BuildPlayerAttacks()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Combat"))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Combat");
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/_Project/Data/Combat", "Attacks");
            var side = new AttackDefinition[3];
            side[0] = Create("attack_1", "attack_1", new[] { 40, 40, 40, 70, 35, 40, 45, 50 }, 3, 1, 3, 5.5f, 0.25f, new Vector2(0f, 0.9f), 1f, new Vector2(1.8f, 1.3f), 0f, 40f, "Tek ileri kutu; HIT 4.");
            side[1] = Create("attack_2", "attack_2", new[] { 80, 80, 85, 95 }, 0, 1, 3, 5.5f, 0.25f, new Vector2(0f, 0.9f), 1f, new Vector2(1.8f, 1.3f), 0f, 40f, "Tek ileri kutu; HIT 1.");
            side[2] = Create("attack_3", "attack_3", new[] { 40, 40, 40, 40, 80, 70, 80, 90 }, 4, 2, 6, 11f, 0.55f, new Vector2(0f, 0.9f), 1.15f, new Vector2(2.2f, 1.6f), 0f, 40f, "Geniş bitiriş kutusu; HIT 5.");
            var directional = new AttackDefinition[3];
            directional[0] = Create("attack_up", "attack_1", new[] { 40, 40, 40, 70, 30, 35, 40, 45 }, 3, 1, 3, 6f, 0.35f, new Vector2(0.2f, 0.8f), 1.5f, new Vector2(1.4f, 1.6f), 90f, 30f, "Baş üstünde yukarı saldırı.", true);
            EditorUtility.SetDirty(directional[0]);
            directional[1] = Create("attack_pogo", "air_attack", new[] { 35, 40, 45, 40, 40, 45, 55 }, 3, 1, 3, 7f, 0f, Vector2.zero, 0.6f, new Vector2(1.2f, 1.2f), -90f, 30f, "Pogo isabeti sıçrama iptalini tetikler.", true);
            EditorUtility.SetDirty(directional[1]);
            directional[0].visualArcDegrees = 100f;
            directional[1].visualArcDegrees = 80f;
            directional[2] = Create("attack_air", "air_attack", new[] { 55, 55, 55, 40, 35, 40, 40 }, 3, 1, 3, 5.5f, 0.2f, new Vector2(0f, 0.8f), 1f, new Vector2(1.8f, 1.2f), 0f, 40f, "Havada yan saldırı.", true);
            directional[2].visualArcDegrees = 90f;
            var tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>(TuningPath);
            if (tuning == null) throw new System.InvalidOperationException("SwordTuning asset not found: " + TuningPath);
            side[0].visualArcDegrees = 90f;
            side[1].visualArcDegrees = 110f;
            side[2].visualArcDegrees = 145f;
            tuning.groundAttacks = side;
            tuning.directionalAttacks = directional;
            EditorUtility.SetDirty(tuning);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Necrosword/Content/Combat/Build Hurtboxes For Combat Prefabs")]
        public static void BuildCombatHurtboxes()
        {
            string[] paths = {
                "Assets/_Project/Prefabs/Enemies/Walker.prefab",
                "Assets/_Project/Prefabs/Enemies/Brute.prefab",
                "Assets/_Project/Prefabs/Bosses/ShieldedHeavy.prefab",
                "Assets/_Project/Prefabs/Bosses/ChainedWarden.prefab",
                "Assets/_Project/Prefabs/Player.prefab"
            };
            foreach (string path in paths)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try { EnsureHurtbox(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        static void EnsureHurtbox(GameObject root)
        {
            MonoBehaviour[] owners = root.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c is IDamageable).ToArray();
            foreach (MonoBehaviour owner in owners) EnsureOwnerHurtbox(root, owner);
        }

        static void EnsureOwnerHurtbox(GameObject root, MonoBehaviour owner)
        {
            if (root.GetComponentsInChildren<Hurtbox>(true).Any(h => h.Owner == owner)) return;
            Collider2D source = owner.GetComponents<Collider2D>().FirstOrDefault(c => !c.isTrigger && !(c is PolygonCollider2D));
            if (source == null)
                source = owner.GetComponentsInChildren<Collider2D>(true).Where(c => !c.isTrigger && !(c is PolygonCollider2D))
                    .OrderBy(c => Vector3.Distance(owner.transform.position, c.transform.position)).FirstOrDefault();
            if (source == null)
            {
                Debug.LogWarning("Skipping prefab without damage owner or supported body collider: " + root.name);
                return;
            }
            var child = new GameObject("Hurtbox");
            child.layer = source.gameObject.layer;
            child.transform.SetParent(source.transform, false);
            child.transform.localPosition = (Vector3)source.offset;
            Collider2D hurtCollider;
            if (source is BoxCollider2D box)
            {
                var copy = child.AddComponent<BoxCollider2D>(); copy.size = box.size; copy.edgeRadius = box.edgeRadius; hurtCollider = copy;
            }
            else if (source is CapsuleCollider2D capsule)
            {
                var copy = child.AddComponent<CapsuleCollider2D>(); copy.size = capsule.size; copy.direction = capsule.direction; hurtCollider = copy;
            }
            else
            {
                var copy = child.AddComponent<CircleCollider2D>(); copy.radius = ((CircleCollider2D)source).radius; hurtCollider = copy;
            }
            hurtCollider.isTrigger = true;
            var marker = child.AddComponent<Hurtbox>();
            var serialized = new SerializedObject(marker);
            serialized.FindProperty("hurtCollider").objectReferenceValue = hurtCollider;
            serialized.FindProperty("damageOwner").objectReferenceValue = owner;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static AttackDefinition Create(string id, string clip, int[] frameDurationsMs, int hitFrame,
            float damage, int hitstop, float knockbackX, float knockbackY, Vector2 pivotOffset,
            float aimRadius, Vector2 hitboxSize, float aimCenterAngleDegrees, float aimConeDegrees,
            string note, bool placeholder = false)
        {
            string assetName = id == "attack_1" ? "Attack01"
                : id == "attack_2" ? "Attack02"
                : id == "attack_3" ? "Attack03"
                : id == "attack_up" ? "AttackUp"
                : id == "attack_pogo" ? "AttackPogo"
                : id == "attack_air" ? "AttackAir"
                : id;
            string path = Root + "/" + assetName + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<AttackDefinition>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<AttackDefinition>(); AssetDatabase.CreateAsset(asset, path); }
            asset.name = assetName;
            asset.clipKey = clip; asset.frameDurationsMs = frameDurationsMs; asset.hitFrame = hitFrame; asset.placeholderArt = placeholder;
            asset.damage = damage; asset.knockback = new Vector2(knockbackX, knockbackY);
            asset.hitstopFrames = hitstop; asset.stun = 0.15f;
            asset.sourceNote = note;
            asset.pivotOffset = pivotOffset;
            asset.aimRadius = aimRadius;
            asset.aimCenterAngleDegrees = aimCenterAngleDegrees;
            asset.aimConeDegrees = aimConeDegrees;
            asset.hitboxSize = hitboxSize;
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
