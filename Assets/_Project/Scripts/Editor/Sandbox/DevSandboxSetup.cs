using System.Collections.Generic;
using Game.CameraRig;
using Game.Core;
using Game.DebugTools;
using Game.Dialogue;
using Game.Hook;
using Game.Level;
using Game.Player;
using Game.Visual;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.Editor.Sandbox
{
    /// <summary>Düşmanları, boss arenasını ve animasyon setlerini topluca denemek için sahne üretir.</summary>
    public static class DevSandboxSetup
    {
        const string ScenePath = "Assets/_Project/Scenes/Sandbox/Sandbox_Dev.unity";
        const string PrefabRoot = "Assets/_Project/Prefabs";
        const string VisualRoot = "Assets/_Project/Data/Visual";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        static readonly string[] EnemyNames = { "Walker", "Flyer", "Spitter", "Brute" };
        static readonly string[] GalleryNames = { "Player", "Walker", "Flyer", "Spitter", "Brute", "Boss" };

        [MenuItem("Tools/Necrosword/Content/Dev Sandbox Kur")]
        public static void Build()
        {
            List<string> missing = FindMissingInputs();
            if (missing.Count > 0)
            {
                Debug.LogError("[DevSandboxSetup] Gerekli prefab veya animasyon setleri bulunamadı: " +
                    string.Join(", ", missing) + ". Önce Tools/Necrosword/Content/Build All Content çalıştırılmalı.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/PlayerRig.prefab");
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.position = new Vector3(2f, 2f, 0f);
            GameObject playerObject = rig.transform.Find("Player").gameObject;
            PlayerMotor motor = playerObject.GetComponent<PlayerMotor>();

            CreateFloor();
            CreateSections();
            SharedSandboxSetup.InstantiatePrefab("Checkpoint", new Vector3(2f, 1.5f, 0f));
            SharedSandboxSetup.InstantiatePrefab("TrainingDummy", new Vector3(7f, 2f, 0f));
            CreateEnemySamples();
            CreateBossArena();
            CreateAnimationGallery();

            CameraTuning cameraTuning = SharedSandboxSetup.GetCameraTuning();
            FloatEvent trauma = SharedSandboxSetup.GetTraumaEvent();
            AssetDatabase.SaveAssets();
            Camera camera = SharedSandboxSetup.CreateCamera(playerObject.transform, cameraTuning, trauma);
            SharedSandboxSetup.Set(playerObject.GetComponent<GrappleHook>(), ("aimCamera", camera));
            SharedSandboxSetup.Set(playerObject.GetComponent<Game.Combat.SwordAttack>(), ("aimCamera", camera));
            SharedSandboxSetup.Set(playerObject.GetComponent<PlayerArmRig>(), ("aimCamera", camera));
            SharedSandboxSetup.CreateHud(motor, playerObject.GetComponent<GrappleHook>(),
                playerObject.GetComponent<RespawnController>(), playerObject.GetComponent<SwordVoice>());
            SharedSandboxSetup.CreateGlobalLight();
            ConfigurePanel(playerObject);

            EditorSceneManager.SaveScene(scene, ScenePath);
            SharedSandboxSetup.EnsureBuildScene(ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = playerObject;
            Debug.Log("[DevSandboxSetup] Sandbox_Dev sıfırdan kuruldu.");
        }

        static List<string> FindMissingInputs()
        {
            var missing = new List<string>();
            RequirePrefab("PlayerRig", missing);
            RequirePrefab("TrainingDummy", missing);
            RequirePrefab("Checkpoint", missing);
            foreach (string name in EnemyNames) RequirePrefab("Enemies/" + name, missing);
            RequirePrefab("Bosses/BossArena", missing);
            RequirePrefab("Bosses/ChainedWarden", missing);
            foreach (string name in GalleryNames)
                if (AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(VisualRoot + "/" + name + ".asset") == null)
                    missing.Add(VisualRoot + "/" + name + ".asset");
            return missing;
        }

        static void RequirePrefab(string relativePath, List<string> missing)
        {
            string path = PrefabRoot + "/" + relativePath + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) missing.Add(path);
        }

        static void CreateFloor()
        {
            GameObject gridObject = new GameObject("Grid");
            gridObject.AddComponent<Grid>();
            GameObject ground = new GameObject("WideGround", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D));
            ground.layer = LayerMask.NameToLayer("Ground");
            ground.transform.SetParent(gridObject.transform, false);
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>("Assets/_Project/Art/Pixel/_Greybox/Tiles/tile_ground.asset");
            Tilemap map = ground.GetComponent<Tilemap>();
            map.color = new Color(0.42f, 0.44f, 0.48f);
            for (int x = -5; x < 118; x++) map.SetTile(new Vector3Int(x, -1, 0), tile);
        }

        static void CreateSections()
        {
            float[] boundaries = { 14f, 30f, 46f, 62f, 78f };
            for (int i = 0; i < boundaries.Length; i++)
            {
                CreateSolid("SectionWall_" + i, new Vector2(boundaries[i], 1.1f), new Vector2(0.8f, 2.2f));
                CreateSolid("HookableHeader_" + i, new Vector2(boundaries[i] + 2.8f, 6.2f), new Vector2(4.8f, 0.7f));
            }

            CreateLabel("TRAINING", new Vector3(5f, 6.2f, 0f));
            CreateLabel("WALKER", new Vector3(22f, 4.8f, 0f));
            CreateLabel("FLYER", new Vector3(38f, 4.8f, 0f));
            CreateLabel("SPITTER", new Vector3(54f, 4.8f, 0f));
            CreateLabel("BRUTE", new Vector3(70f, 4.8f, 0f));
            CreateLabel("CHAINED WARDEN", new Vector3(99f, 4.8f, 0f));
        }

        static void CreateEnemySamples()
        {
            float[] positions = { 21f, 37f, 53f, 69f };
            for (int i = 0; i < EnemyNames.Length; i++)
                SharedSandboxSetup.InstantiatePrefab("Enemies/" + EnemyNames[i], new Vector3(positions[i], 2f, 0f));
        }

        static void CreateBossArena()
        {
            // BossArena prefabi giriş tetikleyicisini, kapıları, kirişi ve boss referanslarını kendi içinde kurar.
            SharedSandboxSetup.InstantiatePrefab("Bosses/BossArena", new Vector3(99f, 0f, 0f));
        }

        static void CreateAnimationGallery()
        {
            float[] positions = { 5f, 21f, 37f, 53f, 69f, 99f };
            for (int i = 0; i < GalleryNames.Length; i++)
            {
                CreateSolid("GalleryPlatform_" + GalleryNames[i], new Vector2(positions[i], 7.7f), new Vector2(4.5f, 0.5f));
                GameObject stand = new GameObject("AnimGallery_" + GalleryNames[i]);
                stand.transform.position = new Vector3(positions[i], 8f, 0f);
                SpriteAnimSet set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(VisualRoot + "/" + GalleryNames[i] + ".asset");

                GameObject visual = new GameObject("Visual");
                visual.transform.SetParent(stand.transform, false);
                GameObject spriteObject = new GameObject("Sprite");
                spriteObject.transform.SetParent(visual.transform, false);
                SpriteRenderer renderer = spriteObject.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = 10;
                SpriteAnimPlayer player = visual.AddComponent<SpriteAnimPlayer>();
                SharedSandboxSetup.Set(player, ("set", set), ("spriteRenderer", renderer));

                AnimGalleryStand gallery = stand.AddComponent<AnimGalleryStand>();
                TMP_Text label = CreateLabel("", new Vector3(positions[i], 9.6f, 0f));
                SharedSandboxSetup.Set(gallery, ("set", set), ("player", player), ("label", label));
            }
        }

        static TMP_Text CreateLabel(string text, Vector3 position)
        {
            GameObject labelObject = new GameObject(string.IsNullOrEmpty(text) ? "GalleryLabel" : "Label_" + text);
            labelObject.transform.position = position;
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            label.text = text;
            label.fontSize = 2.4f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.sortingOrder = 20;
            return label;
        }

        static GameObject CreateSolid(string name, Vector2 position, Vector2 size)
        {
            GameObject solid = new GameObject(name);
            solid.transform.position = position;
            solid.transform.localScale = new Vector3(size.x, size.y, 1f);
            solid.layer = LayerMask.NameToLayer("Ground");
            BoxCollider2D collider = solid.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Pixel/_Greybox/greybox_square.png");
            if (sprite != null)
            {
                SpriteRenderer renderer = solid.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = new Color(0.38f, 0.4f, 0.44f);
                renderer.sortingOrder = -1;
            }
            return solid;
        }

        static void ConfigurePanel(GameObject playerObject)
        {
            DevSandboxPanel panel = new GameObject("DevSandboxPanel").AddComponent<DevSandboxPanel>();
            SerializedObject serialized = new SerializedObject(panel);
            serialized.FindProperty("player").objectReferenceValue = playerObject.GetComponent<PlayerMotor>();
            serialized.FindProperty("playerHealth").objectReferenceValue = playerObject.GetComponent<Game.Player.PlayerHealth>();
            SerializedProperty prefabs = serialized.FindProperty("spawnPrefabs");
            prefabs.arraySize = 5;
            for (int i = 0; i < EnemyNames.Length; i++)
                prefabs.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/Enemies/" + EnemyNames[i] + ".prefab");
            prefabs.GetArrayElementAtIndex(4).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/Bosses/ChainedWarden.prefab");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
