using System;
using System.Globalization;
using Game.Visual;
using Game.Level;
using Game.Hook;
using Game.Combat;
using UnityEngine;

namespace Game.Player
{
    /// <summary>Oyuncu durumunu görsel klip adlarına bağlar; hareket davranışını değiştirmez.</summary>
    public sealed class PlayerAnimDriver : MonoBehaviour
    {
        [SerializeField, Tooltip("Oyuncu hareket durumu.")] PlayerMotor motor;
        [SerializeField, Tooltip("Oyuncu hasar ve ölüm durumu.")] PlayerHealth health;
        [SerializeField, Tooltip("Yön bilgisi için kol rig'i.")] PlayerArmRig armRig;
        [SerializeField, Tooltip("Animasyon setini oynatan bileşen.")] SpriteAnimPlayer animPlayer;
        [SerializeField, Tooltip("Kanca durumlarını sağlayan oyuncu kancası.")] GrappleHook hook;
        [SerializeField, Tooltip("Kanca kullanırken ayrı kılıç ucunu saklayan görsel.")] SwordVisual swordVisual;
        [SerializeField, Tooltip("Kombo adımını animasyon klibine bağlayan kılıç saldırısı.")] SwordAttack swordAttack;
        [SerializeField, Min(0f), Tooltip("Bu yatay hızın üstünde koşu klibi oynar.")] float runSpeedThreshold = 0.1f;

        [Serializable] sealed class HandPointFile { public HandPointClip[] clips; }
        [Serializable] sealed class HandPointClip { public string name; public HandPoint[] frames; }
        [Serializable] sealed class HandPoint { public int frame; public float x; public float y; }
        [SerializeField, Tooltip("John'un attack kareleri için JSON el noktaları.")] TextAsset swordHandPoints;
        HandPointClip[] handPointClips;
        SpriteRenderer bodyRenderer;
        float attackAimAngle;
        float attackArc;
        int attackStep;
        bool customHandPose;

        float hurtRemaining;
        float attackRemaining;
        string attackClip;
        float landRemaining;
        float pullReleaseRemaining;
        float visualLeanVelocity;
        float visualStretchVelocity;
        float visualStretch;
        float baseLean;
        Vector3 baseVisualScale = Vector3.one;
        bool dead;
        bool basePoseCaptured;
        bool hasBeenAirborne;
        RespawnController respawn;

        public string ActiveClipName { get; private set; }
        public event Action VisualPoseUpdated;

        public static string SelectClip(
            Vector2 velocity,
            bool isGrounded,
            bool isWallSliding,
            bool isHurt,
            bool isDead,
            float runSpeedThreshold)
        {
            if (isDead) return "death";
            if (isHurt) return "hurt";
            if (isWallSliding) return "wall_slide";
            if (!isGrounded) return velocity.y > 0.01f ? "jump" : "fall";
            return Mathf.Abs(velocity.x) > runSpeedThreshold ? "run" : "idle";
        }

        public static bool IsFacingLeft(int facing) => facing < 0;

        public static string SelectAttackClip(int step, bool isAirborne)
        {
            if (isAirborne) return "air_attack";
            return "attack_" + (Mathf.Clamp(step, 0, 2) + 1);
        }

        public static float PullRootLean(Vector2 pullDirection, int facing, float spriteLeanDegrees, float maxAddedLeanDegrees)
        {
            if (pullDirection.sqrMagnitude <= Mathf.Epsilon) return 0f;
            int direction = facing < 0 ? -1 : 1;
            pullDirection.Normalize();
            float drawnAngle = Mathf.Atan2(pullDirection.x * direction, pullDirection.y) * Mathf.Rad2Deg;
            return direction * Mathf.Clamp(spriteLeanDegrees - drawnAngle, -maxAddedLeanDegrees, maxAddedLeanDegrees);
        }

        public static bool CanPlayLanding(bool hasBeenAirborne, bool hookActive, bool isHurt) =>
            hasBeenAirborne && !hookActive && !isHurt;

        public static string SelectHookClip(HookState state)
        {
            switch (state)
            {
                case HookState.Stuck: return "pull_hold";
                case HookState.Pulling: return "pull";
                default: return null;
            }
        }

