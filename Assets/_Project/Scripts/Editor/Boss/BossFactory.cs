using System.IO;
using Game.Boss;
using Game.Combat;
using Game.Core;
using Game.Hook;
using Game.Level;
using Game.Visual;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Editor.Boss
{
    /// <summary>Boss dövüşünün ayarlarını, olaylarını ve gri kutu prefab'larını üretir.</summary>
    public static class BossFactory
    {
        const string DataPath = "Assets/_Project/Data/Bosses";
        const string EventPath = "Assets/_Project/Data/Events";
        const string PrefabPath = "Assets/_Project/Prefabs/Bosses";
        const string GreySpritePath = "Assets/_Project/Art/Pixel/_Greybox/greybox_square.png";
        const string SwordTuningPath = "Assets/_Project/Data/Tuning/SwordTuning.asset";
        const string BossVisualPath = "Assets/_Project/Data/Visual/Boss.asset";
        const string ChurchGroundTilePath = "Assets/_Project/Data/Levels/Themes/Tiles/church/church_ground.asset";

        [MenuItem("Tools/Necrosword/Content/Boss'u Kur")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(DataPath);
            Directory.CreateDirectory(EventPath);
            Directory.CreateDirectory(PrefabPath);
            AssetDatabase.Refresh();

            var started = GetOrCreate<StringEvent>(EventPath + "/Event_BossFightStarted.asset");
            var health = GetOrCreate<HealthEvent>(EventPath + "/Event_BossHealth.asset");
            var defeated = GetOrCreate<GameEvent>(EventPath + "/Event_BossDefeated.asset");
            var won = GetOrCreate<GameEvent>(EventPath + "/Event_GameWon.asset");
            var respawn = GetOrCreate<GameEvent>(EventPath + "/Event_PlayerRespawn.asset");
            var trauma = GetOrCreate<FloatEvent>(EventPath + "/Event_CameraTrauma.asset");

            BossAttack charge = Attack("BossAttack_ShieldCharge", "shield_charge", BossMoveType.Charge, 0.8f, 1f, 1f, true, 16f);
            BossAttack slam = Attack("BossAttack_GroundSlam", "ground_slam", BossMoveType.Slam, 0.7f, 0.15f, 0.6f, true, 0f);
            BossAttack bash = Attack("BossAttack_ShieldBash", "shield_bash", BossMoveType.Stationary, 0.45f, 0.15f, 0.35f, false, 0f);
            BossAttack whip = Attack("BossAttack_ChainWhip", "chain_whip", BossMoveType.Whip, 0.6f, 0.25f, 0.7f, false, 0f);
            BossAttack collapse = Attack("BossAttack_BeamCollapse", "beam_collapse", BossMoveType.BeamCollapse, 0.8f, 0.1f, 0.5f, false, 0f);
            string phaseOnePath = DataPath + "/BossPhase_1.asset";
            string phaseTwoPath = DataPath + "/BossPhase_2.asset";
            bool newPhaseOne = AssetDatabase.LoadAssetAtPath<BossPhase>(phaseOnePath) == null;
            bool newPhaseTwo = AssetDatabase.LoadAssetAtPath<BossPhase>(phaseTwoPath) == null;
            BossPhase phaseOne = GetOrCreate<BossPhase>(phaseOnePath);
            BossPhase phaseTwo = GetOrCreate<BossPhase>(phaseTwoPath);
            if (newPhaseOne)
                ConfigurePhase(phaseOne, 10f, 1f, 1f, 0.45f, 0.6f, 1f, true, new[]
                {
                    Entry(charge, 3f, 0f, 40f), Entry(slam, 2f, 0f, 40f), Entry(bash, 2f, 0f, 2.5f)
                });
            if (newPhaseTwo)
                ConfigurePhase(phaseTwo, 0f, 2f, 0.8f, 0.45f, 0.3f, 0.6f, false, new[]
                {
                    Entry(charge, 3f, 0f, 40f), Entry(slam, 2f, 0f, 40f), Entry(bash, 2f, 0f, 2.5f),
                    Entry(whip, 2f, 0f, 40f), Entry(collapse, 1f, 0f, 40f)
                });
            string definitionPath = DataPath + "/BossDefinition_ZincirliBekci.asset";
            bool newDefinition = AssetDatabase.LoadAssetAtPath<BossDefinition>(definitionPath) == null;
            var definition = GetOrCreate<BossDefinition>(definitionPath);
            if (newDefinition) ConfigureDefinition(definition, phaseOne, phaseTwo);

            GameObject shockwave = BuildProjectilePrefab("Shockwave", 0.8f, 0.9f, new Color(1f, .45f, .25f));
            GameObject debris = BuildProjectilePrefab("Debris", 0.45f, 0.6f, new Color(.45f, .3f, .2f));
            if (slam.spawnPrefab == null)
            {
                SetObject(slam, "spawnPrefab", shockwave);
                SetFloat(slam, "spawnSpeed", 10f);
            }
            if (collapse.spawnPrefab == null)
            {
                SetObject(collapse, "spawnPrefab", debris);
                SetFloat(collapse, "spawnSpeed", 3f);
            }

            GameObject bossPrefab = BuildBossPrefab(definition, health, trauma, defeated, won);
            BuildArenaPrefab(bossPrefab, definition, started, health, respawn, defeated);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Replaces grey beam artwork with the church ground autotile while preserving each collider.</summary>
        public static void ApplyChurchArenaPlatformVisuals()
        {
            string[] arenaPaths =
            {
                PrefabPath + "/BossArena.prefab",
                PrefabPath + "/BossArena_ShieldedHeavy.prefab",
                PrefabPath + "/BossArena_ChainedWarden.prefab"
            };
            ThemeTile groundTile = AssetDatabase.LoadAssetAtPath<ThemeTile>(ChurchGroundTilePath);
            if (groundTile == null) throw new System.InvalidOperationException("Kilise otomatik zemin karosu bulunamadı: " + ChurchGroundTilePath);
            foreach (string path in arenaPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Transform previous = root.transform.Find("ChurchPlatformVisuals");
                    if (previous != null) Object.DestroyImmediate(previous.gameObject);
                    GameObject gridObject = new GameObject("ChurchPlatformVisuals", typeof(Grid), typeof(SolidCellRegistry));
                    gridObject.transform.SetParent(root.transform, false);
                    Grid grid = gridObject.GetComponent<Grid>();
                    grid.cellSize = Vector3.one;
                    gridObject.transform.localPosition = new Vector3(-9f, 7f, 0f);
                    GameObject groundObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
                    groundObject.transform.SetParent(gridObject.transform, false);
                    Tilemap groundMap = groundObject.GetComponent<Tilemap>();
                    groundObject.GetComponent<TilemapRenderer>().sortingOrder = 1;
                    new GameObject("NonHookable", typeof(Tilemap), typeof(TilemapRenderer)).transform.SetParent(gridObject.transform, false);
                    foreach (string beamName in new[] { "BeamLeft", "BeamRight" })
                    {
                        Transform beam = root.transform.Find(beamName);
                        if (beam == null) continue;
                        SpriteRenderer oldRenderer = beam.GetComponent<SpriteRenderer>();
                        if (oldRenderer != null) Object.DestroyImmediate(oldRenderer);
                        Vector3 beamCenter = beam.localPosition;
                        int firstCell = Mathf.RoundToInt(beamCenter.x - 2f - gridObject.transform.localPosition.x);
                        for (int x = 0; x < 4; x++) groundMap.SetTile(new Vector3Int(firstCell + x, 0, 0), groundTile);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static BossAttack Attack(string name, string id, BossMoveType movement, float telegraph, float active, float recovery, bool loose, float speed)
        {
            string path = DataPath + "/" + name + ".asset";
            bool created = AssetDatabase.LoadAssetAtPath<BossAttack>(path) == null;
            BossAttack attack = GetOrCreate<BossAttack>(path);
            if (!created) return attack;
            SetString(attack, "id", id);
            SetInt(attack, "movement", (int)movement);
            SetFloat(attack, "telegraph", telegraph);
            SetFloat(attack, "active", active);
            SetFloat(attack, "recovery", recovery);
            SetBool(attack, "loosensShield", loose);
            SetFloat(attack, "moveSpeed", speed);
            if (attack.hitboxes == null || attack.hitboxes.Length == 0)
            {
                Vector2 hitboxSize = movement == BossMoveType.Whip ? new Vector2(28f, 1f) : new Vector2(2f, 2f);
                Vector2 hitboxOffset = movement == BossMoveType.Whip ? Vector2.zero : new Vector2(2f, 0f);
                attack.hitboxes = new[] { new BossHitbox { offset = hitboxOffset, size = hitboxSize, activeFrom = 0f, activeTo = active, damage = 1f } };
                EditorUtility.SetDirty(attack);
            }
            return attack;
        }

        static BossAttackEntry Entry(BossAttack attack, float weight, float min, float max)
        {
            return new BossAttackEntry { attack = attack, weight = weight, minRange = min, maxRange = max };
        }

        static void ConfigurePhase(BossPhase phase, float threshold, float duration, float scale, float minimum, float idleMin, float idleMax, bool shield, BossAttackEntry[] attacks)
        {
            SetFloat(phase, "enterAtHealth", threshold);
            SetFloat(phase, "transitionDuration", duration);
            SetFloat(phase, "telegraphScale", scale);
            SetFloat(phase, "minTelegraph", minimum);
            SetFloat(phase, "idleMin", idleMin);
            SetFloat(phase, "idleMax", idleMax);
            SetBool(phase, "hasShield", shield);
            var serialized = new SerializedObject(phase);
            SerializedProperty list = serialized.FindProperty("attacks");
            list.arraySize = attacks.Length;
            for (int i = 0; i < attacks.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("attack").objectReferenceValue = attacks[i].attack;
                element.FindPropertyRelative("weight").floatValue = attacks[i].weight;
                element.FindPropertyRelative("minRange").floatValue = attacks[i].minRange;
                element.FindPropertyRelative("maxRange").floatValue = attacks[i].maxRange;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(phase);
        }

        static void ConfigureDefinition(BossDefinition definition, BossPhase first, BossPhase second)
        {
            SetString(definition, "displayName", "Zincirli Bekçi");
            SetFloat(definition, "maxHealth", 24f);
            SetFloat(definition, "introDuration", 1f);
            SetInt(definition, "rearComboHits", 6);
            SetFloat(definition, "comboWindow", 2f);
            SetFloat(definition, "comboStagger", 1f);
            SetFloat(definition, "shieldStagger", 1.6f);
            SetFloat(definition, "shieldRewind", 0.5f);
            SetFloat(definition, "contactDamage", 1f);
            SetFloat(definition, "victoryDelay", 2.5f);
            var serialized = new SerializedObject(definition);
            var phases = serialized.FindProperty("phases");
            phases.arraySize = 2;
            phases.GetArrayElementAtIndex(0).objectReferenceValue = first;
            phases.GetArrayElementAtIndex(1).objectReferenceValue = second;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        static GameObject BuildProjectilePrefab(string name, float width, float height, Color color)
        {
            string path = PrefabPath + "/" + name + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var root = new GameObject(name) { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(width, height);
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GreySpritePath);
            renderer.color = color;
            // Sprite 1x1 birim; görsel collider boyutuna gerilir (Pixel preset'i Full Rect, Sliced çalışır).
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(width, height);
            root.AddComponent<BossProjectile>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildBossPrefab(BossDefinition definition, HealthEvent health, FloatEvent trauma, GameEvent defeated, GameEvent won)
        {
            string path = PrefabPath + "/ChainedWarden.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    ConfigureBossHitReaction(contents);
                    ConfigureBossVisual(contents, definition);
                    return PrefabUtility.SaveAsPrefabAsset(contents, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
            }
            var root = new GameObject("ChainedWarden") { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.size = definition.bodySize;
            ConfigureBossHitReaction(root);
            var contact = root.AddComponent<ContactDamage>();
            SetLayerMask(contact, "targetLayers", LayerMask.GetMask("Player"));
            var brain = root.AddComponent<BossBrain>();
            SetObject(brain, "definition", definition);
            SetObject(brain, "body", body);
            SetObject(brain, "bodyCollider", collider);
            SetObject(brain, "contactDamage", contact);
            SetObject(brain, "healthEvent", health);
            SetObject(brain, "traumaEvent", trauma);
            SetObject(brain, "defeatedEvent", defeated);
            SetObject(brain, "gameWonEvent", won);

            var visualRoot = ConfigureBossVisual(root, definition);
            SetObject(brain, "bossAnimator", visualRoot.GetComponent<BossAnimator>());

            var shieldRoot = new GameObject("Shield") { layer = LayerMask.NameToLayer("Enemy") };
            shieldRoot.transform.SetParent(root.transform, false);
            shieldRoot.transform.localPosition = new Vector3(2f, 0f);
            var shieldBody = shieldRoot.AddComponent<Rigidbody2D>();
            shieldBody.bodyType = RigidbodyType2D.Kinematic;
            shieldBody.gravityScale = 0f;
            var shieldCollider = shieldRoot.AddComponent<BoxCollider2D>();
            shieldCollider.size = new Vector2(1f, 2.5f);
            var shieldRenderer = shieldRoot.AddComponent<SpriteRenderer>();
            shieldRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GreySpritePath);
            shieldRenderer.color = new Color(.72f, .75f, .8f);
            shieldRenderer.drawMode = SpriteDrawMode.Sliced;
            shieldRenderer.size = new Vector2(1f, 2.5f);
            shieldRenderer.sortingOrder = visualRoot.GetComponent<SpriteRenderer>().sortingOrder + 1;
            shieldRoot.AddComponent<NonHookable>();
            var pullable = shieldRoot.AddComponent<HookPullable>();
            SetInt(pullable, "weightClass", (int)HookWeightClass.Light);
            SetObject(pullable, "body", shieldBody);
            var shield = shieldRoot.AddComponent<BossShield>();
            SetObject(shield, "boss", brain);
            SetObject(shield, "body", shieldBody);
            SetObject(shield, "pullable", pullable);
            SetObject(shield, "visual", shieldRenderer);
            SetObject(brain, "shield", shield);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Transform ConfigureBossVisual(GameObject root, BossDefinition definition)
        {
            root.transform.localScale = Vector3.one;
            BoxCollider2D bodyCollider = root.GetComponent<BoxCollider2D>();
            if (bodyCollider == null) bodyCollider = root.AddComponent<BoxCollider2D>();
            bodyCollider.size = definition.bodySize;

            Transform visualTransform = EnsureVisualChild(root);
            visualTransform.localScale = Vector3.one;
            SpriteRenderer renderer = visualTransform.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = visualTransform.gameObject.AddComponent<SpriteRenderer>();

            SpriteAnimSet bossVisual = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(BossVisualPath);
            if (bossVisual != null)
            {
                renderer.drawMode = SpriteDrawMode.Simple;
                renderer.size = Vector2.zero;
            }
            if (definition.useBossTint) renderer.color = definition.bossTint;
            else if (bossVisual != null) renderer.color = Color.white;
            else
            {
                if (renderer.sprite == null) renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GreySpritePath);
                renderer.color = new Color(.22f, .24f, .28f);
                renderer.drawMode = SpriteDrawMode.Sliced;
                renderer.size = definition.bodySize;
            }

            float floorOffset = bodyCollider.offset.y - bodyCollider.size.y * 0.5f;
            visualTransform.localPosition = new Vector3(bodyCollider.offset.x, floorOffset, 0f);
            var animPlayer = visualTransform.GetComponent<SpriteAnimPlayer>();
            if (animPlayer == null) animPlayer = visualTransform.gameObject.AddComponent<SpriteAnimPlayer>();
            SetObject(animPlayer, "spriteRenderer", renderer);
            SetObject(animPlayer, "set", bossVisual);
            var animator = visualTransform.GetComponent<BossAnimator>();
            if (animator == null) animator = visualTransform.gameObject.AddComponent<BossAnimator>();
            SetObject(animator, "player", animPlayer);

            BossBrain brain = root.GetComponent<BossBrain>();
            if (brain != null) SetObject(brain, "bossAnimator", animator);
            return visualTransform;
        }

        public static Transform EnsureVisualChild(GameObject root)
        {
            Transform visualTransform = root.transform.Find("Visual");
            if (visualTransform == null)
            {
                var visualObject = new GameObject("Visual");
                visualTransform = visualObject.transform;
                visualTransform.SetParent(root.transform, false);
            }

            SpriteRenderer rootRenderer = root.GetComponent<SpriteRenderer>();
            SpriteRenderer renderer = visualTransform.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = visualTransform.gameObject.AddComponent<SpriteRenderer>();
            if (rootRenderer != null && rootRenderer != renderer)
            {
                EditorUtility.CopySerialized(rootRenderer, renderer);
                Object.DestroyImmediate(rootRenderer, true);
            }
            return visualTransform;
        }

        static void ConfigureBossHitReaction(GameObject root)
        {
            var reaction = root.GetComponent<CombatHitReaction>();
            if (reaction == null) reaction = root.AddComponent<CombatHitReaction>();
            var tuning = AssetDatabase.LoadAssetAtPath<SwordTuning>(SwordTuningPath);
            if (tuning != null) SetObject(reaction, "tuning", tuning);
        }

        static void BuildArenaPrefab(GameObject bossPrefab, BossDefinition definition, StringEvent started, HealthEvent health, GameEvent respawn, GameEvent defeated)
        {
            string path = PrefabPath + "/BossArena.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            var root = new GameObject("BossArena");
            var rootBody = root.AddComponent<Rigidbody2D>();
            rootBody.bodyType = RigidbodyType2D.Kinematic;
            rootBody.gravityScale = 0f;
            var arena = root.AddComponent<BossArena>();
            var entry = new GameObject("EntryTrigger") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            entry.transform.SetParent(root.transform, false);
            entry.transform.localPosition = new Vector3(-10f, 3f);
            var entryCollider = entry.AddComponent<BoxCollider2D>();
            entryCollider.isTrigger = true;
            entryCollider.size = new Vector2(2f, 6f);

            var bossInstance = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
            bossInstance.name = "Boss";
            bossInstance.transform.SetParent(root.transform, false);
            bossInstance.transform.localPosition = new Vector3(7f, 1.5f);
            // Kapılar duvar boşluğunun iç sütununda (iç alan x [-14, 14), duvarlar dışında).
            GameObject leftDoor = Door(root.transform, "LeftDoor", new Vector3(-14.5f, 1.5f));
            GameObject rightDoor = Door(root.transform, "RightDoor", new Vector3(14.5f, 1.5f));
            // Kirişler arenanın kendi objeleri: alt yüzleri zeminden 7 karo yukarıda, 4 karo geniş.
            Collider2D leftBeam = Beam(root.transform, "BeamLeft", new Vector3(-7f, 7.5f));
            Collider2D rightBeam = Beam(root.transform, "BeamRight", new Vector3(7f, 7.5f));
            leftDoor.SetActive(false);
            rightDoor.SetActive(false);
            SetObject(arena, "boss", bossInstance.GetComponent<BossBrain>());
            SetObject(bossInstance.GetComponent<BossBrain>(), "arena", arena);
            SetObject(arena, "definition", definition);
            SetObject(arena, "entryTrigger", entryCollider);
            SetObject(arena, "fightStarted", started);
            SetObject(arena, "bossHealth", health);
            SetObject(arena, "playerRespawn", respawn);
            SetObject(arena, "bossDefeated", defeated);
            SetArrayObjects(arena, "doors", new Object[] { leftDoor, rightDoor });
            SetArrayObjects(arena, "beamColliders", new Object[] { leftBeam, rightBeam });
            SetObject(arena, "arenaCamera", ArenaCamera(root.transform));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        /// <summary>Arenanın ortasına bakan sabit kamera: iç alan 28x12, lens 30x17 karo gösterir; duvarlar ve tavan kadrajda.</summary>
        static Unity.Cinemachine.CinemachineCamera ArenaCamera(Transform parent)
        {
            var cameraObject = new GameObject("ArenaCamera");
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.localPosition = new Vector3(0f, 6.5f, -10f);
            var arenaCamera = cameraObject.AddComponent<Unity.Cinemachine.CinemachineCamera>();
            arenaCamera.Lens.OrthographicSize = 8.4375f;
            arenaCamera.Priority = 10;
            cameraObject.AddComponent<Unity.Cinemachine.CinemachinePixelPerfect>();
            cameraObject.SetActive(false);
            return arenaCamera;
        }

        static Collider2D Beam(Transform parent, string name, Vector3 position)
        {
            var beam = new GameObject(name) { layer = LayerMask.NameToLayer("Ground") };
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = position;
            beam.transform.localScale = new Vector3(4f, 1f, 1f);
            beam.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var collider = beam.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            var renderer = beam.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GreySpritePath);
            renderer.color = new Color(.42f, .38f, .34f);
            return collider;
        }

        static GameObject Door(Transform parent, string name, Vector3 position)
        {
            var door = new GameObject(name) { layer = LayerMask.NameToLayer("Ground") };
            door.transform.SetParent(parent, false);
            door.transform.localPosition = position;
            door.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            door.AddComponent<BoxCollider2D>().size = new Vector2(1f, 3f);
            return door;
        }

        static void SetObject(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property != null) { property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static void SetArrayObjects(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetString(Object target, string field, string value) { var s = new SerializedObject(target); var p = s.FindProperty(field); if (p != null) { p.stringValue = value; s.ApplyModifiedPropertiesWithoutUndo(); } }
        static void SetFloat(Object target, string field, float value) { var s = new SerializedObject(target); var p = s.FindProperty(field); if (p != null) { p.floatValue = value; s.ApplyModifiedPropertiesWithoutUndo(); } }
        static void SetInt(Object target, string field, int value) { var s = new SerializedObject(target); var p = s.FindProperty(field); if (p != null) { p.intValue = value; s.ApplyModifiedPropertiesWithoutUndo(); } }
        static void SetBool(Object target, string field, bool value) { var s = new SerializedObject(target); var p = s.FindProperty(field); if (p != null) { p.boolValue = value; s.ApplyModifiedPropertiesWithoutUndo(); } }
        static void SetLayerMask(Object target, string field, LayerMask value) { var s = new SerializedObject(target); var p = s.FindProperty(field); if (p != null) { p.intValue = value.value; s.ApplyModifiedPropertiesWithoutUndo(); } }
    }
}
