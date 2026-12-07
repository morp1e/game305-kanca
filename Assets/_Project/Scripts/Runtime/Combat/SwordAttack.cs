using System;
using System.Collections.Generic;
using Game.Core;
using Game.Dialogue;
using Game.Input;
using Game.Hook;
using Game.Player;
using Game.VFX;
using UnityEngine;

namespace Game.Combat
{
    public class SwordAttack : MonoBehaviour
    {
        public enum AttackState { Idle, Startup, Active, Recovery, ComboLinger }
        const float BlockedKnockbackDistance = .45f;
        const float BlockedKnockbackScale = .25f;
        const float MinimumBlockedKnockbackSpeed = 2f;

        [SerializeField] SwordTuning tuning;
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerArmRig armRig;
        [SerializeField] PlayerMotor body;
        [SerializeField] Camera aimCamera;
        [SerializeField] FloatEvent traumaEvent;
        [SerializeField] Vector2Event kickEvent;
        [SerializeField] SwordVoiceEvents voiceEvents;
        readonly HashSet<int> hitIds = new HashSet<int>();
        readonly Collider2D[] hits = new Collider2D[32];
        readonly List<MonoBehaviour> componentBuffer = new List<MonoBehaviour>(16);
        readonly List<PendingKnockback> pending = new List<PendingKnockback>(4);
        ContactFilter2D hitFilter;
        HitstopService hitstop;
        ParticleBurst hitBurst;
        FeelVfxTuning feelTuning;
        GrappleHook hook;
        LaunchStrikeWindow launchStrike;
        PlayerAnimDriver animDriver;
        ComboStep[] activeComboSteps;
        float elapsed, aimAngle, previousElapsed;
        int stepIndex, swingDirection;
        double recoveryStartedAt = double.NegativeInfinity;
        double attackQueuedAt = double.NegativeInfinity;
        bool swinging, waitingForHitstop, hookCancelPending, attackQueued, groundAttack;
        float comboLingerUntil, finisherLockUntil;
        int nextStep;
        AttackState attackState;
        string stateReason = "spawn";
        public bool IsSwinging => swinging;
        public AttackState State => attackState;
        public string StateReason => stateReason;
        public float PlaybackSpeed => groundAttack ? Mathf.Max(0.1f, CurrentTuning.playbackSpeed) : 1f;
        public float AttackElapsed => elapsed;
        public bool IsSlashActive => swinging && elapsed >= StartupTime(CurrentTuning) &&
            elapsed < StartupTime(CurrentTuning) + ActiveTime(CurrentTuning);
        public int CurrentStep => stepIndex;
        float BladeHitboxLength => tuning != null ? tuning.BladeHitboxLength(tuning.bladeRadius) : 0f;

        public bool TryGetCurrentHitbox(out Vector2 start, out Vector2 tip, out float radius, bool includeInactive = false)
        {
            start = tip = Vector2.zero;
            radius = tuning != null ? tuning.bladeRadius : 0f;
            if (tuning == null || !swinging || (!includeInactive && !IsSlashActive)) return false;
            ComboStep step = CurrentTuning;
            float angle = CurrentPoseAngle(step);
            BladeEndpoints(PivotPosition(), angle, BladeHitboxLength, out start, out tip);
            return true;
        }
        public bool LastHitWasLaunchStrike { get; private set; }
        public event Action<int, Vector2, float, float, float, float, float> SlashStarted;
        public event Action<Vector2, Vector2, bool> HitOccurred;
        public event Action<Vector2, Vector2, bool> LaunchStrikeHitOccurred;
        public event Action<Vector2, Vector2> BlockedHitOccurred;

        sealed class PendingKnockback { public Rigidbody2D body; public Vector2 impulse; }

        void Awake()
        {
            // Ground remains a solid collision layer, but a BreakableWall on it must
            // still be discoverable by the sword. Non-damageable ground is skipped below.
            int layers = tuning != null ? tuning.hitLayers.value : ~0;
            hitFilter = new ContactFilter2D(); hitFilter.SetLayerMask(layers | LayerMask.GetMask("Ground")); hitFilter.useTriggers = true;
            hitstop = HitstopService.Ensure(gameObject); hitstop.Ended += ApplyPendingKnockback;
            hitBurst = GetComponent<ParticleBurst>() ?? gameObject.AddComponent<ParticleBurst>();
            PlayerFeelVfx feel = GetComponent<PlayerFeelVfx>();
            feelTuning = feel != null ? feel.Tuning : null;
            hook = GetComponent<GrappleHook>();
            animDriver = GetComponentInChildren<PlayerAnimDriver>();
            launchStrike = GetComponent<LaunchStrikeWindow>();
            if (launchStrike == null) launchStrike = gameObject.AddComponent<LaunchStrikeWindow>();
            launchStrike.Configure(tuning);
            if (hook != null) hook.StateChanged += OnHookStateChanged;
        }

