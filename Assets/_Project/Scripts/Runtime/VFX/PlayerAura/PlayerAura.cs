using Game.Combat;
using Game.Dialogue;
using Game.Player;
using UnityEngine;

namespace Game.VFX.PlayerAura
{
    [DisallowMultipleComponent]
    public sealed class PlayerAura : MonoBehaviour
    {
        [SerializeField] SpriteRenderer source;
        [SerializeField] SpriteRenderer auraRenderer;
        [SerializeField] PlayerAuraTuning tuning;
        [SerializeField] LaunchStrikeWindow launchWindow;
        [SerializeField] SwordVoice swordVoice;
        [SerializeField] PlayerHealth health;
        [SerializeField] Material auraMaterial;
        [Tooltip("Aura gecici olarak kapali (2026-12-07, Ozenc): texel size degisikliginden sonra beyaz gorunuyordu. Duzeltilince ac.")]
        [SerializeField] bool auraEnabled;

        float damageRemaining;
        bool reduced;
        Sprite lastSprite;

        public SpriteRenderer Source => source;
        public SpriteRenderer AuraRenderer => auraRenderer;

        public void Configure(SpriteRenderer sprite, SpriteRenderer aura, PlayerAuraTuning settings,
            LaunchStrikeWindow launch, SwordVoice voice, PlayerHealth playerHealth, Material material)
        {
            source = sprite;
            auraRenderer = aura;
            tuning = settings;
            launchWindow = launch;
            swordVoice = voice;
            health = playerHealth;
            auraMaterial = material;
        }

        void Awake()
        {
            if (!auraEnabled)
            {
                if (auraRenderer != null) auraRenderer.enabled = false;
                enabled = false;
                return;
            }
            if (source == null) source = GetComponentInChildren<SpriteRenderer>();
            if (launchWindow == null) launchWindow = GetComponent<LaunchStrikeWindow>();
            if (swordVoice == null) swordVoice = GetComponent<SwordVoice>();
            if (health == null) health = GetComponent<PlayerHealth>();
            reduced = PlayerPrefs.GetInt("fx.reduced", 0) == 1;
            SyncSprite();
        }

        void OnEnable()
        {
            if (health != null) health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (health != null) health.Damaged -= OnDamaged;
        }

        void OnDestroy()
        {
            if (health != null) health.Damaged -= OnDamaged;
        }

        void Update()
        {
            if (launchWindow == null) launchWindow = GetComponent<LaunchStrikeWindow>();
            if (tuning == null || auraRenderer == null) return;
            damageRemaining = Mathf.Max(0f, damageRemaining - Time.deltaTime);
            reduced = PlayerPrefs.GetInt("fx.reduced", 0) == 1;
            float damage = reduced || tuning.damageDuration <= 0f
                ? 0f
                : tuning.damageBoost * damageRemaining / tuning.damageDuration;
            float alpha = PlayerAuraMath.ResolveAlpha(tuning.baseAlpha, tuning.reducedAlpha, tuning.pulseAmplitude,
                PlayerAuraMath.Pulse(Time.unscaledTime, tuning.pulseFrequency), tuning.launchBoost, tuning.voiceBoost, reduced,
                !reduced && launchWindow != null && launchWindow.IsActive,
                !reduced && swordVoice != null && !string.IsNullOrEmpty(swordVoice.CurrentLine), damage);
            if (!reduced && damageRemaining > 0f)
                alpha *= 0.78f + 0.22f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 45f));
            Color color = tuning.color;
            color.a = alpha;
            auraRenderer.color = color;
        }

        void LateUpdate() => SyncSprite();

        void OnDamaged() => damageRemaining = tuning != null ? tuning.damageDuration : 0f;

        void SyncSprite()
        {
            if (source == null || auraRenderer == null) return;
            if (lastSprite != source.sprite)
            {
                lastSprite = source.sprite;
                auraRenderer.sprite = lastSprite;
                if (lastSprite != null && tuning != null)
                {
                    float minDimension = Mathf.Max(1f, Mathf.Min(lastSprite.rect.width, lastSprite.rect.height));
                    float expand = 1f + (2f * tuning.outlinePixels / minDimension);
                    auraRenderer.transform.localScale = Vector3.one * expand;
                }
                if (lastSprite != null && auraMaterial != null && lastSprite.texture != null)
                {
                    Texture texture = lastSprite.texture;
                    auraMaterial.SetVector("_AuraTexelSize", new Vector4(1f / texture.width, 1f / texture.height, 0f, 0f));
                }
            }
            auraRenderer.flipX = source.flipX;
            auraRenderer.flipY = source.flipY;
            auraRenderer.enabled = source.enabled && source.sprite != null;
            if (auraMaterial != null && auraRenderer.sharedMaterial != auraMaterial)
                auraRenderer.sharedMaterial = auraMaterial;
        }
    }
}
