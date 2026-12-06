using Game.Hook;
using Game.Player;
using Game.Level;
using UnityEngine;
using UnityEngine.UI;

namespace Game.VFX
{
    /// <summary>Oyuncunun iniş, koşu, duvar kayması ve kanca tozunu yönetir.</summary>
    public sealed class PlayerFeelVfx : MonoBehaviour
    {
        [SerializeField] FeelVfxTuning tuning;
        [SerializeField] GrappleHook hook;
        [SerializeField] PlayerHealth health;
        [SerializeField] RespawnController respawn;
        PlayerMotor motor;
        ParticleBurst burst;
        SpriteRenderer[] visualRenderers;
        Color[] originalColors;
        Material[] originalMaterials;
        Material whiteFlashMaterial;
        Coroutine flashRoutine;
        bool[] rendererWasEnabled;
        Canvas deathCanvas;
        Image deathOverlay;
        Coroutine deathRoutine;
        const string ReduceFlashingPreference = "a11y.reduceFlashing";
        float runRemaining;
        float wallRemaining;
        float lastDownwardSpeed;
        public ParticleBurst Burst => burst;
        public FeelVfxTuning Tuning => tuning;

        void Awake()
        {
            motor = GetComponentInParent<PlayerMotor>();
            if (hook == null) hook = GetComponentInParent<GrappleHook>();
            if (health == null) health = GetComponentInParent<PlayerHealth>();
            if (respawn == null) respawn = GetComponentInParent<RespawnController>();
            burst = GetComponent<ParticleBurst>() ?? gameObject.AddComponent<ParticleBurst>();
            if (motor != null)
            {
                Transform visual = motor.transform.Find("Visual");
                if (visual != null)
                {
                    SpriteRenderer bodyRenderer = visual.GetComponent<SpriteRenderer>();
                    visualRenderers = bodyRenderer != null ? new[] { bodyRenderer } : visual.GetComponentsInChildren<SpriteRenderer>(true);
                }
                if (visualRenderers != null)
                {
                    originalColors = new Color[visualRenderers.Length];
                    originalMaterials = new Material[visualRenderers.Length];
                    for (int i = 0; i < visualRenderers.Length; i++)
                    {
                        originalColors[i] = visualRenderers[i].color;
                        originalMaterials[i] = visualRenderers[i].sharedMaterial;
                    }
                }
            }
            Shader flashShader = Shader.Find("Game/VFX/WhiteSpriteFlash");
            if (flashShader != null) whiteFlashMaterial = new Material(flashShader) { name = "PlayerDamageFlashRuntime" };
        }

        void OnEnable()
        {
            if (motor != null) motor.Landed += OnLanded;
            if (hook != null) hook.StateChanged += OnHookStateChanged;
            if (health != null) { health.Damaged += OnDamaged; health.Died += OnDied; }
            if (respawn != null) respawn.Respawned += OnRespawned;
        }

        void OnDisable()
        {
            if (motor != null) motor.Landed -= OnLanded;
            if (hook != null) hook.StateChanged -= OnHookStateChanged;
            if (health != null) { health.Damaged -= OnDamaged; health.Died -= OnDied; }
            if (respawn != null) respawn.Respawned -= OnRespawned;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            RestoreVisualColors();
            if (deathCanvas != null) Destroy(deathCanvas.gameObject);
            if (whiteFlashMaterial != null) Destroy(whiteFlashMaterial);
        }

        void Update()
        {
            if (motor == null || tuning == null) return;
            if (tuning.reducedEffects) return;
            if (!motor.IsGrounded) lastDownwardSpeed = Mathf.Max(lastDownwardSpeed, -motor.Velocity.y);
            else lastDownwardSpeed = 0f;
            runRemaining -= Time.deltaTime;
            wallRemaining -= Time.deltaTime;
            if (motor.IsGrounded && !motor.IsWallSliding && Mathf.Abs(motor.Velocity.x) > tuning.runSpeedThreshold && runRemaining <= 0f)
            {
                Vector2 foot = (Vector2)transform.position + tuning.footOffset;
                EmitDust(foot + Vector2.left * tuning.footCloudSeparation, tuning.runDustCount / 2, tuning.dustColor, Vector2.down);
                EmitDust(foot + Vector2.right * tuning.footCloudSeparation, tuning.runDustCount - tuning.runDustCount / 2, tuning.dustColor, Vector2.down);
                runRemaining = tuning.runDustInterval;
            }
            if (motor.IsWallSliding && wallRemaining <= 0f)
            {
                float x = motor.Facing < 0 ? -tuning.wallDustOffset : tuning.wallDustOffset;
                EmitDust((Vector2)transform.position + new Vector2(x, 0f), tuning.wallDustCount, tuning.dustColor, Vector2.left * motor.Facing);
                wallRemaining = tuning.wallDustInterval;
            }
        }