        void OnDestroy() { if (hitstop != null) hitstop.Ended -= ApplyPendingKnockback; if (hook != null) hook.StateChanged -= OnHookStateChanged; }

        void FixedUpdate()
        {
            if (tuning == null || input == null || body == null) return;
            if (!swinging)
            {
                QueueAttackInput();
                if (!body.IsGrounded) { nextStep = 0; comboLingerUntil = 0f; }
                if (attackQueued && Time.realtimeSinceStartupAsDouble - attackQueuedAt > tuning.inputBuffer)
                    ClearQueuedAttack("input-buffer-expired");
                if (attackQueued && Time.time >= finisherLockUntil)
                {
                    int requestedStep = Time.time <= comboLingerUntil ? nextStep : 0;
                    attackQueued = false;
                    attackQueuedAt = double.NegativeInfinity;
                    TryBeginSwing(requestedStep);
                }
                else if (attackState == AttackState.ComboLinger && Time.time > comboLingerUntil)
                    SetState(AttackState.Idle, "linger-expired");
                return;
            }

            QueueAttackInput();
            if (groundAttack && !body.IsGrounded) { EndSwing(false); return; }
            ComboStep step = CurrentTuning;
            previousElapsed = elapsed; elapsed += Time.fixedDeltaTime;
            animDriver?.SetAttackFrameAt(elapsed * PlaybackSpeed);
            float startup = StartupTime(step), active = ActiveTime(step), recovery = RecoveryTime(step);
            int phase = Phase(elapsed, startup, active, recovery);
            SetState(phase == 0 ? AttackState.Startup : phase == 1 ? AttackState.Active : AttackState.Recovery,
                phase == 0 ? "startup" : phase == 1 ? "active" : "recovery");
            if (phase == 2 && recoveryStartedAt == double.NegativeInfinity) recoveryStartedAt = Time.realtimeSinceStartupAsDouble;
            if (phase >= 2 && hookCancelPending) { hookCancelPending = false; EndSwing(false); return; }
            if (phase == 2 && input.HasJumpActionAfter(recoveryStartedAt, tuning.inputBuffer))
            {
                input.ConsumeJumpAction();
                EndSwing(false);
                return;
            }

            float activeEnd = startup + active;
            float cancelAt = activeEnd + CancelRecoveryTime(step);
            if (attackQueued && Time.realtimeSinceStartupAsDouble - attackQueuedAt > tuning.inputBuffer)
                ClearQueuedAttack("input-buffer-expired");
            if (attackQueued && stepIndex < ActiveSteps.Length - 1 && elapsed >= cancelAt)
            {
                attackQueued = false;
                attackQueuedAt = double.NegativeInfinity;
                FinishSwingForCancel();
                TryBeginSwing(stepIndex + 1);
                return;
            }

            if (elapsed < startup + active)
            {
                float angle = CurrentPoseAngle(step);
                armRig?.SetSwordArmOverride(angle);
                SweepHit(previousElapsed, elapsed, step);
            }
            else if (elapsed < startup + active + recovery)
                armRig?.SetSwordArmOverride(SwingAngle(aimAngle, step.arcDegrees, 1f, swingDirection));
            if (elapsed >= startup + active + recovery) EndSwing();
        }

        void ClearQueuedAttack(string reason)
        {
            attackQueued = false;
            attackQueuedAt = double.NegativeInfinity;
            if (tuning != null && tuning.logCombatState)
                Debug.Log($"[SwordAttack] state={attackState} reason={reason} step={stepIndex + 1} clip={animDriver?.ActiveClipName ?? "-"}", this);
        }

        void QueueAttackInput()
        {
            if (attackQueued) { input.ConsumeAttack(tuning.inputBuffer); return; }
            if (input.TryConsumeAttack(tuning.inputBuffer, out double pressedAt))
            {
                attackQueued = true;
                attackQueuedAt = pressedAt;
            }
        }

