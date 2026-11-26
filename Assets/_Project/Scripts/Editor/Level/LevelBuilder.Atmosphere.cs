using UnityEngine;

namespace Game.Editor.Level
{
    public static partial class LevelBuilder
    {
        // Tema atmosferi (paralaks, ışık, toz) AtmosphereBuilder'da kurulur.
        static partial void DressLevel(Transform root, string themeId, RectInt cells)
        {
            AtmosphereBuilder.Build(root, themeId, cells);
        }
    }
}
