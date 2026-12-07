using Game.Level;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.Editor.Level
{
    /// <summary>Kilise bölümünün yeni greybox öğelerini ve prefablarını üretir.</summary>
    public static class LevelPropFactory
    {
        const string ProjectRoot = "Assets/_Project";
        const string PrefabDir = ProjectRoot + "/Prefabs/Environment";
        const string ArtDir = ProjectRoot + "/Art/Environment/Level";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jersey 10 Bitmap.asset";
        const string CratePrefabPath = ProjectRoot + "/Prefabs/Crate.prefab";
        const string TrainingDummyPrefabPath = ProjectRoot + "/Prefabs/TrainingDummy.prefab";
        const string SpikePrefabPath = ProjectRoot + "/Prefabs/Hazard_Spikes.prefab";
        static readonly Vector3Int ChasmLeftLipCell = new Vector3Int(79, 11, 0);
        static readonly Vector3Int ChasmRightLipCell = new Vector3Int(88, 11, 0);

        [MenuItem("Tools/Necrosword/Content/Bolum Ogelerini Kur")]
        public static void BuildMenu()
        {
            EnsureFolder(ProjectRoot + "/Prefabs");
            EnsureFolder(PrefabDir);
            AssetDatabase.Refresh();
            Sprite crumble = LoadPixelSprite(ArtDir + "/church_crumble_block.png");
            Sprite breakableWall = LoadPixelSprite(ArtDir + "/church_cracked_wall.png");
            Sprite signBoard = LoadPixelSprite(ArtDir + "/church_stone_sign.png");
            Sprite signPost = LoadPixelSprite(ArtDir + "/church_stone_sign_post.png");
            Sprite crate = LoadPixelSprite(ArtDir + "/church_crate.png");
            Sprite spikes = LoadPixelSprite(ArtDir + "/church_iron_spikes.png");
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            BuildCrumble(crumble);
            BuildBreakableWall(breakableWall);
            BuildTutorialSign(signBoard, signPost, font);
            BuildCrate(crate);
            ApplyTrainingDummyVisual(crate);
            ApplySpikeSprite(spikes);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Applies this lane's existing church art to owned gameplay prefabs without changing their physics.</summary>
        public static void BuildArtLane()
        {
            BuildMenu();
            Game.Editor.Boss.BossFactory.ApplyChurchArenaPlatformVisuals();
            Game.Editor.Lighting.LightingFactory.ApplyWindowBeamVisuals();
            AssetDatabase.SaveAssets();
        }

        static void ApplyTrainingDummyVisual(Sprite sprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(TrainingDummyPrefabPath);
            try
            {
                SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
                if (renderer == null) throw new MissingComponentException("TrainingDummy prefabında SpriteRenderer bulunamadı.");
                renderer.sprite = sprite;
                renderer.color = Color.white;
                EditorUtility.SetDirty(renderer);
                PrefabUtility.SaveAsPrefabAsset(root, TrainingDummyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Temalı NonHookable hücrelerine koyu demir ve ahşap görünüm verir; Tilemap collider'larına dokunmaz.</summary>
        public static void ApplyLevelVisuals()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) throw new System.InvalidOperationException("Kurulu bölüm sahnesi açık değil.");
            GameObject grid = GameObject.Find("Grid");
            Tilemap nonHookable = grid != null ? grid.transform.Find("NonHookable")?.GetComponent<Tilemap>() : null;
            if (nonHookable == null) throw new System.InvalidOperationException("Bölümün NonHookable Tilemap'i bulunamadı.");

            Sprite top = LoadPixelSprite(ArtDir + "/church_tower_iron_top.png");
            Sprite body = LoadPixelSprite(ArtDir + "/church_tower_iron_body.png");
            Sprite hookableMarker = LoadPixelSprite(ArtDir + "/church_hookable_marker.png");
            Sprite chasmLip = LoadPixelSprite(ArtDir + "/church_chasm_lip.png");
            Tilemap ground = grid.transform.Find("Ground")?.GetComponent<Tilemap>();
            Transform previous = grid.transform.Find("LevelArtVisuals");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var visuals = new GameObject("LevelArtVisuals");
            visuals.transform.SetParent(grid.transform, false);
            BoundsInt bounds = nonHookable.cellBounds;
            foreach (Vector3Int cell in bounds.allPositionsWithin)
            {
                if (nonHookable.GetTile(cell) == null) continue;
                bool landingEdge = nonHookable.GetTile(cell + Vector3Int.up) == null;
                var visual = new GameObject(landingEdge ? "IronLandingEdge" : "IronLattice");
                visual.transform.SetParent(visuals.transform, false);
                visual.transform.localPosition = nonHookable.GetCellCenterLocal(cell);
                SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sprite = landingEdge ? top : body;
                renderer.sortingOrder = 1;
            }

            if (ground != null)
            {
                foreach (Vector3Int cell in ground.cellBounds.allPositionsWithin)
                {
                    if (ground.GetTile(cell) == null || ground.GetTile(cell + Vector3Int.up) != null
                        || Mathf.Abs(cell.x % 8) != 0 || cell == ChasmLeftLipCell || cell == ChasmRightLipCell)
                        continue;
                    var markerObject = new GameObject("HookableStoneMark");
                    markerObject.transform.SetParent(visuals.transform, false);
                    markerObject.transform.localPosition = ground.GetCellCenterLocal(cell) + Vector3.up * 0.46f;
                    var markerRenderer = markerObject.AddComponent<SpriteRenderer>();
                    markerRenderer.sprite = hookableMarker;
                    markerRenderer.sortingOrder = 2;
                }
            }

            Tilemap levelGround = grid.transform.Find("Ground")?.GetComponent<Tilemap>();
            if (levelGround != null)
            {
                AddChasmLip(visuals.transform, levelGround, chasmLip, ChasmLeftLipCell, false);
                AddChasmLip(visuals.transform, levelGround, chasmLip, ChasmRightLipCell, true);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.IO.IOException("Bölümün görsel düzeni kaydedilemedi.");
        }

        static void AddChasmLip(Transform parent, Tilemap ground, Sprite sprite, Vector3Int cell, bool flipX)
        {
            if (ground.GetTile(cell) == null) return;
            var lip = new GameObject("FatalChasmLip");
            lip.transform.SetParent(parent, false);
            lip.transform.localPosition = ground.GetCellCenterLocal(cell) + Vector3.up * 0.5f;
            lip.transform.localScale = new Vector3(1f, 0.5f, 1f);
            var renderer = lip.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.flipX = flipX;
            renderer.sortingOrder = 3;
        }

        static void ApplySpikeSprite(Sprite sprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SpikePrefabPath);
            try
            {
                SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
                if (renderer == null) throw new MissingComponentException("Diken prefabında SpriteRenderer bulunamadı.");
                renderer.sprite = sprite;
                renderer.color = Color.white;
                EditorUtility.SetDirty(renderer);
                PrefabUtility.SaveAsPrefabAsset(root, SpikePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/Necrosword/Content/Kilise Gorsellerini Kur")]
        public static void BuildChurchVisuals()
        {
            BuildMenu();
            TorchPrefabFactory.BuildFromAvailableTheme();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Necrosword/Content/Tehlike ve Kule Gorsellerini Kur")]
        public static void BuildGameplayVisuals()
        {
            const string levelScene = ProjectRoot + "/Scenes/Levels/Level_01.unity";
            if (SceneManager.GetActiveScene().path != levelScene)
                EditorSceneManager.OpenScene(levelScene, OpenSceneMode.Single);
            AssetDatabase.Refresh();
            ApplySpikeSprite(LoadPixelSprite(ArtDir + "/church_iron_spikes.png"));
            ApplyLevelVisuals();
            AssetDatabase.SaveAssets();
        }

        static void BuildCrumble(Sprite sprite)
        {
            GameObject root = new GameObject("CrumbleBlock") { layer = LayerMask.NameToLayer("Ground") };
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            GameObject visual = CreateSpriteChild(root.transform, "Visual", sprite,
                Color.white, Vector2.one, 0);
            CrumbleBlock block = root.AddComponent<CrumbleBlock>();
            Set(block, ("solidCollider", collider), ("visual", visual.transform), ("visualRenderer", visual.GetComponent<SpriteRenderer>()));
            SavePrefab(root, "CrumbleBlock");
        }

        static void BuildBreakableWall(Sprite sprite)
        {
            GameObject root = new GameObject("BreakableWall") { layer = LayerMask.NameToLayer("Ground") };
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            GameObject visual = CreateSpriteChild(root.transform, "Visual", sprite,
                Color.white, Vector2.one, 0);
            ParticleSystem debris = CreateDebris(root.transform);
            BreakableWall wall = root.AddComponent<BreakableWall>();
            Set(wall, ("solidCollider", collider), ("visual", visual.GetComponent<SpriteRenderer>()), ("debris", debris));
            SavePrefab(root, "BreakableWall");
        }

        static void BuildTutorialSign(Sprite boardSprite, Sprite postSprite, TMP_FontAsset font)
        {
            if (font == null) throw new System.InvalidOperationException("Jersey 10 statik piksel atlası bulunamadı.");
            const float fontSize = 56f / 3f;
            const float textTransformScale = Game.UI.TextRoles.WorldTextScale;
            const float minBoardWidth = 3.6f;
            const float maxBoardWidth = 14f;
            const float sidePadding = 0.5f;
            GameObject root = new GameObject("TutorialSign");
            GameObject post = CreateSpriteChild(root.transform, "Post", postSprite,
                Color.white, new Vector2(0.12f, 3.2f), 0);
            post.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            GameObject boardMount = new GameObject("BoardMount");
            boardMount.transform.SetParent(root.transform, false);
            boardMount.transform.localPosition = new Vector3(0f, 3f, 0f);
            GameObject board = CreateSpriteChild(boardMount.transform, "Board", boardSprite,
                Color.white, new Vector2(minBoardWidth, 1.55f), 1);
            board.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            SpriteRenderer boardRenderer = board.GetComponent<SpriteRenderer>();
            boardRenderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            boardRenderer.color = new Color(0.18f, 0.13f, 0.10f, 1f);
            GameObject shadowObject = new GameObject("MessageShadow");
            shadowObject.transform.SetParent(boardMount.transform, false);
            shadowObject.transform.localPosition = new Vector3(1f / 16f, 0.8125f, -0.025f);
            shadowObject.transform.localScale = Vector3.one * textTransformScale;
            TextMeshPro shadow = shadowObject.AddComponent<TextMeshPro>();
            shadow.font = font;
            shadow.fontSize = fontSize;
            shadow.fontStyle = FontStyles.Normal;
            shadow.alignment = TextAlignmentOptions.Center;
            shadow.textWrappingMode = TextWrappingModes.Normal;
            shadow.overflowMode = TextOverflowModes.Overflow;
            shadow.color = new Color(0.08f, 0.045f, 0.025f, 1f);
            shadow.sortingOrder = 2;
            GameObject labelObject = new GameObject("Message");
            labelObject.transform.SetParent(boardMount.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 0.8125f, -0.02f);
            labelObject.transform.localScale = Vector3.one * textTransformScale;
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
            label.font = font;
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.color = new Color(0.96f, 0.88f, 0.70f, 1f);
            label.text = "Kanca: {ThrowHook}";
            label.sortingOrder = 3;
            labelObject.AddComponent<Game.UI.TextPixelSnap>();
            shadowObject.AddComponent<Game.UI.TextPixelSnap>();

            // LevelBuilder replaces the prefab hint with any of nine tutorial messages.
            // Size for the longest known message so runtime text still fits in at most two rows.
            float boardWidth = minBoardWidth; // TutorialSign.FitBoard çalışma anında metne göre genişletir.
            board.transform.localScale = new Vector3(boardWidth, 1.55f, 1f);
            Vector2 textBounds = new Vector2((boardWidth - sidePadding) / textTransformScale, 1.25f / textTransformScale);
            label.rectTransform.sizeDelta = textBounds;
            shadow.rectTransform.sizeDelta = textBounds;
            TutorialSign sign = root.AddComponent<TutorialSign>();
            Set(sign, ("label", label), ("labelShadow", shadow), ("fadeRenderer", boardRenderer), ("board", board.transform));
            SetFloat(sign, ("minBoardWidth", minBoardWidth), ("maxBoardWidth", maxBoardWidth), ("sidePadding", sidePadding));
            SetFloat(sign, ("radius", 3.6f), ("fadeSpeed", 2.6f));
            SavePrefab(root, "TutorialSign");
        }

        static void BuildCrate(Sprite sprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CratePrefabPath);
            try
            {
                SpriteRenderer renderer = root.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer == null)
                    throw new MissingComponentException("Crate prefab içinde SpriteRenderer bulunamadı.");
                renderer.sprite = sprite;
                renderer.color = Color.white;
                EditorUtility.SetDirty(renderer);
                PrefabUtility.SaveAsPrefabAsset(root, CratePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Sprite LoadPixelSprite(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Kilise prop görseli bulunamadı: " + path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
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
                    settings.spritePixelsPerUnit = 16f;
                    importer.SetTextureSettings(settings);
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 16f;
                    importer.SaveAndReimport();
                }
            }
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new System.InvalidOperationException("Kilise prop sprite'ı yüklenemedi: " + path);
            return sprite;
        }

        static ParticleSystem CreateDebris(Transform parent)
        {
            GameObject effect = new GameObject("Debris");
            effect.transform.SetParent(parent, false);
            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.duration = 0.45f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.26f, 0.27f, 0.28f), new Color(0.52f, 0.53f, 0.54f));
            main.gravityModifier = 0.8f;
            var emission = particles.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = 1;
            return particles;
        }

        static GameObject CreateSpriteChild(Transform parent, string name, Sprite sprite, Color color, Vector2 size, int order)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = Vector2.one;
            renderer.color = color;
            renderer.sortingOrder = order;
            return child;
        }

        static void Set(Object target, params (string name, Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(values[i].name);
                if (property != null) property.objectReferenceValue = values[i].value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        static void SetFloat(Object target, params (string name, float value)[] values)
        {
            var serialized = new SerializedObject(target);
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(values[i].name);
                if (property != null) property.floatValue = values[i].value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        static void SavePrefab(GameObject root, string name)
        {
            EditorUtility.SetDirty(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
        }

        static void EnsureFolder(string path)
        {
            string current = "Assets";
            string[] parts = path.Substring("Assets/".Length).Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
