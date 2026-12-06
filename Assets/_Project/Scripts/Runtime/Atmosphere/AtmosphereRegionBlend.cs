using UnityEngine;

namespace Game.Atmosphere
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class AtmosphereRegionBlend : MonoBehaviour
    {
        Camera targetCamera;
        SpriteRenderer targetRenderer;
        [SerializeField] float startX;
        [SerializeField] float endX;
        [SerializeField] float fadeWidth;
        [SerializeField] float baseAlpha = 1f;
        [SerializeField] AtmosphereRegionDefinition[] outsideRegions;

        void Awake()
        {
            targetCamera = Camera.main;
            targetRenderer = GetComponent<SpriteRenderer>();
        }

        public void Configure(Camera camera, float regionStartX, float regionEndX, float regionFadeWidth)
        {
            targetCamera = camera;
            targetRenderer = GetComponent<SpriteRenderer>();
            startX = regionStartX;
            endX = regionEndX;
            fadeWidth = regionFadeWidth;
            baseAlpha = targetRenderer.color.a;
            UpdateOpacity();
        }

        public void ConfigureOutsideRegions(Camera camera, AtmosphereRegionDefinition[] regions)
        {
            targetCamera = camera;
            targetRenderer = GetComponent<SpriteRenderer>();
            outsideRegions = regions;
            baseAlpha = targetRenderer.color.a;
            UpdateOpacity();
        }

        void LateUpdate() => UpdateOpacity();

        public void RefreshForEditorCapture()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            UpdateOpacity();
        }

        void UpdateOpacity()
        {
            if (targetCamera == null || targetRenderer == null) return;
            Color color = targetRenderer.color;
            float weight = outsideRegions == null
                ? CalculateWeight(targetCamera.transform.position.x, startX, endX, fadeWidth)
                : CalculateOutsideRegionsWeight(targetCamera.transform.position.x, outsideRegions);
            color.a = baseAlpha * weight;
            targetRenderer.color = color;
        }

        public static float CalculateWeight(float cameraX, float regionStartX, float regionEndX, float regionFadeWidth)
        {
            if (regionEndX <= regionStartX) return 0f;
            if (regionFadeWidth <= 0f)
                return cameraX >= regionStartX && cameraX <= regionEndX ? 1f : 0f;

            float enter = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(regionStartX - regionFadeWidth, regionStartX + regionFadeWidth, cameraX));
            float leave = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(regionEndX - regionFadeWidth, regionEndX + regionFadeWidth, cameraX));
            return Mathf.Clamp01(enter * (1f - leave));
        }

        public static float CalculateOutsideRegionsWeight(float cameraX, AtmosphereRegionDefinition[] regions)
        {
            if (regions == null || regions.Length == 0) return 1f;
            float weight = 0f;
            foreach (AtmosphereRegionDefinition region in regions)
            {
                if (region == null) continue;
                weight += CalculateWeight(cameraX, region.startX, region.endX, region.fadeWidth);
            }
            return 1f - Mathf.Clamp01(weight);
        }
    }
}
