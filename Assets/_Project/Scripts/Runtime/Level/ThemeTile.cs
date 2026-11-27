using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Level
{
    [CreateAssetMenu(menuName = "Kanca/Level/Theme Tile")]
    public sealed class ThemeTile : TileBase
    {
        [Serializable]
        sealed class RuleData
        {
            public int mask;
            public LevelThemeTile[] variants;
            public int[] weights;
            public LevelThemeTile[] pattern;
            public int patternWidth;
            public int patternHeight;
        }

        [SerializeField] LevelThemeTile[] fill = Array.Empty<LevelThemeTile>();
        [SerializeField] int[] fillWeights = Array.Empty<int>();
        [SerializeField] LevelThemeTile[] fillPattern = Array.Empty<LevelThemeTile>();
        [SerializeField] int fillPatternWidth;
        [SerializeField] int fillPatternHeight;
        [SerializeField] RuleData[] rules = Array.Empty<RuleData>();
        [SerializeField] Sprite[] sprites = Array.Empty<Sprite>();
        [SerializeField] int columns;
        [NonSerialized] LevelThemeSurface cachedSurface;
        static readonly Dictionary<int, GridCache> GridCaches = new Dictionary<int, GridCache>();

        sealed class GridCache
        {
            public Transform Grid;
            public Tilemap Ground;
            public Tilemap NonHookable;
            public SolidCellRegistry Registry;
        }

        public void Configure(LevelThemeSurface surface, Sprite[] sheetSprites, int sheetColumns)
        {
            fill = surface.Fill.ToArray();
            fillWeights = surface.FillWeights.ToArray();
            fillPattern = surface.FillPattern.ToArray();
            fillPatternWidth = surface.FillPatternWidth;
            fillPatternHeight = surface.FillPatternHeight;
            var result = new List<RuleData>();
            foreach (var pair in surface.Rules)
            {
                surface.RuleWeights.TryGetValue(pair.Key, out var weights);
                surface.RulePatterns.TryGetValue(pair.Key, out var pattern);
                surface.RulePatternSizes.TryGetValue(pair.Key, out var size);
                result.Add(new RuleData
                {
                    mask = pair.Key,
                    variants = pair.Value.ToArray(),
                    weights = weights == null ? Array.Empty<int>() : weights.ToArray(),
                    pattern = pattern == null ? Array.Empty<LevelThemeTile>() : pattern.ToArray(),
                    patternWidth = size.width,
                    patternHeight = size.height
                });
            }
            foreach (var pair in surface.RulePatterns)
            {
                if (surface.Rules.ContainsKey(pair.Key)) continue;
                var size = surface.RulePatternSizes[pair.Key];
                result.Add(new RuleData { mask = pair.Key, pattern = pair.Value.ToArray(), patternWidth = size.width, patternHeight = size.height });
            }
            rules = result.ToArray();
            sprites = sheetSprites;
            columns = sheetColumns;
            cachedSurface = null;
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            int mask = GetMask(position, tilemap);
            LevelThemeTile coordinate = LevelThemeLogic.SelectTile(GetSurface(), mask, position.x, position.y);
            int index = coordinate.Row * columns + coordinate.Column;
            tileData.sprite = index >= 0 && index < sprites.Length ? sprites[index] : null;
            tileData.color = Color.white;
            tileData.transform = Matrix4x4.identity;
            tileData.gameObject = null;
            tileData.flags = TileFlags.LockTransform;
            tileData.colliderType = Tile.ColliderType.Grid;
        }

        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            RefreshNeighbors(tilemap, position);

            Tilemap own = tilemap.GetComponent<Tilemap>();
            GridCache cache = GetGridCache(own);
            if (cache == null) return;

            // The edge mask includes solid cells in both sibling maps. A change on one
            // map can therefore change the sprite of a tile on the other map.
            Tilemap first = cache.Ground;
            Tilemap second = cache.NonHookable;
            if (first != null && first != own) RefreshNeighbors(first, position);
            if (second != null && second != own && second != first) RefreshNeighbors(second, position);
        }

        static void RefreshNeighbors(ITilemap tilemap, Vector3Int position)
        {
            tilemap.RefreshTile(position);
            tilemap.RefreshTile(position + Vector3Int.up);
            tilemap.RefreshTile(position + Vector3Int.right);
            tilemap.RefreshTile(position + Vector3Int.down);
            tilemap.RefreshTile(position + Vector3Int.left);
        }

        static void RefreshNeighbors(Tilemap tilemap, Vector3Int position)
        {
            tilemap.RefreshTile(position);
            tilemap.RefreshTile(position + Vector3Int.up);
            tilemap.RefreshTile(position + Vector3Int.right);
            tilemap.RefreshTile(position + Vector3Int.down);
            tilemap.RefreshTile(position + Vector3Int.left);
        }

        int GetMask(Vector3Int position, ITilemap tilemap)
        {
            Tilemap own = tilemap.GetComponent<Tilemap>();
            GridCache cache = GetGridCache(own);
            bool north = HasSolid(tilemap, cache, position + Vector3Int.up);
            bool east = HasSolid(tilemap, cache, position + Vector3Int.right);
            bool south = HasSolid(tilemap, cache, position + Vector3Int.down);
            bool west = HasSolid(tilemap, cache, position + Vector3Int.left);
            return LevelThemeLogic.GetMask(north, east, south, west);
        }

        static bool HasSolid(ITilemap tilemap, GridCache cache, Vector3Int position)
        {
            if (tilemap.GetTile(position) != null) return true;
            if (cache == null) return false;
            if (cache.Registry != null && cache.Registry.Contains(position)) return true;
            Tilemap own = tilemap.GetComponent<Tilemap>();
            return cache.Ground != null && cache.Ground != own && cache.Ground.GetTile(position) != null
                || cache.NonHookable != null && cache.NonHookable != own && cache.NonHookable.GetTile(position) != null;
        }

        static GridCache GetGridCache(Tilemap own)
        {
            Transform grid = own == null ? null : own.transform.parent;
            if (grid == null) return null;
            int id = grid.GetInstanceID();
            if (GridCaches.TryGetValue(id, out GridCache cached) && cached.Grid == grid) return cached;
            Tilemap[] maps = grid.GetComponentsInChildren<Tilemap>(true);
            cached = new GridCache { Grid = grid, Registry = grid.GetComponent<SolidCellRegistry>() };
            foreach (Tilemap map in maps)
            {
                if (map.name == "Ground") cached.Ground = map;
                else if (map.name == "NonHookable") cached.NonHookable = map;
            }
            GridCaches[id] = cached;
            return cached;
        }

        public static void RefreshCell(Transform grid, Vector3Int position)
        {
            if (grid == null) return;
            GridCache cache = null;
            if (GridCaches.TryGetValue(grid.GetInstanceID(), out GridCache found) && found.Grid == grid) cache = found;
            if (cache == null)
            {
                Tilemap any = grid.GetComponentInChildren<Tilemap>(true);
                cache = GetGridCache(any);
            }
            if (cache == null) return;
            if (cache.Ground != null) RefreshNeighbors(cache.Ground, position);
            if (cache.NonHookable != null) RefreshNeighbors(cache.NonHookable, position);
        }

        LevelThemeSurface GetSurface()
        {
            if (cachedSurface != null) return cachedSurface;
            cachedSurface = new LevelThemeSurface();
            cachedSurface.Fill.AddRange(fill);
            cachedSurface.FillWeights.AddRange(fillWeights);
            cachedSurface.FillPattern.AddRange(fillPattern);
            cachedSurface.FillPatternWidth = fillPatternWidth;
            cachedSurface.FillPatternHeight = fillPatternHeight;
            foreach (RuleData rule in rules)
            {
                if (rule.patternWidth > 0)
                {
                    cachedSurface.RulePatterns.Add(rule.mask, new List<LevelThemeTile>(rule.pattern));
                    cachedSurface.RulePatternSizes.Add(rule.mask, (rule.patternWidth, rule.patternHeight));
                }
                else
                {
                    cachedSurface.Rules.Add(rule.mask, new List<LevelThemeTile>(rule.variants));
                    if (rule.weights.Length > 0) cachedSurface.RuleWeights.Add(rule.mask, new List<int>(rule.weights));
                }
            }
            return cachedSurface;
        }
    }
}
