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
    [DefaultExecutionOrder(100)]
    public sealed class PlayerAnimDriver : MonoBehaviour
    {
        [SerializeField, Tooltip("Oyuncu hareket durumu.")] PlayerMotor motor;
        [SerializeField, Tooltip("Oyuncu hasar ve ölüm durumu.")] PlayerHealth health;
        [SerializeField, Tooltip("Yön bilgisi için kol rig'i.")] PlayerArmRig armRig;
        [SerializeField, Tooltip("Animasyon setini oynatan bileşen.")] SpriteAnimPlayer animPlayer;
        [SerializeField, Tooltip("Kanca durumlarını sağlayan oyuncu kancası.")] GrappleHook hook;
        [SerializeField, Tooltip("Kanca kullanırken ayrı kılıç ucunu saklayan görsel.")] SwordVisual swordVisual;
        [SerializeField, Tooltip("Saldırı kliplerini durum makinesinden süren savaş bileşeni.")] PlayerCombat swordAttack;
        [SerializeField, Min(0f), Tooltip("Bu yatay hızın üstünde koşu klibi oynar.")] float runSpeedThreshold = 0.1f;
        [SerializeField, Tooltip("John'un kare başına gövde ve el soketleri.")] SpriteSocketSet socketSet;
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
        float runStartRemaining;
        float baseLean;
        public Vector3 PullScaleMultiplier { get; private set; } = Vector3.one;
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
            return direction * Mathf.Clamp(drawnAngle - spriteLeanDegrees, -maxAddedLeanDegrees, maxAddedLeanDegrees);
        }

        public static bool CanPlayLanding(bool hasBeenAirborne, bool hookActive, bool isHurt) =>
            hasBeenAirborne && !hookActive && !isHurt;

        public static string SelectHookClip(HookState state)
        {
            switch (state)
            {
                case HookState.Stuck: return "pull_hold";
                case HookState.Pulling: return "pull";
                case HookState.Launch: return "air";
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
            runStartRemaining = 0f;
            ClearAttack();
            ActiveClipName = null;
            Play("idle");
        }

        void Awake()
        {
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            if (health == null) health = GetComponentInParent<PlayerHealth>();
            if (armRig == null) armRig = GetComponentInParent<PlayerArmRig>();
            if (socketSet == null && armRig != null) socketSet = armRig.SocketSet;
            if (animPlayer == null) animPlayer = GetComponent<SpriteAnimPlayer>();
            if (hook == null) hook = GetComponentInParent<GrappleHook>();
            if (swordAttack == null) swordAttack = GetComponentInParent<PlayerCombat>();
            if (swordVisual == null)
            {
                PlayerMotor player = GetComponentInParent<PlayerMotor>();
                if (player != null) swordVisual = player.GetComponentInChildren<SwordVisual>(true);
            }
            respawn = GetComponentInParent<RespawnController>();
            bodyRenderer = animPlayer != null ? animPlayer.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        }

        void LateUpdate()
        {
            if (!string.IsNullOrEmpty(attackClip) && swordAttack != null)
                SetAttackFrame(swordAttack.CurrentAnimationFrame);
            if (armRig != null) armRig.ApplyCurrentSpriteSockets();
            ApplySwordHandPose();
            if (armRig != null) armRig.ApplyCurrentSpriteSockets();
        }

        public void SetAttackFrameAt(float elapsed)
        {
            if (attackClip != "air_attack" && !string.IsNullOrEmpty(attackClip) && animPlayer != null)
                animPlayer.SetFrameAtTime(attackClip, elapsed);
        }

        public void SetAttackFrame(int frame)
        {
            if (!string.IsNullOrEmpty(attackClip) && animPlayer != null)
                animPlayer.SetFrameIndex(attackClip, frame);
        }

        void ApplySwordHandPose()
        {
            if (armRig == null || string.IsNullOrEmpty(attackClip) || bodyRenderer == null || bodyRenderer.sprite == null || socketSet == null)
            {
                ClearCustomHandPose();
                return;
            }
            if (!TrySourceFrameIndex(bodyRenderer.sprite.name, out int sourceFrame) ||
                !socketSet.TryGetWorldPosition(sourceFrame, "sword_grip", bodyRenderer.sprite,
                    bodyRenderer.transform, bodyRenderer.flipX, out Vector3 world))
            {
                ClearCustomHandPose();
                return;
            }
            int facing = armRig.Facing;
            SpriteAnimClip clip = animPlayer != null ? FindClip(animPlayer, attackClip) : null;
            int poseIndex = FindFrameIndex(clip, bodyRenderer.sprite);
            float progress = clip == null || clip.frames.Length <= 1 ? 0.5f : (float)poseIndex / (clip.frames.Length - 1);
            float swingDirection = PlayerCombat.SwingDirectionFor(attackStep, attackAimAngle);
            float swingAngle = attackAimAngle + swingDirection * attackArc * (progress - 0.5f);
            float bladeAngle = swingAngle;
            if (socketSet.TryGetSwordAngleDegrees(sourceFrame, out float authoredAngle, out _))
            {
                float authoredWorld = SpriteSocketSet.MirrorSwordAngle(authoredAngle, facing);
                float facingAxis = facing < 0 ? 180f : 0f;
                float aimDelta = Mathf.DeltaAngle(facingAxis, attackAimAngle);
                bladeAngle = Mathf.LerpAngle(swingAngle, authoredWorld + aimDelta, 0.2f);
            }
            armRig.SetSwordHandWorldPose(world, bladeAngle, facing);
            customHandPose = true;
        }

        static SpriteAnimClip FindClip(SpriteAnimPlayer player, string name)
        {
            var field = typeof(SpriteAnimPlayer).GetField("set", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            SpriteAnimSet set = field != null ? field.GetValue(player) as SpriteAnimSet : null;
            return set != null ? set.Find(name) : null;
        }

        static int FindFrameIndex(SpriteAnimClip clip, Sprite sprite)
        {
            if (clip == null || clip.frames == null) return 0;
            for (int i = 0; i < clip.frames.Length; i++) if (clip.frames[i] == sprite) return i;
            return 0;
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
            if (swordAttack != null) swordAttack.AttackStarted += HandleAttackStarted;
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
            if (swordAttack != null) swordAttack.AttackStarted -= HandleAttackStarted;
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
            if (clip == "run")
            {
                if (runStartRemaining <= 0f && ActiveClipName == "idle")
                    runStartRemaining = animPlayer.GetClipDuration("run_start");
                if (runStartRemaining > 0f)
                {
                    clip = "run_start";
                    runStartRemaining = Mathf.Max(0f, runStartRemaining - Time.deltaTime);
                }
            }
            else runStartRemaining = 0f;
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

        void HandleAttackStarted(int step, float aimAngle, float arcDegrees, float duration)
        {
            if (dead || hurtRemaining > 0f || animPlayer == null) return;
            string selected = SelectAttackClip(step, motor != null && !motor.IsGrounded);
            if (animPlayer.GetClipDuration(selected) <= 0f) return;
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
            baseLean = transform.localEulerAngles.z;
            basePoseCaptured = true;
        }

        void ApplyPullVisualPose(float deltaTime)
        {
            if (!basePoseCaptured) CaptureBaseVisualPose();
            PlayerRigTuning tuning = VisualTuning;
            float targetLean = 0f;
            float targetStretch = 0f;
            if (hook != null && motor != null && hook.State != HookState.InHand && tuning != null)
            {
                Vector2 pullDirection = hook.ActivePoint - motor.Position;
                if (pullDirection.sqrMagnitude > Mathf.Epsilon)
                {
                    pullDirection.Normalize();
                    float spriteLean = 0f;
                    if (bodyRenderer != null && bodyRenderer.sprite != null && socketSet != null &&
                        TrySourceFrameIndex(bodyRenderer.sprite.name, out int frameIndex))
                        socketSet.TryGetSpriteLeanDegrees(frameIndex, out spriteLean);
                    targetLean = PullRootLean(pullDirection, armRig != null ? armRig.Facing : 1,
                        spriteLean, tuning.maxPullLeanDegrees);
                }

                if (hook.State == HookState.Pulling)
                {
                    float speed01 = Mathf.Clamp01(motor.Velocity.magnitude / Mathf.Max(float.Epsilon, tuning.pullPoseMaxSpeed));
                    targetStretch = tuning.maxPullStretch * speed01;
                }
            }

            float smoothTime = tuning != null ? tuning.pullPoseSmoothTime : 0f;
            float currentLean = Mathf.SmoothDampAngle(Mathf.DeltaAngle(transform.localEulerAngles.z, baseLean), targetLean,
                ref visualLeanVelocity, smoothTime, Mathf.Infinity, deltaTime);
            visualStretch = Mathf.SmoothDamp(visualStretch, targetStretch, ref visualStretchVelocity,
                smoothTime, Mathf.Infinity, deltaTime);
            // Forward-positive lean is opposite Unity's positive Z rotation for an upright sprite.
            transform.localRotation = Quaternion.Euler(0f, 0f, baseLean - currentLean);

            float squash = tuning != null ? tuning.maxPullHorizontalSquash : 0f;
            float stretchScale = Mathf.Max(0f, 1f + visualStretch);
            PullScaleMultiplier = new Vector3(
                Mathf.Max(0f, 1f - visualStretch * squash), stretchScale, 1f);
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
