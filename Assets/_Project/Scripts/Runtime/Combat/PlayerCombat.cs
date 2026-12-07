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
    public class PlayerCombat : MonoBehaviour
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
        AttackDefinition selectedDefinition;
        bool chainableDefinition;
        int activeStepCount;
        float elapsed, aimAngle, previousElapsed;
        int stepIndex, swingDirection;
        int attackFacing = 1;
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
        public float PlaybackSpeed => Mathf.Max(0.1f, CurrentDefinition != null ? CurrentDefinition.playbackSpeed : 1f);
        public float AttackElapsed => elapsed;
        public bool IsSlashActive => swinging && elapsed >= StartupTime() && elapsed < StartupTime() + ActiveTime();
        public int CurrentStep => stepIndex;
        AttackDefinition CurrentDefinition => selectedDefinition;

        public bool TryGetCurrentHitbox(out Vector2 start, out Vector2 tip, out float radius, bool includeInactive = false)
        {
            start = tip = Vector2.zero;
            radius = 0f;
            if (tuning == null || !swinging || (!includeInactive && !IsSlashActive)) return false;
            AttackDefinition definition = CurrentDefinition;
            if (definition == null || definition.hitboxes == null || definition.hitboxes.Length == 0) return false;
            int frame = Mathf.Clamp(Mathf.FloorToInt((elapsed - StartupTime()) * 60f * PlaybackSpeed), 0, definition.activeFrames - 1);
            int boxIndex = Array.FindIndex(definition.hitboxes, box => box.activeFrame == frame);
            if (boxIndex < 0) return false;
            AttackFrameHitbox box = definition.hitboxes[boxIndex];
            Vector2 center = body.Position + AttackDefinition.MirrorOffset(box.offset, attackFacing);
            float angle = attackFacing < 0 ? 180f - box.angle : box.angle;
            Vector2 forward = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            float length = Mathf.Max(0f, box.size.x - box.size.y);
            start = center - forward * (length * .5f);
            tip = center + forward * (length * .5f);
            radius = box.size.y * .5f;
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
            previousElapsed = elapsed; elapsed += Time.fixedDeltaTime;
            animDriver?.SetAttackFrameAt(elapsed * PlaybackSpeed);
            float startup = StartupTime(), active = ActiveTime(), recovery = RecoveryTime();
            int phase = Phase(elapsed, startup, active, recovery);
            SetState(phase == 0 ? AttackState.Startup : phase == 1 ? AttackState.Active : AttackState.Recovery,
                phase == 0 ? "startup" : phase == 1 ? "active" : "recovery");
            if (phase == 2 && recoveryStartedAt == double.NegativeInfinity) recoveryStartedAt = Time.realtimeSinceStartupAsDouble;
            float cancelAt = startup + active + CancelRecoveryTime();
            if (phase >= 2 && elapsed >= cancelAt && hookCancelPending) { hookCancelPending = false; EndSwing(false); return; }
            if (phase == 2 && elapsed >= cancelAt && input.HasJumpActionAfter(recoveryStartedAt, tuning.inputBuffer))
            {
                input.ConsumeJumpAction();
                EndSwing(false);
                return;
            }

            float activeEnd = startup + active;
            float chainAt = activeEnd + ChainRecoveryTime();
            if (attackQueued && Time.realtimeSinceStartupAsDouble - attackQueuedAt > tuning.inputBuffer)
                ClearQueuedAttack("input-buffer-expired");
            if (attackQueued && chainableDefinition && stepIndex < activeStepCount - 1 && elapsed >= chainAt)
            {
                attackQueued = false;
                attackQueuedAt = double.NegativeInfinity;
                FinishSwingForCancel();
                TryBeginSwing(stepIndex + 1);
                return;
            }

            if (elapsed < startup + active)
            {
                float angle = CurrentPoseAngle();
                armRig?.SetSwordArmOverride(angle);
                SweepHit(previousElapsed, elapsed);
            }
            else if (elapsed < startup + active + recovery)
                armRig?.SetSwordArmOverride(SwingAngle(aimAngle, CurrentDefinition.visualArcDegrees, 1f, swingDirection));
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
            Vector2 origin = PivotPosition();
            Vector2 pointer = input.PointerWorld(aimCamera) - origin;
            float directionAngle = pointer.sqrMagnitude > Mathf.Epsilon ? Mathf.Repeat(Mathf.Atan2(pointer.y, pointer.x) * Mathf.Rad2Deg, 360f) : 0f;
            selectedDefinition = SelectDirectionalDefinition(tuning, grounded, directionAngle, requestedStep);
            bool up = grounded && directionAngle >= 60f && directionAngle <= 120f;
            bool pogo = !grounded && directionAngle >= 240f && directionAngle <= 300f;
            bool airSide = !grounded && !pogo;
            groundAttack = grounded;
            if (selectedDefinition == null) return;
            activeStepCount = groundAttack ? tuning.groundAttacks.Length : airSide ? 2 : 1;
            int step = Mathf.Clamp(requestedStep, 0, activeStepCount - 1);
            if (up || pogo) step = 0;
            if (groundAttack && !up) selectedDefinition = tuning.groundAttacks[step];
            if (!selectedDefinition.Validate(out string error))
            {
                if (!string.IsNullOrEmpty(error)) Debug.LogError("Invalid AttackDefinition: " + error, selectedDefinition);
                return;
            }
            chainableDefinition = (grounded && !up) || airSide;
            BeginSwing(step);
        }

        public static AttackDefinition SelectDirectionalDefinition(SwordTuning settings, bool grounded, float angle, int comboStep)
        {
            if (settings == null || settings.directionalAttacks == null) return null;
            angle = Mathf.Repeat(angle, 360f);
            if (angle >= 60f && angle <= 120f && settings.directionalAttacks.Length > 0) return settings.directionalAttacks[0];
            if (!grounded && angle >= 240f && angle <= 300f && settings.directionalAttacks.Length > 1) return settings.directionalAttacks[1];
            if (!grounded && settings.directionalAttacks.Length > 2) return settings.directionalAttacks[2];
            if (grounded && settings.groundAttacks != null && comboStep >= 0 && comboStep < settings.groundAttacks.Length)
                return settings.groundAttacks[comboStep];
            return null;
        }

        void OnHookStateChanged(HookState state)
        {
            if (state != HookState.Thrown || !swinging) return;
            if (elapsed >= StartupTime() + ActiveTime() + CancelRecoveryTime()) { EndSwing(false); }
            else hookCancelPending = true;
        }

        float StartupTime() => CurrentDefinition.startupFrames / 60f / PlaybackSpeed;
        float ActiveTime() => CurrentDefinition.activeFrames / 60f / PlaybackSpeed;
        float RecoveryTime() => CurrentDefinition.recoveryFrames / 60f / PlaybackSpeed;
        float CancelRecoveryTime() => Mathf.Max(0, CurrentDefinition.cancelFrame - CurrentDefinition.startupFrames - CurrentDefinition.activeFrames) / 60f / PlaybackSpeed;
        float ChainRecoveryTime() => Mathf.Max(0, CurrentDefinition.chainFrame - CurrentDefinition.startupFrames - CurrentDefinition.activeFrames) / 60f / PlaybackSpeed;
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

        float CurrentPoseAngle() => armRig != null && armRig.TryGetCurrentSwordAngle(out float angle)
            ? angle
            : AngleAtTime(aimAngle, CurrentDefinition.visualArcDegrees, elapsed, StartupTime(), ActiveTime(), swingDirection, tuning.windupPullbackDegrees);

        void BeginSwing(int step)
        {
            stepIndex = step;
            Vector2 pivot = PivotPosition();
            Vector2 delta = input.PointerWorld(aimCamera) - pivot;
            Vector2 aim = delta.sqrMagnitude > Mathf.Epsilon ? delta.normalized : Vector2.right * body.Facing;
            int blockers = tuning.aimAssistBlockingLayers.value | (hook != null ? hook.HookableLayers.value : 0);
            aim = ApplyAimAssist(pivot, aim, tuning.aimAssistDegrees, tuning.aimAssistRange, tuning.hitLayers.value, blockers);
            aimAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            attackFacing = Mathf.Cos(aimAngle * Mathf.Deg2Rad) < 0f ? -1 : 1;
            swingDirection = SwingDirectionFor(step, aimAngle);
            elapsed = previousElapsed = 0f; recoveryStartedAt = double.NegativeInfinity; hookCancelPending = false; hitIds.Clear(); swinging = true;
            SetState(AttackState.Startup, "attack-start");
            armRig?.SetSwordArmOverride(CurrentPoseAngle());
            float handTipDistance = armRig != null && armRig.SwordHandTip != null
                ? Vector2.Distance(pivot, armRig.SwordHandTip.position)
                : 0.12f * (CurrentDefinition.hitboxes != null && CurrentDefinition.hitboxes.Length > 0 ? CurrentDefinition.hitboxes[0].size.x : 0f);
            SlashStarted?.Invoke(step, pivot, aimAngle, CurrentDefinition.visualArcDegrees, StartupTime(),
                ActiveTime(), handTipDistance);
            animDriver?.SetAttackFrameAt(0f);
        }

        void EndSwing()
        {
            bool finisher = !chainableDefinition || stepIndex >= activeStepCount - 1;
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

        void SweepHit(float fromTime, float toTime)
        {
            float startup = StartupTime(), active = ActiveTime();
            float from = Mathf.Max(fromTime, startup), to = Mathf.Min(toTime, startup + active);
            if (to < from) return;
            CheckAttackFrame();
        }

        void CheckAttackFrame()
        {
            AttackDefinition definition = CurrentDefinition;
            if (definition == null || !definition.Validate(out _)) return;
            {
                int activeFrame = Mathf.Clamp(Mathf.FloorToInt((elapsed - StartupTime()) * 60f * PlaybackSpeed), 0, definition.activeFrames - 1);
                foreach (AttackFrameHitbox authored in definition.hitboxes)
                {
                    if (authored.activeFrame != activeFrame) continue;
                    Vector2 local = AttackDefinition.MirrorOffset(authored.offset, attackFacing);
                    Vector2 authoredCenter = body.Position + local;
                    float authoredAngle = (attackFacing < 0 ? 180f - authored.angle : authored.angle);
                    int authoredCount = authored.shape == AttackHitboxShape.Box
                        ? Physics2D.OverlapBox(authoredCenter, authored.size, authoredAngle, hitFilter, hits)
                        : Physics2D.OverlapCapsule(authoredCenter, authored.size, CapsuleDirection2D.Horizontal, authoredAngle, hitFilter, hits);
                    ResolveHits(authoredCount, hits, definition, authoredCenter);
                }
                return;
            }
        }

        void ResolveHits(int count, Collider2D[] results, AttackDefinition definition, Vector2 hitPointHint)
        {
            for (int i = 0; i < count; i++)
            {
                Collider2D collider = results[i]; if (collider == null) continue;
                componentBuffer.Clear();
                Hurtbox hurtbox = collider.GetComponentInParent<Hurtbox>();
                MonoBehaviour target = hurtbox != null ? hurtbox.Owner : null;
                IDamageable damageable = hurtbox != null ? hurtbox.Damageable : null;
                if (damageable == null)
                {
                    collider.GetComponentsInParent(false, componentBuffer);
                    for (int b = 0; b < componentBuffer.Count; b++)
                        if (componentBuffer[b] is IDamageable found) { target = componentBuffer[b]; damageable = found; break; }
                    if (target != null && hurtbox == null && target.GetComponentInChildren<Hurtbox>(true) != null)
                        continue;
                }
                if (target == null || !hitIds.Add(target.GetInstanceID())) continue;
                Vector2 hitPoint = collider.ClosestPoint(hitPointHint);
                Vector2 authoredKnockback = new Vector2(definition.knockback.x * attackFacing, definition.knockback.y);
                Vector2 direction = authoredKnockback.normalized;
                bool launchBonus = launchStrike != null && launchStrike.ConsumeContact();
                float baseDamage = definition.damage;
                float baseKnockback = definition.knockback.magnitude;
                float baseHitstop = definition.hitstopFrames / 60f;
                float baseStun = definition.stun;
                LaunchStrikeBonus bonus = launchBonus
                    ? LaunchStrikeLogic.CalculateBonus(baseDamage, baseKnockback, baseHitstop, baseStun,
                        tuning.traumaOnHit, tuning.cameraKick, tuning.launchStrikeDamageMultiplier,
                        tuning.launchStrikeKnockbackMultiplier, tuning.launchStrikeHitstopBonus,
                        tuning.launchStrikeStunBonus, tuning.launchStrikeTraumaMultiplier,
                        tuning.launchStrikeCameraKickMultiplier)
                    : default;
                float damage = launchBonus ? bonus.Damage : baseDamage;
                float knockback = launchBonus ? bonus.Knockback : baseKnockback;
                float hitstopSeconds = launchBonus ? bonus.Hitstop : baseHitstop;
                float stun = launchBonus ? bonus.Stun : baseStun;
                LastHitWasLaunchStrike = false;
                float before = GetHealth(target);
                HitResult hitResult;
                if (target is Game.Enemies.EnemyHealth enemyHealth)
                    hitResult = enemyHealth.TakeHit(new HitInfo(damage, direction, 0f, this, stun, hitstopSeconds));
                else
                {
                    hitResult = damageable.TakeHit(new HitInfo(damage, direction, knockback, this, stun, hitstopSeconds));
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
                            definition.knockback.magnitude * BlockedKnockbackScale);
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
                if (definition != null && tuning.directionalAttacks != null && tuning.directionalAttacks.Length > 1 &&
                    definition == tuning.directionalAttacks[1] && body != null && body.MovementTuning != null)
                {
                    body.Velocity = new Vector2(body.Velocity.x, body.MovementTuning.JumpSpeed);
                    EndSwing(false);
                    return;
                }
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

        void OnDrawGizmos()
        {
            if (!swinging || !IsSlashActive || CurrentDefinition == null || CurrentDefinition.hitboxes == null) return;
            int frame = Mathf.Clamp(Mathf.FloorToInt((elapsed - StartupTime()) * 60f * PlaybackSpeed), 0, CurrentDefinition.activeFrames - 1);
            int facing = attackFacing;
            foreach (AttackFrameHitbox box in CurrentDefinition.hitboxes)
            {
                if (box.activeFrame != frame) continue;
                Vector2 center = (body != null ? body.Position : (Vector2)transform.position) + AttackDefinition.MirrorOffset(box.offset, facing);
                float angle = (facing < 0 ? 180f - box.angle : box.angle);
                Gizmos.color = Color.red;
                Matrix4x4 old = Gizmos.matrix;
                Gizmos.matrix = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, angle), Vector3.one);
                if (box.shape == AttackHitboxShape.Box) Gizmos.DrawWireCube(Vector3.zero, box.size);
                else
                {
                    float radius = box.size.y * .5f;
                    float halfLine = Mathf.Max(0f, box.size.x * .5f - radius);
                    Gizmos.DrawWireSphere(Vector3.left * halfLine, radius);
                    Gizmos.DrawWireSphere(Vector3.right * halfLine, radius);
                    Gizmos.DrawLine(Vector3.left * halfLine + Vector3.up * radius, Vector3.right * halfLine + Vector3.up * radius);
                    Gizmos.DrawLine(Vector3.left * halfLine - Vector3.up * radius, Vector3.right * halfLine - Vector3.up * radius);
                }
                Gizmos.matrix = old;
            }
        }
    }
}
