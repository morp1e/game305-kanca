using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    public sealed class SolidCellRegistry : MonoBehaviour
    {
        [SerializeField] List<Vector3Int> cells = new List<Vector3Int>();

        public void Add(Vector3Int cell)
        {
            if (!cells.Contains(cell)) cells.Add(cell);
        }

        public bool Contains(Vector3Int cell) => cells.Contains(cell);

        public bool Remove(Vector3Int cell)
        {
            if (!cells.Remove(cell)) return false;
            ThemeTile.RefreshCell(transform, cell);
            return true;
        }

        public void Clear() => cells.Clear();
    }
}
