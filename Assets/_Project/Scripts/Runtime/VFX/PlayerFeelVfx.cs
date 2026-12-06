using Game.Hook;
using Game.Player;
using UnityEngine;

namespace Game.VFX
{
    /// <summary>Oyuncunun iniş, koşu, duvar kayması ve kanca tozunu yönetir.</summary>
    public sealed class PlayerFeelVfx : MonoBehaviour
    {
        [SerializeField] FeelVfxTuning tuning;
        [SerializeField] GrappleHook hook;
        PlayerMotor motor;
        ParticleBurst burst;
        float runRemaining;
        float wallRemaining;
        float lastDownwardSpeed;
        public ParticleBurst Burst => burst;

        void Awake()
        {
            motor = GetComponentInParent<PlayerMotor>();
            if (hook == null) hook = GetComponentInParent<GrappleHook>();
            burst = GetComponent<ParticleBurst>() ?? gameObject.AddComponent<ParticleBurst>();
        }

        void OnEnable()
        {
            if (motor != null) motor.Landed += OnLanded;
            if (hook != null) hook.StateChanged += OnHookStateChanged;
        }

        void OnDisable()
        {
            if (motor != null) motor.Landed -= OnLanded;
            if (hook != null) hook.StateChanged -= OnHookStateChanged;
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

        void EmitDust(Vector2 position, int count, Color color, Vector2 bias)
        {
            if (tuning == null || tuning.reducedEffects || burst == null) return;
            if (bias.sqrMagnitude > 0f) position += bias.normalized * tuning.particleOriginNudge;
            burst.Emit(tuning.dustSprite, position, count, tuning.dustLifetime, tuning.dustSpeed, color,
                tuning.particleSizeMin, tuning.particleSizeMax, tuning.particleSortingOrder);
        }

    }
}