        void OnLanded()
        {
            if (tuning == null || tuning.reducedEffects) { lastDownwardSpeed = 0f; return; }
            float severity = FeelVfxMath.LandingSeverity(lastDownwardSpeed, tuning.lightLandingSpeed, tuning.heavyLandingSpeed);
            if (severity > 0f)
            {
                Vector2 foot = (Vector2)transform.position + tuning.footOffset;
                int count = Mathf.Max(1, Mathf.RoundToInt(tuning.landingDustCount * severity * 0.5f));
                EmitDust(foot + Vector2.left * tuning.footCloudSeparation, count, tuning.dustColor, Vector2.down);
                EmitDust(foot + Vector2.right * tuning.footCloudSeparation, count, tuning.dustColor, Vector2.down);
            }
            lastDownwardSpeed = 0f;
        }

        void OnHookStateChanged(HookState state)
        {
            if (state == HookState.Stuck && tuning != null && !tuning.reducedEffects && hook != null)
                EmitDust(hook.ActivePoint, Mathf.RoundToInt(tuning.hookDustCount), tuning.hookDustColor, hook.ActiveNormal);
        }

        void OnDamaged()
        {
            if (tuning == null) return;
            if (!PlayerPrefs.HasKey(ReduceFlashingPreference) || PlayerPrefs.GetInt(ReduceFlashingPreference, 0) == 0)
            {
                if (flashRoutine != null) StopCoroutine(flashRoutine);
                flashRoutine = StartCoroutine(DamageFlash());
            }
            if (!tuning.reducedEffects)
                EmitDust(transform.position, tuning.damageParticleCount, tuning.damageParticleColor, Vector2.up,
                    tuning.damageParticleLifetime, tuning.damageParticleSpeed);
        }

        System.Collections.IEnumerator DamageFlash()
        {
            if (visualRenderers == null) yield break;
            // PlayerHealth starts the blink routine later in the same call stack; apply
            // the one-frame tint afterwards so its initial invisible phase cannot hide it.
            yield return null;
            rendererWasEnabled = new bool[visualRenderers.Length];
            for (int i = 0; i < visualRenderers.Length; i++)
            {
                if (visualRenderers[i] == null) continue;
                rendererWasEnabled[i] = visualRenderers[i].enabled;
                visualRenderers[i].enabled = true;
                if (whiteFlashMaterial != null) visualRenderers[i].sharedMaterial = whiteFlashMaterial;
                visualRenderers[i].color = tuning.damageFlashColor;
            }
            int flashFrames = Mathf.Clamp(Mathf.RoundToInt(tuning.damageFlashSeconds /
                Mathf.Max(Time.unscaledDeltaTime, 1f / 60f)), 1, 2);
            for (int frame = 0; frame < flashFrames; frame++) yield return null;
            RestoreVisualColors();
            for (int i = 0; i < visualRenderers.Length; i++)
                if (visualRenderers[i] != null && rendererWasEnabled != null) visualRenderers[i].enabled = rendererWasEnabled[i];
            flashRoutine = null;
        }

        void RestoreVisualColors()
        {
            if (visualRenderers == null || originalColors == null) return;
            for (int i = 0; i < visualRenderers.Length; i++)
            {
                if (visualRenderers[i] == null) continue;
                visualRenderers[i].color = originalColors[i];
                if (originalMaterials != null) visualRenderers[i].sharedMaterial = originalMaterials[i];
            }
        }

        void OnDied()
        {
            if (tuning == null) return;
            if (!tuning.reducedEffects)
                burst.Emit(tuning.deathSprite != null ? tuning.deathSprite : tuning.dustSprite, transform.position,
                    Mathf.RoundToInt(tuning.deathParticleCount), tuning.deathParticleLifetime, tuning.deathParticleSpeed,
                    tuning.deathParticleColor, tuning.particleSizeMin, tuning.particleSizeMax, tuning.particleSortingOrder);
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            deathRoutine = StartCoroutine(DeathDim());
        }

        void OnRespawned()
        {
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            if (deathOverlay != null) deathOverlay.color = Color.clear;
            deathRoutine = null;
        }

        System.Collections.IEnumerator DeathDim()
        {
            EnsureDeathOverlay();
            if (deathOverlay == null) yield break;
            float duration = Mathf.Max(0.01f, tuning.deathDimDuration);
            var color = Color.black;
            color.a = tuning.deathDimAlpha;
            deathOverlay.color = color;
            yield return new WaitForSecondsRealtime(duration);
            deathOverlay.color = Color.clear;
            deathRoutine = null;
        }

        void EnsureDeathOverlay()
        {
            if (deathOverlay != null) return;
            var root = new GameObject("PlayerDeathDim", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(Image));
            deathCanvas = root.GetComponent<Canvas>();
            deathCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            deathCanvas.sortingOrder = 100;
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            deathOverlay = root.GetComponent<Image>();
            deathOverlay.color = Color.clear;
            deathOverlay.raycastTarget = false;
        }

        void EmitDust(Vector2 position, int count, Color color, Vector2 bias, float? lifetime = null, float? speed = null)
        {
            if (tuning == null || tuning.reducedEffects || burst == null) return;
            if (bias.sqrMagnitude > 0f) position += bias.normalized * tuning.particleOriginNudge;
            burst.Emit(tuning.dustSprite, position, count, lifetime ?? tuning.dustLifetime, speed ?? tuning.dustSpeed, color,
                tuning.particleSizeMin, tuning.particleSizeMax, tuning.particleSortingOrder);
        }

    }
}
