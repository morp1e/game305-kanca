using Game.Hook;
using Game.Level;
using Game.CameraRig;
using Game.Editor.Sandbox;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.Editor.QA
{
    /// <summary>Hızlı görsel ve mekanik kontrolü için ortak QA sahnesini üretir.</summary>
    public static class SandboxQaFactory
    {
        const string ScenePath = "Assets/_Project/Scenes/Sandbox/Sandbox_QA.unity";
        const string PrefabRoot = "Assets/_Project/Prefabs";
        const string GreyboxRoot = "Assets/_Project/Art/Pixel/_Greybox";
        const string ChurchTiles = "Assets/_Project/Data/Levels/Themes/Tiles/church";
        const string BackgroundRoot = "Assets/_Project/Art/Painted/_Greybox";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/Necrosword/QA/Sandbox QA Kur")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new System.InvalidOperationException("Mevcut sahne kaydedilmeden Sandbox_QA kurulamadı.");

            RequireInputs();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(GreyboxRoot + "/greybox_square.png");
            Tile groundTile = AssetDatabase.LoadAssetAtPath<Tile>(GreyboxRoot + "/Tiles/tile_ground.asset");
            ThemeTile churchTile = AssetDatabase.LoadAssetAtPath<ThemeTile>(ChurchTiles + "/church_ground.asset");

            CreateBackgrounds();
            CreateGround(groundTile, churchTile);
            GameObject player = CreatePlayer();
            CreateEnemySamples();
            CreateHookTargets(square);
            CreateDummySamples();
            CreateLevelProps();
            CreateChurchTileSamples(churchTile);
            Camera camera = CreateCamera(player.transform);
            SharedSandboxSetup.Set(player.GetComponent<GrappleHook>(), ("aimCamera", camera));
            SharedSandboxSetup.Set(player.GetComponent<Game.Combat.SwordAttack>(), ("aimCamera", camera));
            SharedSandboxSetup.Set(player.GetComponent<Game.Player.PlayerArmRig>(), ("aimCamera", camera));
            CreateGlobalLight();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            Debug.Log("[SandboxQaFactory] Sandbox_QA üretildi.");
        }

        static void RequireInputs()
        {
            string[] required =
            {
                PrefabRoot + "/PlayerRig.prefab",
                PrefabRoot + "/Enemies/Walker.prefab",
                PrefabRoot + "/Enemies/Flyer.prefab",
                PrefabRoot + "/Enemies/Spitter.prefab",
                PrefabRoot + "/Enemies/Brute.prefab",
                PrefabRoot + "/Bosses/ShieldedHeavy.prefab",
                PrefabRoot + "/TrainingDummy.prefab",
                PrefabRoot + "/HeavyDummy.prefab",
                PrefabRoot + "/Crate.prefab",
                PrefabRoot + "/Environment/BreakableWall.prefab",
                PrefabRoot + "/Environment/CrumbleBlock.prefab",
                GreyboxRoot + "/greybox_square.png",
                GreyboxRoot + "/Tiles/tile_ground.asset",
                ChurchTiles + "/church_ground.asset",
                BackgroundRoot + "/bg_test_far.png",
                BackgroundRoot + "/bg_test_mid.png",
                BackgroundRoot + "/bg_test_near.png"
            };

            for (int i = 0; i < required.Length; i++)
            {
                if (AssetDatabase.LoadMainAssetAtPath(required[i]) == null)
                    throw new System.IO.FileNotFoundException("Sandbox_QA girdisi bulunamadı: " + required[i]);
            }
        }

        static GameObject CreatePlayer()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/PlayerRig.prefab");
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.name = "QA_PlayerRig";
            rig.transform.position = Vector3.zero;
            Transform player = rig.transform.Find("Player");
            if (player == null)
                throw new System.InvalidOperationException("PlayerRig prefab içinde Player bulunamadı.");
            return player.gameObject;
        }

        static void CreateGround(Tile groundTile, ThemeTile churchTile)
        {
            GameObject gridObject = new GameObject("Grid", typeof(Grid), typeof(SolidCellRegistry));
            GameObject groundObject = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D));
            groundObject.layer = GroundLayer();
            groundObject.transform.SetParent(gridObject.transform, false);
            Tilemap ground = groundObject.GetComponent<Tilemap>();
            ground.color = new Color(0.58f, 0.58f, 0.61f);

            for (int x = -22; x <= 22; x++)
                ground.SetTile(new Vector3Int(x, -8, 0), groundTile);

            Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(GreyboxRoot + "/greybox_square.png");
            GameObject playerStand = CreateBox("QA_PlayerStand", new Vector3(0f, -1.5f, 0f),
                new Vector2(3.5f, 0.5f), new Color(0.42f, 0.44f, 0.48f), square, -1);
            playerStand.layer = GroundLayer();

            GameObject nonHookableObject = new GameObject("NonHookable", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D));
            nonHookableObject.layer = GroundLayer();
            nonHookableObject.transform.SetParent(gridObject.transform, false);

            for (int x = 7; x <= 10; x++)
            for (int y = 0; y <= 2; y++)
                ground.SetTile(new Vector3Int(x, y, 0), churchTile);

            ground.RefreshAllTiles();
        }

        static void CreateEnemySamples()
        {
            CreatePrefab("Enemies/Walker", "QA_Walker", new Vector3(-17f, -7.15f, 0f));
            CreatePrefab("Enemies/Flyer", "QA_Flyer", new Vector3(-11f, -5.1f, 0f));
            CreatePrefab("Enemies/Spitter", "QA_Spitter", new Vector3(-5f, -7.15f, 0f));
            CreatePrefab("Enemies/Brute", "QA_Brute", new Vector3(5f, -7.15f, 0f));
            CreatePrefab("Bosses/ShieldedHeavy", "QA_ShieldedHeavy", new Vector3(17f, -7.15f, 0f));
            CreateLabel("Walker", new Vector3(-17f, -4.8f, 0f), 0.7f);
            CreateLabel("Flyer", new Vector3(-11f, -3.4f, 0f), 0.7f);
            CreateLabel("Spitter", new Vector3(-5f, -4.8f, 0f), 0.7f);
            CreateLabel("Brute", new Vector3(5f, -4.8f, 0f), 0.7f);
            CreateLabel("Kalkanlı Ağır", new Vector3(17f, -4.8f, 0f), 0.7f);
        }

        static void CreateHookTargets(Sprite square)
        {
            CreateHookBlock("QA_Stone", "Taş", new Vector3(-16f, 4.8f, 0f), new Vector2(2f, 1.8f), new Color(0.52f, 0.55f, 0.6f), false, square);
            CreateHookBlock("QA_Iron", "Demir", new Vector3(-9f, 4.8f, 0f), new Vector2(2f, 1.8f), new Color(0.45f, 0.56f, 0.64f), true, square);
            CreateHookBlock("QA_Wood", "Ahşap", new Vector3(-2f, 4.8f, 0f), new Vector2(2f, 1.8f), new Color(0.62f, 0.39f, 0.22f), true, square);

            GameObject heavy = CreatePrefab("HeavyDummy", "QA_HeavyTarget", new Vector3(6f, 4.5f, 0f));
            EnsurePullable(heavy, HookWeightClass.Heavy);
            GameObject light = CreatePrefab("Crate", "QA_LightTarget", new Vector3(13f, 4.5f, 0f));
            EnsurePullable(light, HookWeightClass.Light);
            CreateLabel("Heavy", new Vector3(6f, 6.8f, 0f), 0.7f);
            CreateLabel("Light", new Vector3(13f, 6.8f, 0f), 0.7f);
        }

        static void CreateDummySamples()
        {
            CreatePrefab("TrainingDummy", "QA_TrainingDummy", new Vector3(-14f, -1.8f, 0f));
            CreatePrefab("HeavyDummy", "QA_HeavyDummy", new Vector3(-9f, -1.8f, 0f));
            CreateLabel("Manken", new Vector3(-14f, 0.5f, 0f), 0.65f);
            CreateLabel("Ağır manken", new Vector3(-9f, 0.5f, 0f), 0.65f);
        }

        static void CreateLevelProps()
        {
            CreatePrefab("Environment/BreakableWall", "QA_BreakableWall", new Vector3(-2.5f, -2.4f, 0f));
            CreatePrefab("Environment/CrumbleBlock", "QA_CrumbleBlock", new Vector3(2f, -2.4f, 0f));
            CreateLabel("Kırılabilir duvar", new Vector3(-2.5f, -0.8f, 0f), 0.6f);
            CreateLabel("Çöken blok", new Vector3(2f, -0.8f, 0f), 0.6f);
        }

        static void CreateChurchTileSamples(ThemeTile unusedTile)
        {
            CreateLabel("Kilise karosu: iç dolgu, kenar, köşe", new Vector3(9f, 3.7f, 0f), 0.58f);
        }

        static void CreateBackgrounds()
        {
            string[] names = { "Far", "Mid", "Near" };
            float[] alpha = { 1f, 0.32f, 0.22f };
            float[] depth = { 9f, 8f, 7f };
            float[] factor = { 0.9f, 0.6f, 0.3f };
            for (int i = 0; i < names.Length; i++)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundRoot + "/bg_test_" + names[i].ToLowerInvariant() + ".png");
                GameObject background = new GameObject("Background_" + names[i]);
                background.transform.position = new Vector3(0f, 0f, depth[i]);
                background.transform.localScale = new Vector3(2.8f, 3f, 1f);
                SpriteRenderer renderer = background.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = new Color(1f, 1f, 1f, alpha[i]);
                renderer.sortingOrder = -100 + i;
                ParallaxLayer parallax = background.AddComponent<ParallaxLayer>();
                parallax.Configure(null, new Vector2(factor[i], factor[i]), false, 0f, 0.5f, 0f);
            }
        }

        static Camera CreateCamera(Transform player)
        {
            GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 12f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.04f, 0.08f);
            CinemachineBrain brain = cameraObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);

            GameObject followObject = new GameObject("CM_QA_Follow");
            CinemachineCamera virtualCamera = followObject.AddComponent<CinemachineCamera>();
            virtualCamera.Follow = player;
            virtualCamera.Lens.OrthographicSize = 12f;
            CinemachinePositionComposer composer = followObject.AddComponent<CinemachinePositionComposer>();
            composer.Damping = Vector3.zero;
            composer.Composition.DeadZone = new ScreenComposerSettings.DeadZoneSettings
            {
                Enabled = false,
                Size = Vector2.zero
            };
            return camera;
        }

        static void CreateGlobalLight()
        {
            Light2D light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        static GameObject CreateHookBlock(string name, string label, Vector3 position, Vector2 size, Color color, bool nonHookable, Sprite sprite)
        {
            GameObject block = CreateBox(name, position, size, color, sprite, -1);
            block.layer = GroundLayer();
            if (nonHookable) block.AddComponent<NonHookable>();
            CreateLabel(label, position + Vector3.up * (size.y * 0.5f + 0.7f), 0.7f);
            return block;
        }

        static GameObject CreateBox(string name, Vector3 position, Vector2 size, Color color, Sprite sprite, int order)
        {
            GameObject box = new GameObject(name);
            box.transform.position = position;
            box.transform.localScale = new Vector3(size.x, size.y, 1f);
            box.layer = GroundLayer();
            box.AddComponent<BoxCollider2D>();
            SpriteRenderer renderer = box.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return box;
        }

        static GameObject CreatePrefab(string relativePath, string name, Vector3 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/" + relativePath + ".prefab");
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.position = position;
            return instance;
        }

        static void EnsurePullable(GameObject target, HookWeightClass weight)
        {
            HookPullable pullable = target.GetComponentInChildren<HookPullable>(true);
            if (pullable == null) pullable = target.AddComponent<HookPullable>();
            SerializedObject serialized = new SerializedObject(pullable);
            SerializedProperty weightProperty = serialized.FindProperty("weightClass");
            if (weightProperty != null) weightProperty.enumValueIndex = (int)weight;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CreateLabel(string text, Vector3 position, float fontSize)
        {
            GameObject labelObject = new GameObject("Label_" + text);
            labelObject.transform.position = position;
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.96f, 0.94f, 0.88f);
            label.sortingOrder = 50;
            label.rectTransform.sizeDelta = new Vector2(5f, 1f);
        }

        static int GroundLayer()
        {
            int layer = LayerMask.NameToLayer("Ground");
            return layer < 0 ? 0 : layer;
        }
    }
}
