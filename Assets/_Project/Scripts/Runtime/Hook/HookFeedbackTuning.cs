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
        public Color lineColor = new Color(0.9f, 0.96f, 1f, 1f);
        public Color lineOutlineColor = new Color(0.035f, 0.025f, 0.07f, 1f);
        [Min(0f)] public float pointerActivitySeconds = 0.6f;
        [Min(0f)] public float fadeSeconds = 0.16f;
        [Range(0f, 1f)] public float aimAlpha = 0.42f;
        [Min(1)] public int textureWidth = 4;
        [Min(1)] public int dashLength = 4;
        [Min(1)] public int dotLength = 2;
        [Min(0.001f)] public float lineWidth = 2f / 16f;
        [Range(0f, 1f)] public float lineEndWidthMultiplier = 0.5f;
        [Min(0f)] public float lockFlashSeconds = 0.12f;
        public Color lockFlashColor = Color.white;
        public string aimAlwaysPreferenceKey = "ui.aimAlways";
    }
}
