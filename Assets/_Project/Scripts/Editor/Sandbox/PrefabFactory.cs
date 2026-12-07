using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Combat;
using Game.Dialogue;
using Game.Editor.Import;
using Game.Feedback;
using Game.Hook;
using Game.Input;
using Game.Level;
using Game.Player;
using Game.Visual;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Game.Editor.Sandbox
{
    /// <summary>Greybox oynanış prefab'larını ve başlangıç olay asset'lerini üretir.</summary>
    public static class PrefabFactory
    {
        const string Root = "Assets/_Project";
        const string PrefabDir = Root + "/Prefabs";
        const string DataDir = Root + "/Data";
        const string PixelDir = Root + "/Art/Pixel/_Greybox";
        const string SparkMaterialPath = Root + "/Art/Materials/Mat_SwordSpark.mat";
        const string ChainSpritePath = Root + "/Art/Pixel/prop_chain.aseprite";
        const string ChurchSpikeSpritePath = Root + "/Art/Environment/Level/church_iron_spikes.png";
        const string ChurchCheckpointSpritePath = Root + "/Art/Environment/Level/church_checkpoint_shrine.png";
        static readonly string[] TeamVisualSheets =
        {
            Root + "/Art/Characters/John/john-sheet.png",
            Root + "/Art/Enemies/Banshee/banshee-sheet.png",
            Root + "/Art/Enemies/KanMuridi/kan-muridi-sheet.png",
            Root + "/Art/Enemies/KanMuridi/kan-kuresi-sheet.png"
        };

        [MenuItem("Tools/Necrosword/Content/Prefabları Üret")]
        public static void BuildMenu()
        {
            PrepareTeamVisualSheets();
            SpriteAnimSetBuilder.BuildFromMenu();
            var movement = AssetDatabase.LoadAssetAtPath<PlayerMovementTuning>(DataDir + "/Tuning/PlayerMovementTuning.asset");
            var hook = AssetDatabase.LoadAssetAtPath<GrappleHookTuning>(DataDir + "/Tuning/GrappleHookTuning.asset");
            var armTuning = Tuning(DataDir + "/Tuning/PlayerRigTuning.asset");
            Build(movement, hook, armTuning);
        }

        internal static void PrepareTeamVisualSheets()
        {
            foreach (string path in TeamVisualSheets)
            {
                string sidecarPath = SpriteSheetSidecar.ResolvePath(path);
                if (!File.Exists(path) || !File.Exists(sidecarPath) ||
                    !SpriteSheetSidecar.TryParse(File.ReadAllText(sidecarPath), out SpriteSheetSidecar sidecar))
                {
                    Debug.LogError("Ekip sprite sheet'i veya slice JSON bulunamadı: " + path);
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.GetSourceTextureWidthAndHeight(out int textureWidth, out int textureHeight);
                int maxSize = PixelSpriteImporter.RequiredMaxTextureSize(textureWidth, textureHeight);
                bool settingsChanged = importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Multiple ||
                    !Mathf.Approximately(importer.spritePixelsPerUnit, sidecar.ppu) ||
                    importer.filterMode != FilterMode.Point ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    importer.mipmapEnabled || !importer.alphaIsTransparency || importer.maxTextureSize != maxSize;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = sidecar.ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = maxSize;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(sidecar.pivot[0], sidecar.pivot[1]);
                importer.SetTextureSettings(settings);
                if (settingsChanged) importer.SaveAndReimport();

                importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.GetSourceTextureWidthAndHeight(out textureWidth, out textureHeight);
                var factories = new SpriteDataProviderFactories();
                factories.Init();
                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                var existingIds = new Dictionary<string, GUID>();
                foreach (SpriteRect existing in provider.GetSpriteRects()) existingIds[existing.name] = existing.spriteID;
                var rects = new List<SpriteRect>(sidecar.frames);
                int columns = PixelSpriteImporter.SpriteSheetGrid.CalculateColumns(
                    textureWidth, sidecar.frameWidth, sidecar.columns);
                string baseName = Path.GetFileNameWithoutExtension(path);
                for (int frame = 0; frame < sidecar.frames; frame++)
                {
                    if (!PixelSpriteImporter.SpriteSheetGrid.TryGetFrameRect(textureWidth, textureHeight,
                        sidecar.frameWidth, sidecar.frameHeight, columns, frame, out Rect rect)) continue;
                    string spriteName = baseName + "_" + frame;
                    rects.Add(new SpriteRect
                    {
                        name = spriteName,
                        rect = rect,
                        pivot = sidecar.PivotForFrame(frame, sidecar.pivot[0], sidecar.pivot[1]),
                        alignment = SpriteAlignment.Custom,
                        spriteID = existingIds.TryGetValue(spriteName, out GUID spriteId) ? spriteId : GUID.Generate()
                    });
                }

                if (rects.Count != sidecar.frames)
                {
                    Debug.LogError("Ekip sprite sheet'i sidecar kare sayısıyla eşleşmiyor: " + path);
                    continue;
                }
                provider.SetSpriteRects(rects.ToArray());
                provider.Apply();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                int importedFrames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
                if (importedFrames != sidecar.frames)
                    Debug.LogError("Ekip sprite sheet'i beklenen kare sayısıyla içe aktarılmadı: " + path);
            }
        }

        public static void Build(PlayerMovementTuning movement, GrappleHookTuning tuning, PlayerRigTuning armTuning)
        {
            EnsureFolder(PrefabDir); EnsureFolder(DataDir + "/Events"); EnsureFolder(DataDir + "/Dialogue");
            EnsureFolder(DataDir + "/Tuning");
            EnsureFolder(Root + "/Art/Materials");
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(PixelDir + "/greybox_square.png");
            var churchSpikes = LoadChurchPixelSprite(ChurchSpikeSpritePath);
            var churchCheckpoint = LoadChurchPixelSprite(ChurchCheckpointSpritePath);
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(PixelDir + "/greybox_circle.png");
            var death = Event<GameEvent>(DataDir + "/Events/Event_PlayerDeath.asset");
            var respawn = Event<GameEvent>(DataDir + "/Events/Event_PlayerRespawn.asset");
            var healthEvent = Event<HealthEvent>(DataDir + "/Events/Event_PlayerHealth.asset");
            var damagedEvent = Event<GameEvent>(DataDir + "/Events/Event_PlayerDamaged.asset");
            var kick = Event<Vector2Event>(DataDir + "/Events/Event_CameraKick.asset");
            var lines = Event<SwordLineSet>(DataDir + "/Dialogue/SwordLines.asset");
            var trauma = AssetDatabase.LoadAssetAtPath<FloatEvent>(DataDir + "/Events/Event_CameraTrauma.asset");
            var swordTuning = Event<SwordTuning>(DataDir + "/Tuning/SwordTuning.asset");
            var sparkMaterial = GetOrCreateSparkMaterial();
            SetIfEmpty(swordTuning,
                ("slash1Audio", AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Placeholder/sfx_sword_slash1.wav")),
                ("slash2Audio", AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Placeholder/sfx_sword_slash2.wav")),
                ("slash3Audio", AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Placeholder/sfx_sword_slash3.wav")),
                ("hitAudio", AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Placeholder/sfx_sword_hit.wav")),
                ("finisherHitAudio", AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Placeholder/sfx_sword_finisher.wav")),
                ("killAudio", AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/Placeholder/sfx_sword_kill.wav")),
                ("sparkMaterial", sparkMaterial));
            if (swordTuning.sparkMaterial != null) sparkMaterial = swordTuning.sparkMaterial;
            EditorUtility.SetDirty(swordTuning);
            var dummyTuning = Event<TrainingDummyTuning>(DataDir + "/Tuning/TrainingDummyTuning.asset");
            var healthTuning = Event<PlayerHealthTuning>(DataDir + "/Tuning/PlayerHealthTuning.asset");
            lines.EnsureCombatCues(); EditorUtility.SetDirty(lines);
            var rig = new GameObject("PlayerRig");
            if (armTuning == null) armTuning = Tuning(DataDir + "/Tuning/PlayerRigTuning.asset");
            var player = CreatePlayer(square, movement, tuning, armTuning, trauma, healthTuning, healthEvent, damagedEvent, swordTuning, kick);
            player.transform.SetParent(rig.transform, false);
            player.transform.localPosition = Vector3.zero;
            // Kanca görselleri Player.prefab içinde kalmalı; rig dışındaki referans Player kaydında null olur.
            var hookVisual = CreateHookVisual(square); hookVisual.transform.SetParent(player.transform, false);
            var reticle = CreateReticle(circle); reticle.transform.SetParent(player.transform, false);
            var hook = player.GetComponent<GrappleHook>();
            Set(hook, ("hookVisual", hookVisual.transform), ("reticle", reticle.transform));
            Set(hook, ("aimCamera", null));
            var respawnController = player.AddComponent<RespawnController>();
            Set(respawnController, ("motor", player.GetComponent<PlayerMotor>()), ("deathEvent", death), ("respawnEvent", respawn));
            SetOptional(respawnController, "visual", player.transform.Find("Visual").gameObject);
            var feedback = player.AddComponent<HookFeedback>();
            Set(feedback, ("hook", hook), ("hookVisual", hookVisual.transform), ("kickEvent", kick));
            ConfigureHookAimIcons(feedback);
            var chain = player.GetComponent<GrappleChainVisual>();
            if (chain == null) chain = player.AddComponent<GrappleChainVisual>();
            var armRig = player.GetComponent<PlayerArmRig>();
            var chainSerialized = new SerializedObject(chain);
            chainSerialized.FindProperty("hook").objectReferenceValue = hook;
            chainSerialized.FindProperty("startAnchor").objectReferenceValue = armRig.HookHandTip;
            chainSerialized.FindProperty("endAnchor").objectReferenceValue = hookVisual.transform;
            chainSerialized.FindProperty("linkSprite").objectReferenceValue = FirstSprite(ChainSpritePath);
            chainSerialized.FindProperty("sortingOrderOffset").intValue = -1;
            chainSerialized.ApplyModifiedPropertiesWithoutUndo();
            var voice = player.AddComponent<SwordVoice>();
            var voiceEvents = player.AddComponent<SwordVoiceEvents>();
            Set(voice, ("lines", lines), ("hook", hook), ("swordEvents", voiceEvents), ("hookVisual", hookVisual.transform), ("deathEvent", death), ("respawnEvent", respawn));
            var attack = player.AddComponent<SwordAttack>();
            player.AddComponent<HitstopService>();
            bool hasPlayerVisualSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(DataDir + "/Visual/Player.asset") != null;
            var swordVisualObject = new GameObject("SwordVisual"); swordVisualObject.transform.SetParent(player.transform, false);
            swordVisualObject.AddComponent<MeshFilter>(); swordVisualObject.AddComponent<MeshRenderer>();
            var spriteVisualObject = new GameObject("SpriteVisual"); spriteVisualObject.transform.SetParent(swordVisualObject.transform, false);
            var swordSpriteRenderer = spriteVisualObject.AddComponent<SpriteRenderer>();
            var swordAnimator = spriteVisualObject.AddComponent<Animator>();
            var sparkObject = new GameObject("HitSparks"); sparkObject.transform.SetParent(swordVisualObject.transform, false);
            var sparkSystem = sparkObject.AddComponent<ParticleSystem>();
            var sparkRenderer = sparkObject.GetComponent<ParticleSystemRenderer>();
            if (sparkRenderer != null) sparkRenderer.sharedMaterial = sparkMaterial;
            var swordVisual = swordVisualObject.AddComponent<SwordVisual>();
            Set(swordVisual, ("tuning", swordTuning), ("sparkMaterial", sparkMaterial), ("spriteRenderer", swordSpriteRenderer), ("animator", swordAnimator), ("spark", sparkSystem));
            Set(swordVisual, "hideBladeSprite", hasPlayerVisualSet);
            Set(attack, ("tuning", swordTuning), ("input", player.GetComponent<PlayerInputReader>()), ("armRig", player.GetComponent<PlayerArmRig>()), ("body", player.GetComponent<PlayerMotor>()), ("traumaEvent", trauma), ("kickEvent", kick), ("voiceEvents", voiceEvents));
            SavePrefab(player, PrefabDir + "/Player.prefab");
            SavePrefab(rig, PrefabDir + "/PlayerRig.prefab");
            UnityEngine.Object.DestroyImmediate(rig);

            CreateHazardPrefab(churchSpikes);
            CreateCheckpointPrefab(churchCheckpoint);
            CreateTargetPrefab(square, "TrainingDummy", true, false, dummyTuning, swordTuning);
            CreateTargetPrefab(square, "HeavyDummy", true, true, dummyTuning, swordTuning);
            CreateTargetPrefab(square, "Crate", false, false, dummyTuning, swordTuning);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static GameObject CreatePlayer(Sprite sprite, PlayerMovementTuning movement, GrappleHookTuning tuning, PlayerRigTuning armTuning, FloatEvent trauma, PlayerHealthTuning healthTuning, HealthEvent healthEvent, GameEvent damagedEvent, SwordTuning swordTuning, Vector2Event kick)
        {
            var player = new GameObject("Player"); player.layer = LayerMask.NameToLayer("Player");
            var rb = player.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Dynamic; rb.gravityScale = 0f; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var capsule = player.AddComponent<CapsuleCollider2D>(); capsule.direction = CapsuleDirection2D.Vertical; capsule.size = new Vector2(.8f, 1.9f);
            var input = player.AddComponent<PlayerInputReader>(); var motor = player.AddComponent<PlayerMotor>(); var hook = player.AddComponent<GrappleHook>();
            var health = player.AddComponent<PlayerHealth>();
            var visualRoot = new GameObject("Visual"); visualRoot.transform.SetParent(player.transform, false);
            var playerVisualSet = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(DataDir + "/Visual/Player.asset");
            visualRoot.transform.localPosition = playerVisualSet != null ? new Vector3(0f, -0.95f, 0f) : Vector3.zero;
            var bodyRenderer = visualRoot.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = sprite;
            if (playerVisualSet == null)
            {
                bodyRenderer.drawMode = SpriteDrawMode.Sliced;
                bodyRenderer.size = new Vector2(1f, 2f);
            }
            else
            {
                bodyRenderer.drawMode = SpriteDrawMode.Simple;
                bodyRenderer.size = Vector2.zero;
            }
            Transform bodyTransform = visualRoot.transform;
            var animPlayer = visualRoot.AddComponent<SpriteAnimPlayer>();
            Set(animPlayer, ("spriteRenderer", bodyRenderer));
            if (playerVisualSet != null) Set(animPlayer, ("set", playerVisualSet));
            visualRoot.AddComponent<PlayerAnimDriver>();
            var animDriver = visualRoot.GetComponent<PlayerAnimDriver>();
            var aimCenter = new GameObject("AimCenter").transform; aimCenter.SetParent(player.transform, false);
            var hookArm = CreateArm("HookArm", sprite, new Color(.25f, .85f, .95f), armTuning.armLength);
            hookArm.transform.SetParent(visualRoot.transform, false);
            var swordArm = CreateArm("SwordArm", sprite, new Color(1f, .72f, .22f), armTuning.armLength);
            swordArm.transform.SetParent(visualRoot.transform, false);
            ConfigureArmSpriteVisibility(hookArm, swordArm, playerVisualSet != null);
            var armRig = player.AddComponent<PlayerArmRig>();
            Set(armRig, ("tuning", armTuning), ("bodySprite", bodyTransform), ("aimCenter", aimCenter), ("hookArmPivot", hookArm.transform), ("swordArmPivot", swordArm.transform), ("input", input));
            Set(armRig, "useHookHandOffset", playerVisualSet != null);
            Set(animDriver, ("motor", motor), ("health", health), ("armRig", armRig), ("animPlayer", animPlayer));
            Set(motor, ("tuning", movement), ("input", input), ("armRig", armRig));
            Set(hook, ("tuning", tuning), ("input", input), ("body", motor), ("armRig", armRig), ("traumaEvent", trauma));
            Set(health, ("tuning", healthTuning), ("healthEvent", healthEvent), ("damagedEvent", damagedEvent), ("traumaEvent", trauma));
            SetOptional(health, "visual", visualRoot);
            return player;
        }

        static GameObject CreateArm(string name, Sprite sprite, Color color, float length)
        {
            var pivot = new GameObject(name);
            var arm = new GameObject("Sprite"); arm.transform.SetParent(pivot.transform, false); arm.transform.localPosition = new Vector3(length * .5f, 0f, 0f); arm.transform.localScale = new Vector3(length, .2f, 1f);
            var renderer = arm.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = color;
            var hand = new GameObject("HandTip"); hand.transform.SetParent(pivot.transform, false); hand.transform.localPosition = new Vector3(length, 0f, 0f);
            return pivot;
        }

        internal static void ConfigureArmSpriteVisibility(GameObject hookArm, GameObject swordArm, bool hasBodySet)
        {
            bool visible = !hasBodySet;
            SpriteRenderer hookRenderer = hookArm != null ? hookArm.GetComponentInChildren<SpriteRenderer>() : null;
            SpriteRenderer swordRenderer = swordArm != null ? swordArm.GetComponentInChildren<SpriteRenderer>() : null;
            if (hookRenderer != null) hookRenderer.enabled = visible;
            if (swordRenderer != null) swordRenderer.enabled = visible;
        }

        static GameObject CreateHookVisual(Sprite sprite)
        {
            var hook = new GameObject("GrappleHook");
            var visual = new GameObject("Visual"); visual.transform.SetParent(hook.transform, false); visual.transform.localScale = new Vector3(1.2f, .25f, 1);
            visual.AddComponent<SpriteRenderer>().sprite = sprite;
            return hook;
        }

        static GameObject CreateReticle(Sprite sprite)
        {
            var reticle = new GameObject("Reticle"); var renderer = reticle.AddComponent<SpriteRenderer>(); renderer.sprite = sprite;
            renderer.sortingLayerName = "UI_World"; reticle.transform.localScale = Vector3.one * .5f; return reticle;
        }

        static void ConfigureHookAimIcons(HookFeedback feedback)
        {
            const string iconDir = Root + "/Art/UI/HookAim";
            string[] names = { "hookable", "nonhookable", "heavy", "light", "none", "out_of_range" };
            var serialized = new SerializedObject(feedback);
            var icons = serialized.FindProperty("tuning").FindPropertyRelative("icons");
            icons.arraySize = names.Length;
            for (var i = 0; i < names.Length; i++)
            {
                var path = iconDir + "/" + names[i] + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && (importer.textureType != TextureImporterType.Sprite ||
                    importer.filterMode != FilterMode.Point || importer.spritePixelsPerUnit != 16f))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.filterMode = FilterMode.Point;
                    importer.spritePixelsPerUnit = 16f;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                serialized.FindProperty("tuning").FindPropertyRelative("icons").GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CreateHazardPrefab(Sprite sprite)
        {
            var go = new GameObject("Hazard_Spikes"); go.layer = LayerMask.NameToLayer("Hazard");
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = Color.white;
            var collider = go.AddComponent<BoxCollider2D>(); collider.isTrigger = true; collider.size = new Vector2(1, .5f); collider.offset = new Vector2(0f, .5f);
            go.AddComponent<Hazard>(); SavePrefab(go, PrefabDir + "/Hazard_Spikes.prefab"); UnityEngine.Object.DestroyImmediate(go);
        }

        static void CreateCheckpointPrefab(Sprite sprite)
        {
            var go = new GameObject("Checkpoint");
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = Color.white;
            var collider = go.AddComponent<BoxCollider2D>(); collider.isTrigger = true; collider.size = new Vector2(1, 3); collider.offset = new Vector2(0f, .5f);
            go.AddComponent<Checkpoint>(); SavePrefab(go, PrefabDir + "/Checkpoint.prefab"); UnityEngine.Object.DestroyImmediate(go);
        }

        static Sprite LoadChurchPixelSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Kilise piksel sprite'ı bulunamadı: " + path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool changed = importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(importer.spritePixelsPerUnit, 16f) ||
                importer.filterMode != FilterMode.Point ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp ||
                settings.spriteMeshType != SpriteMeshType.FullRect;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Kilise piksel sprite'ı içe aktarılamadı: " + path);
            return sprite;
        }

        static void CreateTargetPrefab(Sprite sprite, string name, bool damageable, bool heavy, TrainingDummyTuning dummyTuning, SwordTuning swordTuning)
        {
            var go = new GameObject(name) { layer = damageable ? LayerMask.NameToLayer("Enemy") : 0 };
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite;
            renderer.color = name == "Crate" ? new Color(.58f, .42f, .28f) : heavy ? new Color(.45f, .55f, .62f) : new Color(.75f, .48f, .42f);
            go.transform.localScale = name == "Crate" ? new Vector3(1.1f, 1.1f, 1f) : heavy ? new Vector3(1.5f, 2f, 1f) : new Vector3(1f, 1.6f, 1f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0f; rb.bodyType = heavy ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
            if (heavy) rb.mass = 100f;
            go.AddComponent<BoxCollider2D>();
            var pullable = go.AddComponent<HookPullable>();
            var serialized = new SerializedObject(pullable);
            serialized.FindProperty("weightClass").enumValueIndex = heavy ? 1 : 0;
            serialized.FindProperty("body").objectReferenceValue = rb;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (damageable)
            {
                go.AddComponent<CombatHitReaction>();
                var dummy = go.AddComponent<TrainingDummy>();
                var dummySerialized = new SerializedObject(dummy); dummySerialized.FindProperty("tuning").objectReferenceValue = dummyTuning; dummySerialized.ApplyModifiedPropertiesWithoutUndo();
                var reaction = new SerializedObject(go.GetComponent<CombatHitReaction>()); reaction.FindProperty("tuning").objectReferenceValue = swordTuning; reaction.ApplyModifiedPropertiesWithoutUndo();
            }
            SavePrefab(go, PrefabDir + "/" + name + ".prefab"); UnityEngine.Object.DestroyImmediate(go);
        }

        static T Event<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }

        static PlayerRigTuning Tuning(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<PlayerRigTuning>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<PlayerRigTuning>();
                AssetDatabase.CreateAsset(asset, path);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static void SavePrefab(GameObject go, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(go, path);
        }

        static void Set(UnityEngine.Object target, params (string name, UnityEngine.Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach (var pair in values)
            {
                var property = serialized.FindProperty(pair.name);
                if (property == null) { Debug.LogWarning($"[PrefabFactory] {target.GetType().Name}.{pair.name} alanı bulunamadı."); continue; }
                property.objectReferenceValue = pair.value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetOptional(UnityEngine.Object target, string name, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(name);
            if (property != null) { property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static void Set(UnityEngine.Object target, string name, bool value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(name);
            if (property != null) { property.boolValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static Sprite FirstSprite(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite) return sprite;
            return null;
        }

        static void SetIfEmpty(UnityEngine.Object target, params (string name, UnityEngine.Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach (var pair in values)
            {
                var property = serialized.FindProperty(pair.name);
                if (property != null && property.objectReferenceValue == null && pair.value != null)
                    property.objectReferenceValue = pair.value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material GetOrCreateSparkMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SparkMaterialPath);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null) { Debug.LogError("[PrefabFactory] URP 2D Sprite shader bulunamadı."); return null; }
            material = new Material(shader) { name = "Mat_SwordSpark" };
            AssetDatabase.CreateAsset(material, SparkMaterialPath);
            return material;
        }

        static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string part in path.Substring(7).Split('/')) { string next = current + "/" + part; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part); current = next; }
        }
    }
}