        void TryBeginSwing(int requestedStep)
        {
            bool grounded = body.IsGrounded;
            groundAttack = grounded && tuning.groundComboSteps != null && tuning.groundComboSteps.Length > 0;
            activeComboSteps = groundAttack
                ? tuning.groundComboSteps
                : tuning.comboSteps;
            if (activeComboSteps == null || activeComboSteps.Length == 0) return;
            int step = Mathf.Clamp(requestedStep, 0, activeComboSteps.Length - 1);
            BeginSwing(step);
        }

        void OnHookStateChanged(HookState state)
        {
            if (state != HookState.Thrown || !swinging) return;
            if (Phase(elapsed, StartupTime(CurrentTuning), ActiveTime(CurrentTuning), RecoveryTime(CurrentTuning)) >= 2 || recoveryStartedAt != double.NegativeInfinity) { EndSwing(false); }
            else hookCancelPending = true;
        }

        ComboStep[] ActiveSteps => activeComboSteps != null ? activeComboSteps : tuning.groundComboSteps;
        ComboStep CurrentTuning => ActiveSteps[Mathf.Clamp(stepIndex, 0, ActiveSteps.Length - 1)];

        float StartupTime(ComboStep step) => groundAttack
            ? Mathf.Max(0, step.startupFrames) / Mathf.Max(1f, step.clipFps) / PlaybackSpeed
            : Mathf.Max(0f, step.windup);
        float ActiveTime(ComboStep step) => groundAttack
            ? Mathf.Max(1, step.activeFrames) / Mathf.Max(1f, step.clipFps) / PlaybackSpeed
            : Mathf.Max(0.001f, step.active);
        float RecoveryTime(ComboStep step) => groundAttack
            ? Mathf.Max(0, step.recoveryFrames) / Mathf.Max(1f, step.clipFps) / PlaybackSpeed
            : Mathf.Max(0f, step.recovery);
        float CancelRecoveryTime(ComboStep step) => groundAttack
            ? Mathf.Max(0, step.cancelFrame) / Mathf.Max(1f, step.clipFps) / PlaybackSpeed
            : step.recovery * 0.4f;
        static int Phase(float time, float startup, float active, float recovery)
        {
            if (time < startup) return 0;
            if (time < startup + active) return 1;
            if (time < startup + active + recovery) return 2;
            return 3;
        }
        void SetState(AttackState next, string reason)
        {
            if (attackState == next && stateReason == reason) return;
            attackState = next;
            stateReason = reason;
            if (tuning != null && tuning.logCombatState)
                Debug.Log($"[SwordAttack] state={attackState} reason={stateReason} step={stepIndex + 1} clip={animDriver?.ActiveClipName ?? "-"}", this);
        }

        float CurrentPoseAngle(ComboStep step) => armRig != null && armRig.TryGetCurrentSwordAngle(out float angle)
            ? angle
            : AngleAtTime(aimAngle, step.arcDegrees, elapsed, StartupTime(step), ActiveTime(step), swingDirection, tuning.windupPullbackDegrees);

        void BeginSwing(int step)
        {
            stepIndex = step;
            Vector2 pivot = PivotPosition();
            Vector2 delta = input.PointerWorld(aimCamera) - pivot;
            Vector2 aim = delta.sqrMagnitude > Mathf.Epsilon ? delta.normalized : Vector2.right * body.Facing;
            int blockers = tuning.aimAssistBlockingLayers.value | (hook != null ? hook.HookableLayers.value : 0);
            aim = ApplyAimAssist(pivot, aim, tuning.aimAssistDegrees, tuning.aimAssistRange, tuning.hitLayers.value, blockers);
            aimAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            swingDirection = SwingDirectionFor(step, aimAngle);
            elapsed = previousElapsed = 0f; recoveryStartedAt = double.NegativeInfinity; hookCancelPending = false; hitIds.Clear(); swinging = true;
            SetState(AttackState.Startup, "attack-start");
            ComboStep settings = CurrentTuning;
            armRig?.SetSwordArmOverride(CurrentPoseAngle(settings));
            float handTipDistance = armRig != null && armRig.SwordHandTip != null
                ? Vector2.Distance(pivot, armRig.SwordHandTip.position)
                : 0.12f * BladeHitboxLength;
            SlashStarted?.Invoke(step, pivot, aimAngle, settings.arcDegrees, StartupTime(settings),
                ActiveTime(settings), handTipDistance);
            animDriver?.SetAttackFrameAt(0f);
        }