        public float PlayDeath(float maximumDuration)
        {
            if (animPlayer == null) return 0f;
            float clipDuration = animPlayer.GetClipDuration("death");
            if (clipDuration <= 0f) return 0f;
            float duration = Mathf.Min(Mathf.Max(0f, maximumDuration), Mathf.Max(0.5f, clipDuration));
            if (duration <= 0f) return 0f;
            dead = true;
            ActiveClipName = "death";
            animPlayer.Play("death", duration);
            return duration;
        }

        public void ResetAfterRespawn()
        {
            dead = false;
            hurtRemaining = 0f;
            landRemaining = 0f;
            hasBeenAirborne = false;
            pullReleaseRemaining = 0f;
            ClearAttack();
            ActiveClipName = null;
            Play("idle");
        }

        void Awake()
        {
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (health == null) health = GetComponentInParent<PlayerHealth>();
            if (armRig == null) armRig = GetComponentInParent<PlayerArmRig>();
            if (animPlayer == null) animPlayer = GetComponent<SpriteAnimPlayer>();
            if (hook == null) hook = GetComponentInParent<GrappleHook>();
            if (swordAttack == null) swordAttack = GetComponentInParent<SwordAttack>();
            if (swordVisual == null)
            {
                PlayerMotor player = GetComponentInParent<PlayerMotor>();
                if (player != null) swordVisual = player.GetComponentInChildren<SwordVisual>(true);
            }
            respawn = GetComponentInParent<RespawnController>();
            bodyRenderer = animPlayer != null ? animPlayer.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
            if (swordHandPoints == null) swordHandPoints = Resources.Load<TextAsset>("sword-hand-points");
            if (swordHandPoints != null)
            {
                HandPointFile file = JsonUtility.FromJson<HandPointFile>(swordHandPoints.text);
                handPointClips = file != null ? file.clips : null;
            }
        }

        void LateUpdate() => ApplySwordHandPose();

        void ApplySwordHandPose()
        {
            if (armRig == null || string.IsNullOrEmpty(attackClip) || bodyRenderer == null || bodyRenderer.sprite == null || handPointClips == null)
            {
                ClearCustomHandPose();
                return;
            }
            HandPointClip clip = null;
            foreach (HandPointClip candidate in handPointClips)
                if (candidate != null && string.Equals(candidate.name, attackClip, StringComparison.Ordinal)) { clip = candidate; break; }
            if (clip == null || clip.frames == null || clip.frames.Length == 0 ||
                !TrySourceFrameIndex(bodyRenderer.sprite.name, out int sourceFrame))
            {
                ClearCustomHandPose();
                return;
            }

            int poseIndex = -1;
            for (int i = 0; i < clip.frames.Length; i++)
                if (clip.frames[i].frame == sourceFrame) { poseIndex = i; break; }
            if (poseIndex < 0) { ClearCustomHandPose(); return; }

            HandPoint point = clip.frames[poseIndex];
            int facing = armRig.Facing;
            Vector2 worldHand = bodyRenderer.transform.TransformPoint(HandPointLocalPosition(point.x, point.y, facing));
            float progress = clip.frames.Length <= 1 ? 0.5f : (float)poseIndex / (clip.frames.Length - 1);
            float swingDirection = SwordAttack.SwingDirectionFor(attackStep, attackAimAngle);
            float bladeAngle = attackAimAngle + swingDirection * attackArc * (progress - 0.5f);
            armRig.SetSwordHandWorldPose(worldHand, bladeAngle, facing);
            customHandPose = true;
        }

        void ClearCustomHandPose()
        {
            if (!customHandPose) return;
            if (armRig != null) armRig.ClearSwordHandWorldPose();
            customHandPose = false;
        }

        public static bool TrySourceFrameIndex(string spriteName, out int frame)
        {
            frame = -1;
            if (string.IsNullOrEmpty(spriteName)) return false;
            int separator = spriteName.LastIndexOf('_');
            return separator >= 0 && int.TryParse(spriteName.Substring(separator + 1), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out frame);
        }

        public static Vector3 HandPointLocalPosition(float pixelX, float pixelY, int facing) =>
            new Vector3((pixelX + 0.5f - 32f) / 16f * (facing < 0 ? -1 : 1),
                (64f - pixelY - 0.5f) / 16f, 0f);

