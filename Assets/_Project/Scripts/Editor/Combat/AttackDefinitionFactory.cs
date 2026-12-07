using Game.Combat;
using UnityEditor;
using UnityEngine;
using System.Linq;
using System;
using System.IO;

namespace Game.Editor.Combat
{
    public static class AttackDefinitionFactory
    {
        const string Root = "Assets/_Project/Data/Combat/Attacks";
        const string TuningPath = "Assets/_Project/Data/Tuning/SwordTuning.asset";
        const string HitboxJsonRoot = "Assets/_Project/Data/Combat/Hitboxes";

        [Serializable] sealed class HitboxDocument { public string clip; public int startupFrames, recoveryFrames, activeFrameStart, activeFrameEnd; public Frame[] frames; }
        [Serializable] sealed class Frame { public int frame; public Box[] boxes; }
        [Serializable] sealed class Box { public string shape; public Vector2 offsetUnits, sizeUnits; public float angle; }

        [MenuItem("Tools/Kanca/Hitbox'lari Aseprite'tan ice al")]
        public static void ImportHitboxesFromAseprite()
        {
            string root = Directory.GetCurrentDirectory();
            var start = new System.Diagnostics.ProcessStartInfo("python3", "\"" + Path.Combine(root, "tools/aseprite/build_attacks.py") + "\"")
            { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(start))
            {
                string stdout = process.StandardOutput.ReadToEnd(); string stderr = process.StandardError.ReadToEnd(); process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException("Aseprite hitbox export failed: " + stderr);
                UnityEngine.Debug.Log(stdout);
            }
            AssetDatabase.Refresh();
            ImportHitboxesIfAvailable();
        }

        public static void ImportHitboxesIfAvailable()
        {
            string[] names = { "attack_1", "attack_2", "attack_3", "attack_air" };
            foreach (string name in names)
            {
                string path = HitboxJsonRoot + "/" + (name == "attack_air" ? "air_attack" : name) + ".hitbox.json";
                if (!File.Exists(path)) continue;
                AttackDefinition asset = AssetDatabase.LoadAssetAtPath<AttackDefinition>(Root + "/" + name + ".asset");
                if (asset == null) continue;
                HitboxDocument document = JsonUtility.FromJson<HitboxDocument>(File.ReadAllText(path));
                var hits = new System.Collections.Generic.List<AttackFrameHitbox>();
                foreach (Frame frame in document.frames ?? Array.Empty<Frame>())
                    foreach (Box box in frame.boxes ?? Array.Empty<Box>()) hits.Add(new AttackFrameHitbox {
                        activeFrame = frame.frame - document.activeFrameStart,
                        shape = AttackHitboxShape.Box,
                        offset = box.offsetUnits, size = box.sizeUnits, angle = 0f });
                if (hits.Count == 0) continue;
                asset.hitboxes = hits.ToArray(); asset.activeFrames = document.activeFrameEnd - document.activeFrameStart + 1;
                asset.hitboxClipFrameStart = document.activeFrameStart; asset.hitboxClipFrameEnd = document.activeFrameEnd;
                asset.startupFrames = document.startupFrames; asset.recoveryFrames = document.recoveryFrames;
                EditorUtility.SetDirty(asset);
            }
            NormalizeDirectionalHitboxes("attack_up");
            NormalizeDirectionalHitboxes("attack_pogo");
            AssetDatabase.SaveAssets();
        }

        static void NormalizeDirectionalHitboxes(string name)
        {
            AttackDefinition asset = AssetDatabase.LoadAssetAtPath<AttackDefinition>(Root + "/" + name + ".asset");
            if (asset == null || asset.hitboxes == null) return;
            for (int i = 0; i < asset.hitboxes.Length; i++)
            {
                AttackFrameHitbox box = asset.hitboxes[i];
                box.shape = AttackHitboxShape.Box;
                box.angle = 0f;
                asset.hitboxes[i] = box;
            }
            EditorUtility.SetDirty(asset);
        }

        [MenuItem("Kanca/Combat/Build All Player Combat Data")]
        public static void BuildAllPlayerCombatData()
        {
            BuildPlayerAttacks();
            BuildCombatHurtboxes();
        }

        [MenuItem("Kanca/Combat/Build Player Attack Definitions")]
        public static void BuildPlayerAttacks()
        {
            ImportHitboxesIfAvailable();
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Combat"))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Combat");
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/_Project/Data/Combat", "Attacks");
            var side = new AttackDefinition[3];
            side[0] = Create("attack_1", "attack_1", 5, 4, 11, 1, 3, 5.5f, 0.25f, 1.15f, 0.35f, "Doküman §4; saldırı yönü ve kapsaması Aseprite hitbox slice'larından alınır.");
            side[1] = Create("attack_2", "attack_2", 5, 4, 11, 1, 3, 5.5f, 0.25f, 1.15f, 0.35f, "Doküman §4; saldırı yönü ve kapsaması Aseprite hitbox slice'larından alınır.");
            side[2] = Create("attack_3", "attack_3", 7, 5, 16, 2, 6, 11f, 0.55f, 1.35f, 0.45f, "Doküman §4; saldırı yönü ve kapsaması Aseprite hitbox slice'larından alınır.");
            var directional = new AttackDefinition[3];
            directional[0] = Create("attack_up", "attack_1", 5, 4, 12, 1, 3, 6f, 0.35f, 0.25f, 1.35f, "Doküman §4; geçici görsel attack_1.", true);
            for (int i = 0; i < directional[0].hitboxes.Length; i++)
            { var hitbox = directional[0].hitboxes[i]; hitbox.shape = AttackHitboxShape.Box; hitbox.size = new Vector2(0.7f, 1.8f); hitbox.angle = 0f; directional[0].hitboxes[i] = hitbox; }
            EditorUtility.SetDirty(directional[0]);
            directional[1] = Create("attack_pogo", "air_attack", 4, 6, 8, 1, 3, 7f, 0f, 0.15f, -1.15f, "Doküman §4; pogo isabeti sıçrama iptalini tetikler.", true);
            for (int i = 0; i < directional[1].hitboxes.Length; i++)
            { var hitbox = directional[1].hitboxes[i]; hitbox.shape = AttackHitboxShape.Box; hitbox.size = new Vector2(0.8f, 1.4f); directional[1].hitboxes[i] = hitbox; }
            EditorUtility.SetDirty(directional[1]);
            directional[1].canCancelIntoJump = true;
            directional[0].visualArcDegrees = 100f;
            directional[1].visualArcDegrees = 80f;
            directional[2] = Create("attack_air", "air_attack", 5, 4, 10, 1, 3, 5.5f, 0.2f, 1.05f, 0.2f, "Doküman §4; havada yan saldırı hitbox slice'larını kullanır.", true);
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
            ImportHitboxesIfAvailable();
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
            string note, bool placeholder = false)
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
                activeFrame = i, shape = AttackHitboxShape.Box,
                offset = new Vector2(offsetX, offsetY), size = new Vector2(2.2f, 0.56f), angle = 0f
            };
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