        void EndSwing()
        {
            bool finisher = stepIndex >= ActiveSteps.Length - 1;
            nextStep = finisher ? 0 : stepIndex + 1;
            comboLingerUntil = finisher ? 0f : Time.time + tuning.lingerWindow;
            if (finisher) finisherLockUntil = Time.time + tuning.finisherLockout;
            swinging = false; armRig?.SetSwordArmOverride(null);
            SetState(finisher ? AttackState.Idle : AttackState.ComboLinger,
                finisher ? "finisher-lockout" : "recovery-ended");
            if (hitIds.Count == 0) voiceEvents?.Miss();
        }

        void FinishSwingForCancel()
        {
            swinging = false;
            armRig?.SetSwordArmOverride(null);
            SetState(AttackState.Startup, "combo-cancel");
        }

        void EndSwing(bool continueCombo)
        {
            EndSwing();
            if (!continueCombo)
            {
                nextStep = 0;
                comboLingerUntil = 0f;
                finisherLockUntil = 0f;
                attackQueued = false;
                attackQueuedAt = double.NegativeInfinity;
            }
        }

        void SweepHit(float fromTime, float toTime, ComboStep step)
        {
            float startup = StartupTime(step), active = ActiveTime(step);
            if (armRig != null && armRig.TryGetCurrentSwordAngle(out float poseAngle))
            {
                float poseFrom = Mathf.Max(fromTime, startup), poseTo = Mathf.Min(toTime, startup + active);
                if (poseTo >= poseFrom) CheckBladeAt(poseAngle, step);
                return;
            }
            float from = Mathf.Max(fromTime, startup), to = Mathf.Min(toTime, startup + active);
            if (to < from) return;
            float fromProgress = (from - startup) / Mathf.Max(active, Mathf.Epsilon);
            float toProgress = (to - startup) / Mathf.Max(active, Mathf.Epsilon);
            List<float> angles = SweepSampleAngles(aimAngle, step.arcDegrees, fromProgress, toProgress, swingDirection, tuning.maxSweepStepDegrees);
            for (int i = 0; i < angles.Count; i++) CheckBladeAt(angles[i], step);
        }