        void Start()
        {
            CaptureBaseVisualPose();
        }

        void OnEnable()
        {
            if (health != null)
            {
                health.Damaged += HandleDamaged;
                health.Died += HandleDied;
            }
            if (hook != null) hook.StateChanged += HandleHookStateChanged;
            if (swordAttack != null) swordAttack.SlashStarted += HandleSlashStarted;
            if (motor != null) motor.Landed += HandleLanded;
            UpdateBladeSuppression();
        }

        void OnDisable()
        {
            if (health != null)
            {
                health.Damaged -= HandleDamaged;
                health.Died -= HandleDied;
            }
            if (hook != null) hook.StateChanged -= HandleHookStateChanged;
            if (swordAttack != null) swordAttack.SlashStarted -= HandleSlashStarted;
            if (motor != null) motor.Landed -= HandleLanded;
            if (swordVisual != null) swordVisual.SetBladeSuppressed(false);
            ClearAttack();
        }

        void Update()
        {
            if (animPlayer == null || motor == null) return;
            animPlayer.SetFlip(armRig != null && IsFacingLeft(armRig.Facing));
            if (respawn == null) respawn = GetComponentInParent<RespawnController>();
            if (respawn != null && respawn.IsDead) dead = true;
            if (dead && respawn != null && !respawn.IsDead)
            {
                dead = false;
                hurtRemaining = 0f;
                ActiveClipName = null;
            }

            if (health != null && health.CurrentHealth <= 0f)
            {
                dead = true;
                ClearAttack();
            }
            if (!motor.IsGrounded) hasBeenAirborne = true;
            string clip;
            if (dead)
            {
                clip = SelectClip(
                    motor.Velocity,
                    motor.IsGrounded,
                    motor.IsWallSliding,
                    false,
                    true,
                    runSpeedThreshold);
            }
            else
            {
                hurtRemaining = Mathf.Max(0f, hurtRemaining - Time.deltaTime);
                landRemaining = Mathf.Max(0f, landRemaining - Time.deltaTime);
                attackRemaining = Mathf.Max(0f, attackRemaining - Time.deltaTime);
                if (attackRemaining <= 0f) attackClip = null;
                bool isHurt = hurtRemaining > 0f;
                if (isHurt)
                {
                    pullReleaseRemaining = 0f;
                    ClearAttack();
                }
                if (!isHurt && attackRemaining > 0f && attackClip != null
                    && (hook == null || hook.State == HookState.InHand))
                {
                    clip = attackClip;
                }
                else if (landRemaining > 0f && !isHurt && (hook == null || hook.State == HookState.InHand))
                {
                    clip = "land";
                    landRemaining = Mathf.Max(0f, landRemaining - Time.deltaTime);
                }
                else if (pullReleaseRemaining > 0f && !isHurt)
                {
                    clip = "pull_release";
                    pullReleaseRemaining = Mathf.Max(0f, pullReleaseRemaining - Time.deltaTime);
                }
                else
                {
                    string hookClip = hook != null ? SelectHookClip(hook.State) : null;
                    clip = !isHurt && hookClip != null
                        ? hookClip
                        : SelectClip(
                            motor.Velocity,
                            motor.IsGrounded,
                            motor.IsWallSliding,
                            isHurt,
                            false,
                            runSpeedThreshold);
                }
            }

            ApplyPullVisualPose(Time.deltaTime);
            UpdateBladeSuppression();

            if (clip == "death")
            {
                Play(clip);
                VisualPoseUpdated?.Invoke();
                return;
            }
            if (clip == "hurt")
            {
                Play(clip, hurtRemaining);
                VisualPoseUpdated?.Invoke();
                return;
            }
            Play(clip);
            VisualPoseUpdated?.Invoke();
        }

        void HandleDamaged()
        {
            hurtRemaining = health != null ? health.HurtControlLockSeconds : 0f;
            ClearAttack();
        }

        void HandleDied()
        {
            dead = true;
            ClearAttack();
        }

