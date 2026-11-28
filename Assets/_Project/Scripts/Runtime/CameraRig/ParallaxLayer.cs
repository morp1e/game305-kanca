using Game.Atmosphere;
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
        [SerializeField] bool tiledX;
        [SerializeField] float sectionWidth;

        Vector3 cameraStart;
        Vector3 layerStart;
        SpriteRenderer spriteRenderer;
        float lastAspect = -1f;
        float lastOrthographicSize = -1f;

        void OnEnable()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;
            cameraStart = targetCamera.transform.position;
            layerStart = transform.position;
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
        }

        void OnDisable() => CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);

        public void Configure(Camera camera, Vector2 parallax, bool anchorToViewBottom, float yOffset, float spritePivotY, float height,
            bool repeatHorizontally = false, float sectionWorldWidth = 0f)
        {
            targetCamera = camera;
            factor = parallax;
            viewBottomAnchor = anchorToViewBottom;
            bottomOffset = yOffset;
            pivotY = spritePivotY;
            renderedHeight = height;
            tiledX = repeatHorizontally;
            sectionWidth = sectionWorldWidth;
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (targetCamera != null)
            {
                cameraStart = targetCamera.transform.position;
                layerStart = transform.position;
                if (!viewBottomAnchor && !Mathf.Approximately(factor.x, factor.y))
                {
                    // Farklı dikey çarpan açık parallaxY değeridir.
                    layerStart.y = AtmosphereMath.LayerStartY(default, renderedHeight, bottomOffset, cameraStart.y, true);
                    transform.position = layerStart;
                }
            }
            UpdateTiledWidth(true);
        }

        void LateUpdate()
        {
            UpdateTiledWidth(false);
            if (!viewBottomAnchor || targetCamera == null) return;

            // Capture and gameplay camera rigs can move the output camera without
            // raising Cinemachine's update event (for example while teleporting).
            // Keep the base layer attached to the visible viewport every frame.
            Vector3 position = transform.position;
            float bottom = targetCamera.transform.position.y - targetCamera.orthographicSize + bottomOffset;
            position.y = AtmosphereMath.LayerPivotY(bottom, renderedHeight, pivotY);
            transform.position = position;
        }

        void UpdateTiledWidth(bool force)
        {
            if (!tiledX || targetCamera == null) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) return;
            float aspect = targetCamera.aspect;
            float orthographicSize = targetCamera.orthographicSize;
            if (!force && Mathf.Approximately(aspect, lastAspect) &&
                Mathf.Approximately(orthographicSize, lastOrthographicSize)) return;
            Vector2 size = spriteRenderer.size;
            size.x = AtmosphereMath.TiledLayerWidth(sectionWidth, orthographicSize * aspect, factor.x);
            spriteRenderer.size = size;
            lastAspect = aspect;
            lastOrthographicSize = orthographicSize;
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