        void CheckBladeAt(float angle, ComboStep step)
        {
            float bladeLength = BladeHitboxLength;
            BladeEndpoints(PivotPosition(), angle, bladeLength, out Vector2 start, out Vector2 tip);
            Vector2 center = (start + tip) * 0.5f;
            Vector2 size = new Vector2(bladeLength + tuning.bladeRadius * 2f, tuning.bladeRadius * 2f);
            int count = Physics2D.OverlapCapsule(center, size, CapsuleDirection2D.Horizontal, angle, hitFilter, hits);
            for (int i = 0; i < count; i++)
            {
                Collider2D collider = hits[i]; if (collider == null) continue;
                componentBuffer.Clear();
                collider.GetComponentsInParent(false, componentBuffer);
                MonoBehaviour target = null; IDamageable damageable = null;
                for (int b = 0; b < componentBuffer.Count; b++) if (componentBuffer[b] is IDamageable found) { target = componentBuffer[b]; damageable = found; break; }
                if (target == null || !hitIds.Add(target.GetInstanceID())) continue;
                Vector2 hitPoint = collider.ClosestPoint(tip);
                Vector2 direction = (new Vector2(Mathf.Cos(aimAngle * Mathf.Deg2Rad), Mathf.Sin(aimAngle * Mathf.Deg2Rad)) + Vector2.up * step.knockbackUpBias).normalized;
                bool launchBonus = launchStrike != null && launchStrike.ConsumeContact();
                LaunchStrikeBonus bonus = launchBonus
                    ? LaunchStrikeLogic.CalculateBonus(step.damage, step.knockback, step.hitstop, step.stun,
                        tuning.traumaOnHit, tuning.cameraKick, tuning.launchStrikeDamageMultiplier,
                        tuning.launchStrikeKnockbackMultiplier, tuning.launchStrikeHitstopBonus,
                        tuning.launchStrikeStunBonus, tuning.launchStrikeTraumaMultiplier,
                        tuning.launchStrikeCameraKickMultiplier)
                    : default;
                float damage = launchBonus ? bonus.Damage : step.damage;
                float knockback = launchBonus ? bonus.Knockback : step.knockback;
                float hitstopSeconds = launchBonus ? bonus.Hitstop : step.hitstop;
                float stun = launchBonus ? bonus.Stun : step.stun;
                LastHitWasLaunchStrike = false;
                float before = GetHealth(target);
                HitResult hitResult;
                if (target is Game.Enemies.EnemyHealth enemyHealth)
                    hitResult = enemyHealth.TakeHit(new HitInfo(damage, direction, 0f, this, stun, hitstopSeconds));
                else
                {
                    damageable.TakeHit(new HitInfo(damage, direction, 0f, this, stun, hitstopSeconds));
                    hitResult = HitResult.Damaged;
                }
                if (hitResult == HitResult.Blocked)
                {
                    EmitImpact(hitPoint, true);
                    if (body != null && !body.ExternalControl)
                    {
                        Vector2 awayFromBlocker = body.Position - (Vector2)target.transform.position;
                        awayFromBlocker.y = 0f;
                        if (Mathf.Abs(awayFromBlocker.x) <= Mathf.Epsilon)
                            awayFromBlocker.x = direction.x == 0f ? -1f : -Mathf.Sign(direction.x);
                        awayFromBlocker.x = Mathf.Sign(awayFromBlocker.x);

                        float knockbackSpeed = Mathf.Max(MinimumBlockedKnockbackSpeed,
                            step.knockback * BlockedKnockbackScale);
                        float controlLock = BlockedKnockbackDistance / knockbackSpeed;
                        body.ApplyKnockback(awayFromBlocker * knockbackSpeed, controlLock);
                    }
                    BlockedHitOccurred?.Invoke(hitPoint, direction);
                    continue;
                }
                if (hitResult == HitResult.Ignored) continue;
                bool finisherHit = launchBonus;
                LastHitWasLaunchStrike = finisherHit;
                bool killed = hitResult == HitResult.Killed || IsDead(target, before);
                EmitImpact(hitPoint, false);
                var targetBrain = target.GetComponentInParent<Game.Enemies.EnemyBrain>();
                bool hasSuperArmor = targetBrain != null && targetBrain.HasTelegraphSuperArmor;
                Rigidbody2D targetBody = target.GetComponentInParent<Rigidbody2D>();
                if (!hasSuperArmor && targetBody != null && targetBody.bodyType == RigidbodyType2D.Dynamic)
                    pending.Add(new PendingKnockback { body = targetBody, impulse = direction * knockback });
                if (hitstopSeconds > 0f && hitstop != null)
                {
                    bool accepted = hitstop.Request(hitstopSeconds, killed ? tuning.killSlowDuration : 0f, tuning.killSlowScale, tuning.hitstopScale);
                    if (accepted) waitingForHitstop = true;
                    else ApplyPendingKnockback();
                }
                else ApplyPendingKnockback();
                traumaEvent?.Raise(finisherHit ? bonus.Trauma : tuning.traumaOnHit);
                kickEvent?.Raise(direction * (finisherHit ? bonus.CameraKick : tuning.cameraKick));
                voiceEvents?.Hit();
                HitOccurred?.Invoke(hitPoint, direction, killed);
                if (finisherHit) LaunchStrikeHitOccurred?.Invoke(hitPoint, direction, killed);
            }
        }

        void ApplyPendingKnockback()
        {
            for (int i = 0; i < pending.Count; i++) if (pending[i].body != null && pending[i].body.simulated)
                pending[i].body.AddForce(pending[i].impulse, ForceMode2D.Impulse);
            pending.Clear(); waitingForHitstop = false;
        }

        void EmitImpact(Vector2 point, bool metal)
        {
            if (hitBurst == null || feelTuning == null || feelTuning.reducedEffects) return;
            Color color = metal ? feelTuning.metalHitColor : feelTuning.fleshHitColor;
            hitBurst.Emit(feelTuning.deathSprite != null ? feelTuning.deathSprite : feelTuning.dustSprite,
                point, feelTuning.hitParticleCount, feelTuning.hitParticleLifetime, feelTuning.hitParticleSpeed,
                color, feelTuning.particleSizeMin, feelTuning.particleSizeMax, feelTuning.particleSortingOrder + 1);
        }

        static float GetHealth(MonoBehaviour target)
        {
            if (target is Game.Enemies.EnemyHealth enemy) return enemy.Health;
            if (target is TrainingDummy dummy) return dummy.Health;
            var boss = target.GetComponentInParent<Game.Boss.BossBrain>();
            if (boss != null) return boss.Health;
            return float.NaN;
        }
        static bool IsDead(MonoBehaviour target, float before)
        {
            if (target is Game.Enemies.EnemyHealth enemy) return enemy.IsDead;
            if (target is TrainingDummy dummy) return dummy.Health <= 0f;
            var boss = target.GetComponentInParent<Game.Boss.BossBrain>();
            if (boss != null) return boss.State == Game.Boss.BossState.Dead;
            float after = GetHealth(target); return !float.IsNaN(before) && before > 0f && after <= 0f;
        }

