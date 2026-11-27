using Unity.Cinemachine;
using UnityEngine;

namespace Game.CameraRig
{
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] Vector2 factor = new Vector2(0.5f, 0.5f);
        [SerializeField] Camera targetCamera;
        [SerializeField] bool viewBottomAnchor;
        [SerializeField] float bottomOffset;
        [SerializeField] float pivotY = 0.5f;
        [SerializeField] float renderedHeight;

        Vector3 cameraStart;
        Vector3 layerStart;

        void OnEnable()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;
            cameraStart = targetCamera.transform.position;
            layerStart = transform.position;
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
        }

        void OnDisable() => CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);

        public void Configure(Camera camera, Vector2 parallax, bool anchorToViewBottom, float yOffset, float spritePivotY, float height)
        {
            targetCamera = camera;
            factor = parallax;
            viewBottomAnchor = anchorToViewBottom;
            bottomOffset = yOffset;
            pivotY = spritePivotY;
            renderedHeight = height;
            if (targetCamera != null)
            {
                cameraStart = targetCamera.transform.position;
                layerStart = transform.position;
            }
        }

        void OnCameraUpdated(CinemachineBrain brain)
        {
            if (targetCamera == null || brain.OutputCamera != targetCamera) return;
            Vector3 position = ParallaxMath.Position(layerStart, cameraStart, targetCamera.transform.position,
                new Vector2(factor.x, viewBottomAnchor ? 0f : factor.y));
            if (viewBottomAnchor)
            {
                float bottom = targetCamera.transform.position.y - targetCamera.orthographicSize + bottomOffset;
                position.y = bottom + renderedHeight * Mathf.Clamp01(pivotY);
            }
            transform.position = position;
        }
    }
}
