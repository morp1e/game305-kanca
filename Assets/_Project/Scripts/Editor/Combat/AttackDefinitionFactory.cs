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

        [MenuItem("Kanca/Combat/Build All Player Combat Data")]
        public static void BuildAllPlayerCombatData()
        {
            BuildPlayerAttacks();
            BuildCombatHurtboxes();
        }

        [MenuItem("Kanca/Combat/Build Player Attack Definitions")]
        public static void BuildPlayerAttacks()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Combat"))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Combat");
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/_Project/Data/Combat", "Attacks");
            var side = new AttackDefinition[3];
            side[0] = Create("attack_1", "attack_1", 5, 4, 11, 1, 3, 5.5f, 0.25f, 1.15f, 0.35f, 40.6f, "Doküman §4; attack_1 ölçümünde HIT karesi açısı +123.6° interpolasyon, sonraki görünür yay +40.6°; bağımsız ileri hitbox bu yaydan sabitlenmiştir.");
            side[1] = Create("attack_2", "attack_2", 5, 4, 11, 1, 3, 5.5f, 0.25f, 1.15f, 0.35f, 9.5f, "Doküman §4; attack_2 HIT karesi açısı +9.5°; bağımsız ileri hitbox bu yaydan sabitlenmiştir.");
            side[2] = Create("attack_3", "attack_3", 7, 5, 16, 2, 6, 11f, 0.55f, 1.35f, 0.45f, 90f, "Doküman §4; attack_3 HIT karesi açısı +90°; bağımsız ileri hitbox bu yaydan sabitlenmiştir.");
            var directional = new AttackDefinition[3];
            directional[0] = Create("attack_up", "attack_1", 5, 4, 12, 1, 3, 6f, 0.35f, 0.25f, 1.35f, 0f, "Doküman §4; geçici görsel attack_1.", true);
            for (int i = 0; i < directional[0].hitboxes.Length; i++)
            { var hitbox = directional[0].hitboxes[i]; hitbox.shape = AttackHitboxShape.Capsule; hitbox.size = new Vector2(0.7f, 1.8f); hitbox.angle = 90f; directional[0].hitboxes[i] = hitbox; }
            EditorUtility.SetDirty(directional[0]);
            directional[1] = Create("attack_pogo", "air_attack", 4, 6, 8, 1, 3, 7f, 0f, 0.15f, -1.15f, 0f, "Doküman §4; pogo isabeti sıçrama iptalini tetikler.", true);
            for (int i = 0; i < directional[1].hitboxes.Length; i++)
            { var hitbox = directional[1].hitboxes[i]; hitbox.shape = AttackHitboxShape.Box; hitbox.size = new Vector2(0.8f, 1.4f); directional[1].hitboxes[i] = hitbox; }
            EditorUtility.SetDirty(directional[1]);
            directional[1].canCancelIntoJump = true;
            directional[0].visualArcDegrees = 100f;
            directional[1].visualArcDegrees = 80f;
            directional[2] = Create("attack_air", "air_attack", 5, 4, 10, 1, 3, 5.5f, 0.2f, 1.05f, 0.2f, 40.6f, "Doküman §4; havada yan saldırı, geçici attack_1 açısı.", true);
            directional[2].visualArcDegrees = 90f;
            var tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>(TuningPath);
            if (tuning == null) throw new System.InvalidOperationException("SwordTuning asset not found: " + TuningPath);
            side[0].chainFrame = side[0].startupFrames + side[0].activeFrames + 9;
            side[1].chainFrame = side[1].startupFrames + side[1].activeFrames + 9;
            side[2].chainFrame = -1;
            side[0].visualArcDegrees = 90f;
            side[1].visualArcDegrees = 110f;
            side[2].visualArcDegrees = 145f;
            tuning.inputBuffer = 0.1f;
            tuning.groundAttacks = side;
            tuning.directionalAttacks = directional;
            EditorUtility.SetDirty(tuning);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Kanca/Combat/Build Hurtboxes For Combat Prefabs")]
        public static void BuildCombatHurtboxes()
        {
            string[] paths = {
                "Assets/_Project/Prefabs/Enemies/Walker.prefab",
                "Assets/_Project/Prefabs/Enemies/Brute.prefab",
                "Assets/_Project/Prefabs/Bosses/KalkanliAgir.prefab",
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

        static AttackDefinition Create(string id, string clip, int startup, int active, int recovery,
            float damage, int hitstop, float knockbackX, float knockbackY, float offsetX, float offsetY,
            float angle, string note, bool placeholder = false)
        {
            string path = Root + "/" + id + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<AttackDefinition>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<AttackDefinition>(); AssetDatabase.CreateAsset(asset, path); }
            asset.clipKey = clip; asset.playbackSpeed = 1f; asset.startupFrames = startup;
            asset.activeFrames = active; asset.recoveryFrames = recovery; asset.placeholderArt = placeholder;
            asset.damage = damage; asset.knockback = new Vector2(knockbackX, knockbackY);
            asset.hitstopFrames = hitstop; asset.stun = 0.15f; asset.cancelFrame = startup + active + 4;
            asset.chainFrame = startup + active + 9;
            asset.canCancelIntoJump = true; asset.canCancelIntoHook = true;
            asset.sourceNote = note;
            asset.hitboxes = new AttackFrameHitbox[active];
            for (int i = 0; i < active; i++) asset.hitboxes[i] = new AttackFrameHitbox
            {
                activeFrame = i, shape = AttackHitboxShape.Capsule,
                offset = new Vector2(offsetX, offsetY), size = new Vector2(2.2f, 0.56f), angle = angle
            };
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
