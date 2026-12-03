using UnityEngine;

namespace Game.CameraRig
{
    [CreateAssetMenu(menuName = "Game/Camera/Display Tuning")]
    public sealed class CameraDisplayTuning : ScriptableObject
    {
        [SerializeField, Min(1)] int referenceResolutionX = 480;
        [SerializeField, Min(1)] int referenceResolutionY = 270;

        public int ReferenceResolutionX => referenceResolutionX;
        public int ReferenceResolutionY => referenceResolutionY;
    }
}
