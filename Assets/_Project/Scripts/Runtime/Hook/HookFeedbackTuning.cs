using System;
using UnityEngine;

namespace Game.Hook
{
    public enum HookAimPattern
    {
        Solid,
        Dashed,
        Dotted
    }

    [Serializable]
    public class HookFeedbackTuning
    {
        [Tooltip("Durum sırası: tutunur, seker, ağır, hafif, boş, menzil dışı.")]
        public Color[] stateColors =
        {
            new Color(0.3f, 1f, 0.55f), new Color(1f, 0.55f, 0.35f),
            new Color(0.35f, 0.8f, 1f), new Color(1f, 0.8f, 0.25f),
            Color.white, new Color(0.7f, 0.7f, 0.7f)
        };
        public HookAimPattern[] patterns =
        {
            HookAimPattern.Solid, HookAimPattern.Dashed, HookAimPattern.Dotted,
            HookAimPattern.Dashed, HookAimPattern.Dotted, HookAimPattern.Dashed
        };
        public Sprite[] icons = new Sprite[6];
        [Min(0.01f)] public float lineWidth = 1f / 16f;
        [Min(1)] public int textureWidth = 8;
        [Min(1)] public int dashLength = 4;
        [Min(1)] public int dotLength = 1;
        public Color lineColor = Color.yellow;
    }
}
