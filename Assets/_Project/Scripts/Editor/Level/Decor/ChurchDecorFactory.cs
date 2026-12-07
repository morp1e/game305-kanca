using System;
using System.Collections.Generic;
using Game.Level.Decor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor.Level.Decor
{
    /// <summary>Places visual-only church decoration in the generated Level_01 scene.</summary>
    public static class ChurchDecorFactory
    {
        const string ScenePath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const string MapPath = "Assets/_Project/Data/Levels/Level_01.txt";
        const string ArtPath = "Assets/_Project/Art/Environment/Decor/";

        [MenuItem("Tools/Necrosword/Content/Kilise Dekorunu Kur")]
        public static void BuildLevel01()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Build(scene);
        }

        public static void BuildActiveLevel01()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("Kilise dekoru yalnız kaydedilmiş Level_01 sahnesine eklenebilir.");
            Build(scene);
        }

        static void Build(Scene scene)
        {
            ConfigureArt();
            var mapAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            if (mapAsset == null) throw new InvalidOperationException("Level_01 haritası bulunamadı: " + MapPath);
            LevelMapData map = LevelMapParser.Parse(mapAsset.text);
            char[][] cells = ReadCells(map);
            List<ChurchDecorPlacement> placements = ChurchDecorPlacementPlanner.Build(cells, map.Width, map.Height);

            GameObject grid = GameObject.Find("Grid");
            if (grid == null) throw new InvalidOperationException("Level_01 Grid nesnesi bulunamadı.");
            Transform previous = grid.transform.Find("ChurchDecor");
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var root = new GameObject("ChurchDecor");
            root.transform.SetParent(grid.transform, false);

            var sprites = LoadSprites();
            for (int i = 0; i < placements.Count; i++)
            {
                ChurchDecorPlacement placement = placements[i];
                Sprite sprite = sprites[placement.Kind];
                var item = new GameObject(placement.Kind + "_" + i.ToString("D2"));
                item.transform.SetParent(root.transform, false);
                float centerOffset = sprite.bounds.size.y * .5f;
                float centerY = placement.Y + (placement.Kind == ChurchDecorKind.Chain ? -centerOffset : centerOffset);
                item.transform.localPosition = new Vector3(placement.X, centerY, 0f);
                var renderer = item.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.flipX = placement.FlipX;
                renderer.sortingOrder = 0;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Level_01 dekoru kaydedilemedi.");
            Debug.Log($"[ChurchDecorFactory] {placements.Count} çarpışmasız dekor yerleştirildi.");
        }

        static char[][] ReadCells(LevelMapData map)
        {
            var rows = new char[map.Height][];
            for (int y = 0; y < map.Height; y++)
            {
                rows[y] = new char[map.Width];
                for (int x = 0; x < map.Width; x++) rows[y][x] = LevelMapParser.GetCell(map, x, y);
            }
            return rows;
        }

        static void ConfigureArt()
        {
            string[] names = { "church_banner", "church_statue_relief", "church_cross_relief", "church_rubble", "church_candle_remains", "church_chain" };
            foreach (string name in names)
            {
                string path = ArtPath + name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Dekor sprite bulunamadı: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        static Dictionary<ChurchDecorKind, Sprite> LoadSprites()
        {
            return new Dictionary<ChurchDecorKind, Sprite>
            {
                [ChurchDecorKind.Banner] = Load("church_banner"),
                [ChurchDecorKind.StatueRelief] = Load("church_statue_relief"),
                [ChurchDecorKind.CrossRelief] = Load("church_cross_relief"),
                [ChurchDecorKind.Rubble] = Load("church_rubble"),
                [ChurchDecorKind.CandleRemains] = Load("church_candle_remains"),
                [ChurchDecorKind.Chain] = Load("church_chain")
            };
        }

        static Sprite Load(string name)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Dekor sprite import edilemedi: " + name);
            return sprite;
        }
    }
}