        void HandleSlashStarted(int step, Vector2 pivot, float aimAngle, float arcDegrees,
            float windup, float active, float handTipDistance)
        {
            if (dead || hurtRemaining > 0f || animPlayer == null) return;
            string selected = SelectAttackClip(step, motor != null && !motor.IsGrounded);
            float duration = animPlayer.GetClipDuration(selected);
            if (duration <= 0f) return;
            attackClip = selected;
            attackStep = step;
            attackAimAngle = aimAngle;
            attackArc = arcDegrees;
            attackRemaining = duration;
            ActiveClipName = selected;
            animPlayer.Play(selected, true);
        }

        void HandleLanded()
        {
            bool hookActive = hook != null && hook.State != HookState.InHand;
            if (animPlayer == null || !CanPlayLanding(hasBeenAirborne, hookActive, hurtRemaining > 0f)) return;
            hasBeenAirborne = false;
            landRemaining = animPlayer.GetClipDuration("land");
            if (landRemaining > 0f) Play("land", landRemaining);
        }

        void HandleHookStateChanged(HookState state)
        {
            if (dead) return;
            if (state != HookState.InHand) ClearAttack();
            if (state == HookState.Launch)
            {
                PlayerRigTuning tuning = VisualTuning;
                pullReleaseRemaining = tuning != null ? tuning.pullReleaseDuration : 0f;
                if (pullReleaseRemaining > 0f) Play("pull_release", pullReleaseRemaining);
                else Play("pull_release");
            }
            else
            {
                string hookClip = SelectHookClip(state);
                if (hookClip != null) Play(hookClip);
            }
            UpdateBladeSuppression();
        }

        void ClearAttack()
        {
            attackRemaining = 0f;
            attackClip = null;
        }

        PlayerRigTuning VisualTuning => armRig != null ? armRig.Tuning : null;

        void CaptureBaseVisualPose()
        {
            baseVisualScale = transform.localScale;
            baseLean = transform.localEulerAngles.z;
            basePoseCaptured = true;
        }

        void ApplyPullVisualPose(float deltaTime)
        {
            if (!basePoseCaptured) CaptureBaseVisualPose();
            PlayerRigTuning tuning = VisualTuning;
            float targetLean = 0f;
            float targetStretch = 0f;
            if (hook != null && motor != null && hook.State == HookState.Pulling && tuning != null)
            {
                Vector2 pullDirection = hook.ActivePoint - motor.Position;
                if (pullDirection.sqrMagnitude > Mathf.Epsilon)
                {
                    pullDirection.Normalize();
                    targetLean = PullRootLean(pullDirection, armRig != null ? armRig.Facing : 1,
                        tuning.pullSpriteLeanDegrees, tuning.maxPullLeanDegrees);
                }

                float speed01 = Mathf.Clamp01(motor.Velocity.magnitude / Mathf.Max(float.Epsilon, tuning.pullPoseMaxSpeed));
                targetStretch = tuning.maxPullStretch * speed01;
            }

            float smoothTime = tuning != null ? tuning.pullPoseSmoothTime : 0f;
            float currentLean = Mathf.SmoothDampAngle(transform.localEulerAngles.z, baseLean + targetLean,
                ref visualLeanVelocity, smoothTime, Mathf.Infinity, deltaTime);
            visualStretch = Mathf.SmoothDamp(visualStretch, targetStretch, ref visualStretchVelocity,
                smoothTime, Mathf.Infinity, deltaTime);
            transform.localRotation = Quaternion.Euler(0f, 0f, currentLean);

            float squash = tuning != null ? tuning.maxPullHorizontalSquash : 0f;
            float stretchScale = Mathf.Max(0f, 1f + visualStretch);
            transform.localScale = new Vector3(
                baseVisualScale.x * Mathf.Max(0f, 1f - visualStretch * squash),
                baseVisualScale.y * stretchScale,
                baseVisualScale.z);
        }

        void UpdateBladeSuppression()
        {
            if (swordVisual == null) return;
            bool hookActive = (hook != null && hook.State != HookState.InHand) || pullReleaseRemaining > 0f;
            swordVisual.SetBladeSuppressed(hookActive);
        }

        void Play(string clipName)
        {
            if (ActiveClipName == clipName) return;
            ActiveClipName = clipName;
            animPlayer.Play(clipName);
        }

        void Play(string clipName, float durationSeconds)
        {
            if (ActiveClipName == clipName) return;
            ActiveClipName = clipName;
            animPlayer.Play(clipName, durationSeconds);
        }
    }
}
