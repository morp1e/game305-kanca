using UnityEngine;

namespace Game.Hook
{
    [CreateAssetMenu(menuName = "Kanca/Tuning/Hook Aim", fileName = "HookAimTuning")]
    public sealed class HookAimTuning : ScriptableObject
    {
        [Header("Gamepad")]
        [Range(0f, 1f)] public float stickDeadzoneInner = 0.125f;
        [Range(0f, 1f)] public float stickDeadzoneOuter = 0.925f;
        [Tooltip("Mouse delta squared magnitude needed to switch aim input to mouse.")]
        [Min(0f)] public float mouseDeltaSwitchThresholdSqr = 0.25f;
        [Min(0.01f)] public float aimRadius = 2.5f;
        [Header("Aim Assist")]
        [Range(0f, 1f)] public float aimAssistStrength = 0.65f;
        [Min(0f)] public float gamepadConeDegrees = 30f;
        [Min(0f)] public float mouseConeDegrees = 8f;
        [Min(0f)] public float angleWeight = 0.7f;
        [Min(0f)] public float distanceWeight = 0.3f;
        [Min(0f)] public float targetSearchPadding = 1f;
        [Header("Reticle")]
        [Min(0f)] public float screenInsetPixels = 8f;
        [Min(0f)] public float rangeEndMarkerSize = 0.12f;
    }
}