        Vector2 PivotPosition() => armRig != null && armRig.SwordArmPivot != null ? (Vector2)armRig.SwordArmPivot.position : body.Position;

        public Vector2 SlashTrailPosition
        {
            get
            {
                if (armRig != null && armRig.SwordHandTip != null)
                    return armRig.SwordHandTip.position;
                return PivotPosition();
            }
        }
        public static Vector2 ApplyAimAssist(Vector2 origin, Vector2 aim, float coneDegrees, float range, int targetLayers = ~0, int blockingLayers = 0)
        {
            if (coneDegrees <= 0f || range <= 0f) return aim.normalized;
            Collider2D[] nearby = Physics2D.OverlapCircleAll(origin, range);
            float bestDistance = float.PositiveInfinity; Vector2 best = aim.normalized;
            for (int i = 0; i < nearby.Length; i++)
            {
                MonoBehaviour[] components = nearby[i].GetComponentsInParent<MonoBehaviour>(); bool damageable = false;
                if ((targetLayers & (1 << nearby[i].gameObject.layer)) == 0) continue;
                for (int j = 0; j < components.Length; j++) if (components[j] is IDamageable) { damageable = true; break; }
                if (!damageable) continue;
                Vector2 delta = (Vector2)nearby[i].bounds.center - origin; float distance = delta.magnitude;
                if (distance <= Mathf.Epsilon || distance >= bestDistance || Vector2.Angle(aim, delta) > coneDegrees) continue;
                if (blockingLayers != 0 && Physics2D.Linecast(origin, nearby[i].bounds.center, blockingLayers).collider != null) continue;
                bestDistance = distance; best = delta / distance;
            }
            return best;
        }

        public static int PhaseFromTime(float time, float windup, float active, float recovery) =>
            time < windup ? 0 : time < windup + active ? 1 : time < windup + active + recovery ? 2 : 3;
        /// <summary>Savuruş yönü: ikinci vuruş ters yay; sola nişanda yay aynalanır, böylece ilk vuruş her iki yanda da yukarıdan aşağı iner.</summary>
        public static int SwingDirectionFor(int step, float aimAngle)
        {
            int stroke = step == 1 ? -1 : 1;
            return Mathf.Cos(aimAngle * Mathf.Deg2Rad) < -0.01f ? -stroke : stroke;
        }

        public static float SwingAngle(float aimAngle, float arcDegrees, float progress, int direction)
        {
            float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress)); float half = arcDegrees * 0.5f;
            return direction >= 0 ? aimAngle + half - arcDegrees * eased : aimAngle - half + arcDegrees * eased;
        }
        public static float AngleAtTime(float aim, float arc, float time, float windup, float active, int direction, float pullback)
        {
            if (time < windup) return SwingAngle(aim, arc, 0f, direction) + direction * pullback * (1f - Mathf.SmoothStep(0f, 1f, windup <= 0f ? 1f : Mathf.Clamp01(time / windup)));
            return SwingAngle(aim, arc, (time - windup) / Mathf.Max(active, Mathf.Epsilon), direction);
        }
        public static void BladeEndpoints(Vector2 pivot, float angle, float length, out Vector2 start, out Vector2 tip)
        { start = pivot; tip = pivot + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * length; }
        public static List<float> SweepSampleAngles(float aim, float arc, float fromProgress, float toProgress, int direction, float maxStepDegrees)
        {
            float span = Mathf.Abs(toProgress - fromProgress) * arc; int steps = Mathf.Max(1, Mathf.CeilToInt(span * 1.5f / Mathf.Max(0.1f, maxStepDegrees)));
            var result = new List<float>(steps + 1);
            for (int i = 0; i <= steps; i++) result.Add(SwingAngle(aim, arc, Mathf.Lerp(fromProgress, toProgress, i / (float)steps), direction));
            return result;
        }
        void OnDisable() { armRig?.SetSwordArmOverride(null); if (waitingForHitstop && hitstop != null && !hitstop.IsActive) ApplyPendingKnockback(); }
    }
}
