using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Lighting
{
    public sealed class LightingDirector : MonoBehaviour
    {
        [SerializeField] ChurchLightingProfile profile;
        [SerializeField] Light2D globalLight;
        [SerializeField] Transform player;
        Light2D playerLight;
        int activeZone = -1;

        void Awake() => Configure(profile, globalLight, player);

        public void Configure(ChurchLightingProfile lightingProfile, Light2D global, Transform target)
        {
            profile = lightingProfile;
            globalLight = global;
            player = target;
            if (player != null)
            {
                Transform lightTransform = player.Find("PlayerFollowLight");
                if (lightTransform == null)
                {
                    var lightObject = new GameObject("PlayerFollowLight");
                    lightTransform = lightObject.transform;
                    lightTransform.SetParent(player, false);
                }
                playerLight = lightTransform.GetComponent<Light2D>();
                if (playerLight == null) playerLight = lightTransform.gameObject.AddComponent<Light2D>();
                playerLight.lightType = Light2D.LightType.Point;
                playerLight.blendStyleIndex = 1;
                playerLight.color = new Color(0.56f, 0.62f, 1f, 1f);
                playerLight.intensity = profile != null ? profile.playerLightIntensity : 0.22f;
                playerLight.pointLightOuterRadius = profile != null ? profile.playerLightRadius : 2.6f;
                playerLight.shadowsEnabled = false;
                lightTransform.localPosition = profile != null ? (Vector3)profile.playerLightOffset : Vector3.zero;
                playerLight.enabled = playerLight.intensity > 0f;
            }
            ApplyZone(true);
        }

        void LateUpdate() => ApplyZone(false);

        void ApplyZone(bool immediate)
        {
            if (profile == null || globalLight == null || player == null || profile.zones == null) return;
            int zoneIndex = LightingMath.FindZoneIndex(profile.zones, player.position.x);
            if (zoneIndex < 0) return;
            LightingZone zone = profile.zones[zoneIndex];
            if (zone == null) return;
            float blend = immediate ? 1f : Mathf.Max(0f, profile.transitionSpeed) * Time.deltaTime;
            globalLight.color = LightingMath.Blend(globalLight.color, zone.color, blend);
            globalLight.intensity = Mathf.MoveTowards(globalLight.intensity, Mathf.Max(0f, zone.intensity), blend);
            activeZone = zoneIndex;
        }
    }
}
