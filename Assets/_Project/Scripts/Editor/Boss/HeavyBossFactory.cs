using System.IO;
using System.Collections.Generic;
using System.Linq;
using Game.Boss;
using Game.Combat;
using Game.Editor.Import;
using Game.Hook;
using Game.Visual;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Game.Editor.Boss
{
    /// <summary>Kalkanlı Ağır'ın verisini ve prefablarını Unity editöründe üretir.</summary>
    public static class HeavyBossFactory
    {
        const string Data = "Assets/_Project/Data/Bosses";
        const string Prefabs = "Assets/_Project/Prefabs/Bosses";
        const string Art = "Assets/_Project/Art/Placeholder/BossKalkanliAgir";
        const string VisualSheet = "Assets/_Project/Art/Bosses/KalkanliAgir/kalkanli-agir-sheet.png";
        const string VisualSet = "Assets/_Project/Data/Visual/KalkanliAgir.asset";
        const string BossPath = Prefabs + "/KalkanliAgir.prefab";
        const string ArenaPath = Prefabs + "/BossArena_KalkanliAgir.prefab";
        const string MainArenaPath = Prefabs + "/BossArena.prefab";
        const string WardenArenaPath = Prefabs + "/BossArena_ChainedWarden.prefab";

        [MenuItem("Tools/Kanca/Kalkanli Agir'i Kur")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(Prefabs);
            EnsureSpriteImportSettings();
            AssetDatabase.Refresh();
            SpriteAnimSet visualSet = null;
            if (EnsureVisualSheetImportSettings())
            {
                SpriteAnimSetBuilder.BuildFromMenu();
                visualSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(VisualSet);
            }

            BossAttack bash = Attack("Heavy_ShieldBash", "heavy_shield_bash", BossMoveType.Stationary, .75f, .25f, 1.25f, 0f, 1.1f, new Vector2(2.2f, 1.4f), new Vector2(1.1f, 0f));
            BossAttack slamOne = Attack("Heavy_GroundSlam_I", "heavy_ground_slam", BossMoveType.Slam, .85f, .15f, 1.2f, 8f, 1f, Vector2.zero, Vector2.zero);
            BossAttack slamTwo = Attack("Heavy_GroundSlam_II", "heavy_ground_slam_ii", BossMoveType.Slam, .85f, .15f, 1.2f, 10f, 1f, Vector2.zero, Vector2.zero);
            BossAttack charge = Attack("Heavy_ShieldCharge", "heavy_shield_charge", BossMoveType.Charge, .75f, .5f, 1.35f, 0f, 1f, new Vector2(2.2f, 1.4f), new Vector2(1.1f, 0f));
            ConfigureProjectile(slamOne, 8f);
            ConfigureProjectile(slamTwo, 10f);

            BossPhase phaseOne = GetOrCreate<BossPhase>(Data + "/BossPhase_KalkanliAgir_I.asset");
            ConfigurePhase(phaseOne, 12f, 1.2f, .65f, 1.5f, 2f, new[] { Entry(bash, 2f), Entry(slamOne, 2f) });
            BossPhase phaseTwo = GetOrCreate<BossPhase>(Data + "/BossPhase_KalkanliAgir_II.asset");
            ConfigurePhase(phaseTwo, 0f, 1.2f, .65f, 1.8f, 2.4f, new[] { Entry(bash, 2f), Entry(slamTwo, 2f), Entry(charge, 2f) });
            BossDefinition definition = GetOrCreate<BossDefinition>(Data + "/BossDefinition_KalkanliAgir.asset");
            ConfigureDefinition(definition, phaseOne, phaseTwo);

            GameObject warden = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/ChainedWarden.prefab");
            if (warden == null) { Debug.LogError("Önce Tools/Kanca/Boss'u Kur çalıştırılmalı."); return; }
            GameObject bossPrefab = BuildBoss(warden, definition, visualSet);
            BuildArena(bossPrefab, definition);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void EnsureSpriteImportSettings()
        {
            var sprites = new[]
            {
                new { Path = Art + "/kalkanli-agir-placeholder.png", Pivot = new Vector2(.5f, 0f) },
                new { Path = Art + "/kalkan-placeholder.png", Pivot = new Vector2(.5f, .5f) },
                new { Path = Art + "/dalga-placeholder.png", Pivot = new Vector2(.5f, .5f) }
            };
            foreach (var sprite in sprites)
            {
                var importer = AssetImporter.GetAtPath(sprite.Path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = sprite.Pivot;
                importer.SetTextureSettings(settings);
                importer.spritePivot = sprite.Pivot;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        static bool EnsureVisualSheetImportSettings()
        {
            string sidecarPath = SpriteSheetSidecar.ResolvePath(VisualSheet);
            if (!File.Exists(VisualSheet) || !File.Exists(sidecarPath) ||
                !SpriteSheetSidecar.TryParse(File.ReadAllText(sidecarPath), out SpriteSheetSidecar sidecar))
                return false;

            var importer = AssetImporter.GetAtPath(VisualSheet) as TextureImporter;
            if (importer == null) return false;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = sidecar.ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = PixelSpriteImporter.RequiredMaxTextureSize(
                sidecar.frameWidth * sidecar.frames, sidecar.frameHeight);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(sidecar.pivot[0], sidecar.pivot[1]);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            importer = AssetImporter.GetAtPath(VisualSheet) as TextureImporter;
            if (importer == null) return false;
            importer.GetSourceTextureWidthAndHeight(out int textureWidth, out int textureHeight);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var existingIds = new Dictionary<string, GUID>();
            foreach (SpriteRect existing in provider.GetSpriteRects())
                existingIds[existing.name] = existing.spriteID;

            var spriteRects = new List<SpriteRect>(sidecar.frames);
            int columns = PixelSpriteImporter.SpriteSheetGrid.CalculateColumns(
                textureWidth, sidecar.frameWidth, sidecar.columns);
            string baseName = Path.GetFileNameWithoutExtension(VisualSheet);
            for (int frame = 0; frame < sidecar.frames; frame++)
            {
                if (!PixelSpriteImporter.SpriteSheetGrid.TryGetFrameRect(textureWidth, textureHeight,
                    sidecar.frameWidth, sidecar.frameHeight, columns, frame, out Rect rect))
                    continue;

                string spriteName = $"{baseName}_{frame}";
                spriteRects.Add(new SpriteRect
                {
                    name = spriteName,
                    rect = rect,
                    pivot = sidecar.PivotForFrame(frame, sidecar.pivot[0], sidecar.pivot[1]),
                    alignment = SpriteAlignment.Custom,
                    spriteID = existingIds.TryGetValue(spriteName, out GUID spriteId) ? spriteId : GUID.Generate()
                });
            }

            if (spriteRects.Count != sidecar.frames)
            {
                Debug.LogError("Kalkanlı Ağır görsel sheet'i sidecar kare sayısıyla eşleşmiyor: " + VisualSheet);
                return false;
            }
            provider.SetSpriteRects(spriteRects.ToArray());
            provider.Apply();
            AssetDatabase.ImportAsset(VisualSheet, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAllAssetsAtPath(VisualSheet).OfType<Sprite>().Count() == sidecar.frames;
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static BossAttack Attack(string file, string id, BossMoveType movement, float telegraph, float active, float recovery, float speed, float damage, Vector2 size, Vector2 offset)
        {
            BossAttack attack = GetOrCreate<BossAttack>(Data + "/BossAttack_" + file + ".asset");
            attack.id = id;
            attack.movement = movement;
            attack.telegraph = telegraph;
            attack.active = active;
            attack.recovery = recovery;
            attack.moveSpeed = movement == BossMoveType.Charge ? 8f : 0f;
            attack.spawnSpeed = speed;
            attack.spawnDamage = 1f;
            attack.spawnLifetime = 2.1f;
            attack.loosensShield = false;
            attack.hitboxes = size == Vector2.zero ? System.Array.Empty<BossHitbox>() : new[] { new BossHitbox { offset = offset, size = size, activeFrom = 0f, activeTo = active, damage = damage } };
            EditorUtility.SetDirty(attack);
            return attack;
        }

        static void ConfigureProjectile(BossAttack attack, float speed)
        {
            attack.spawnPrefab = ProjectilePrefab();
            attack.spawnSpeed = speed;
            attack.spawnLifetime = 2.1f;
            EditorUtility.SetDirty(attack);
        }

        static GameObject ProjectilePrefab()
        {
            const string path = Prefabs + "/Shockwave_KalkanliAgir.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab;
            var root = new GameObject("Shockwave_KalkanliAgir") { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            var collider = root.AddComponent<BoxCollider2D>(); collider.size = new Vector2(1.1f, .8f);
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/dalga-placeholder.png");
            renderer.color = new Color(.55f, .24f, .13f, 1f);
            renderer.drawMode = SpriteDrawMode.Sliced; renderer.size = collider.size;
            root.AddComponent<BossProjectile>();
            prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static BossAttackEntry Entry(BossAttack attack, float weight) => new BossAttackEntry { attack = attack, weight = weight, minRange = 0f, maxRange = 40f };

        static void ConfigurePhase(BossPhase phase, float threshold, float transition, float minTelegraph, float patrol, float chase, BossAttackEntry[] attacks)
        {
            phase.enterAtHealth = threshold; phase.transitionDuration = transition;
            phase.minTelegraph = minTelegraph; phase.telegraphScale = 1f;
            phase.patrolSpeed = patrol; phase.chaseSpeed = chase;
            phase.idleMin = .25f; phase.idleMax = .45f; phase.hasShield = true;
            phase.attacks = attacks; EditorUtility.SetDirty(phase);
        }

        static void ConfigureDefinition(BossDefinition definition, BossPhase first, BossPhase second)
        {
            definition.displayName = "Kalkanlı Ağır"; definition.maxHealth = 24f; definition.introDuration = .5f;
            definition.phases = new[] { first, second };
            definition.behaviorPolicy = BossBehaviorPolicy.PatrolNoticeChase;
            definition.shieldPolicy = BossShieldPolicy.AttachedGuard;
            definition.guardArcDegrees = 120f;
            definition.patrolHalfRange = 6f; definition.noticeRange = 9f; definition.noticeDuration = .35f;
            definition.attackSelectRange = 2.8f; definition.bodySize = new Vector2(2f, 3f);
            definition.rearComboHits = 1000; definition.contactDamage = 1f;
            EditorUtility.SetDirty(definition);
        }

        static GameObject BuildBoss(GameObject source, BossDefinition definition, SpriteAnimSet visualSet)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(source));
            try
            {
                root.name = "KalkanliAgir";
                var brain = root.GetComponent<BossBrain>();
                Assign(brain, "definition", definition);
                var collider = root.GetComponent<BoxCollider2D>(); collider.size = definition.bodySize;
                var pullable = root.GetComponent<HookPullable>();
                if (pullable == null) pullable = root.AddComponent<HookPullable>();
                Assign(pullable, "weightClass", HookWeightClass.Heavy); Assign(pullable, "body", root.GetComponent<Rigidbody2D>());
                var visualTransform = root.transform.Find("Visual");
                var visual = visualTransform.GetComponent<SpriteRenderer>();
                var visualPlayer = visualTransform.GetComponent<SpriteAnimPlayer>();
                if (visualPlayer == null) visualSet = null;
                Assign(visualPlayer, "set", visualSet);
                visual.sprite = visualSet != null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/kalkanli-agir-placeholder.png");
                visual.color = Color.white;
                visual.drawMode = SpriteDrawMode.Simple; visual.size = Vector2.zero;
                var shieldTransform = root.transform.Find("Shield");
                var shield = shieldTransform.GetComponent<BossShield>();
                var shieldRenderer = shieldTransform.GetComponent<SpriteRenderer>();
                shieldRenderer.sprite = visualSet != null
                    ? null
                    : AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/kalkan-placeholder.png");
                shieldRenderer.color = Color.white; shieldRenderer.drawMode = SpriteDrawMode.Simple;
                var shieldBody = shieldTransform.GetComponent<Rigidbody2D>();
                Assign(shield, "socketOffset", new Vector2(1.2f, .15f));
                Assign(shield, "boss", brain); Assign(shield, "body", shieldBody);
                var shieldPullable = shieldTransform.GetComponent<HookPullable>();
                if (shieldPullable != null) shieldPullable.enabled = false;
                return PrefabUtility.SaveAsPrefabAsset(root, BossPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void BuildArena(GameObject bossPrefab, BossDefinition definition)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MainArenaPath) != null && AssetDatabase.LoadAssetAtPath<GameObject>(WardenArenaPath) == null)
                AssetDatabase.CopyAsset(MainArenaPath, WardenArenaPath);
            string sourcePath = AssetDatabase.LoadAssetAtPath<GameObject>(MainArenaPath) != null ? MainArenaPath : WardenArenaPath;
            GameObject root = PrefabUtility.LoadPrefabContents(sourcePath);
            try
            {
                Transform oldBoss = root.transform.Find("Boss");
                Vector3 position = oldBoss != null ? oldBoss.localPosition : new Vector3(7f, 1.5f);
                if (oldBoss != null) Object.DestroyImmediate(oldBoss.gameObject);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, root.transform);
                instance.name = "Boss"; instance.transform.localPosition = position;
                var arena = root.GetComponent<BossArena>();
                Assign(arena, "boss", instance.GetComponent<BossBrain>()); Assign(arena, "definition", definition);
                PrefabUtility.SaveAsPrefabAsset(root, ArenaPath);
                PrefabUtility.SaveAsPrefabAsset(root, MainArenaPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Assign(Object target, string field, object value)
        {
            if (target == null) return;
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) return;
            if (value is Object obj) property.objectReferenceValue = obj;
            else if (value is HookWeightClass weight) property.intValue = (int)weight;
            else if (value is Vector2 vector) property.vector2Value = vector;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
