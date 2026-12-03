using Game.Hook;
using Game.Player;
using Game.Visual;
using UnityEngine;

namespace Game.VFX
{
    /// <summary>Oyuncunun iniş, kalkış, koşu, duvar kayması ve kanca tozunu yönetir.</summary>
    public sealed class PlayerFeelVfx : MonoBehaviour
    {
        [SerializeField] FeelVfxTuning tuning;
        [SerializeField] Transform visualRoot;
        [SerializeField] GrappleHook hook;
        PlayerMotor motor;
        PlayerAnimDriver animDriver;
        ParticleBurst burst;
        Vector3 baseScale = Vector3.one;
        Vector3 targetScale = Vector3.one;
        Vector3 currentScale = Vector3.one;
        float squashRemaining;
        float runRemaining;
        float wallRemaining;
        float lastDownwardSpeed;
        public ParticleBurst Burst => burst;

        void Awake()
        {
            motor = GetComponentInParent<PlayerMotor>();
            animDriver = GetComponentInChildren<PlayerAnimDriver>(true);
            if (hook == null) hook = GetComponentInParent<GrappleHook>();
            if (visualRoot == null)
            {
                SpriteAnimPlayer animPlayer = GetComponentInChildren<SpriteAnimPlayer>(true);
                if (animPlayer != null) visualRoot = animPlayer.transform;
                else if (GetComponent<Collider2D>() == null) visualRoot = transform;
            }
            baseScale = visualRoot != null ? visualRoot.localScale : Vector3.one;
            currentScale = targetScale = baseScale;
            burst = GetComponent<ParticleBurst>() ?? gameObject.AddComponent<ParticleBurst>();
        }

        void OnEnable()
        {
            if (motor != null) { motor.Landed += OnLanded; motor.Jumped += OnJumped; }
            if (hook != null) hook.StateChanged += OnHookStateChanged;
        }

        void OnDisable()
        {
            if (motor != null) { motor.Landed -= OnLanded; motor.Jumped -= OnJumped; }
            if (hook != null) hook.StateChanged -= OnHookStateChanged;
            if (visualRoot != null) visualRoot.localScale = baseScale;
        }

        void Update()
        {
            if (motor == null || tuning == null) return;
            if (tuning.reducedEffects)
            {
                targetScale = baseScale;
                currentScale = baseScale;
                ApplyVisualScale();
                return;
            }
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
            if (squashRemaining > 0f && visualRoot != null)
            {
                squashRemaining -= Time.deltaTime;
                float weight = Mathf.Clamp01(squashRemaining / Mathf.Max(0.01f, tuning.squashDuration));
                currentScale = Vector3.Lerp(baseScale, targetScale, weight);
            }
            else if (visualRoot != null)
            {
                targetScale = baseScale;
                currentScale = Vector3.Lerp(currentScale, baseScale, Time.deltaTime * tuning.scaleRecoverySpeed);
            }
            ApplyVisualScale();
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
                if (severity > 0.5f && visualRoot != null)
                {
                    squashRemaining = tuning.squashDuration;
                    float amount = FeelVfxMath.SquashAmount(severity, tuning.maximumSquash, tuning.squashCurve);
                    targetScale = Vector3.Scale(baseScale, FeelVfxMath.SquashScale(amount, tuning.horizontalSquashExpansion));
                }
            }
            lastDownwardSpeed = 0f;
        }

        void OnJumped()
        {
            if (tuning == null || tuning.reducedEffects || visualRoot == null) return;
            targetScale = Vector3.Scale(baseScale, new Vector3(1f - tuning.takeoffStretch, 1f + tuning.takeoffStretch, 1f));
            squashRemaining = Mathf.Min(tuning.squashDuration, tuning.takeoffStretchDuration);
        }

        void OnHookStateChanged(HookState state)
        {
            if (state == HookState.Stuck && tuning != null && !tuning.reducedEffects && hook != null)
                EmitDust(hook.ActivePoint, Mathf.RoundToInt(tuning.hookDustCount), tuning.hookDustColor, hook.ActiveNormal);
        }

        void EmitDust(Vector2 position, int count, Color color, Vector2 bias)
        {
            if (tuning == null || tuning.reducedEffects || burst == null) return;
            if (bias.sqrMagnitude > 0f) position += bias.normalized * tuning.particleOriginNudge;
            burst.Emit(tuning.dustSprite, position, count, tuning.dustLifetime, tuning.dustSpeed, color,
                tuning.particleSizeMin, tuning.particleSizeMax, tuning.particleSortingOrder);
        }

        void ApplyVisualScale()
        {
            if (visualRoot == null) return;
            Vector3 pullScale = animDriver != null ? animDriver.PullScaleMultiplier : Vector3.one;
            visualRoot.localScale = Vector3.Scale(currentScale, pullScale);
        }
    }
}
