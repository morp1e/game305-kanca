using System;
using Game.Core;
using Game.Combat;
using Game.Input;
using Game.Player;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Hook
{
    /// <summary>Sol eldeki kancanın uçuş, saplanma, çekiş ve geri çağırma durum makinesi.</summary>
    [DefaultExecutionOrder(-10)]
    public class GrappleHook : MonoBehaviour
    {
        [SerializeField] GrappleHookTuning tuning;
        [SerializeField] HookAimTuning aimTuning;
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerMotor body;
        [SerializeField] PlayerArmRig armRig;
        [SerializeField, FormerlySerializedAs("sword")] Transform hookVisual;
        [SerializeField] Camera aimCamera;
        [SerializeField] FloatEvent traumaEvent;
        [SerializeField] Transform reticle;

        public HookState State { get; private set; } = HookState.InHand;
        public LayerMask HookableLayers => tuning != null ? tuning.hookableLayers : 0;
        public HookPullable ActivePullable => activePullable;
        public Transform HookVisual => hookVisual;
        public Vector2 AimPoint => input != null && aimCamera != null ? AimWorldPoint() : (Vector2)transform.position;
        public Transform AimReticle => reticle;
        /// <summary>İmlecin ekran konumu; nişan göstergesinin etkinlik algısı için.</summary>
        public Vector2 PointerScreen => input != null ? input.PointerScreen : Vector2.zero;
        public Vector2 ActivePoint { get; private set; }
        public GrappleHookTuning Tuning => tuning;
        public HookAimTuning AimTuning => aimTuning;
        public Vector2? AssistedTargetPoint { get; private set; }
        public Vector2 ActiveNormal { get; private set; }
        public float PullElapsed => pullElapsed;
        public float PullProgress => pullStartDistance <= Mathf.Epsilon
            ? 1f
            : Mathf.Clamp01(1f - Vector2.Distance(body != null ? body.Position : transform.position, ActivePoint) / pullStartDistance);
        public event Action<HookState> StateChanged;
        public event Action<float> PullProgressChanged;
        public event Action<Collider2D> NonHookableHit;

        readonly RaycastHit2D[] pullHits = new RaycastHit2D[8];
        readonly RaycastHit2D[] throwHits = new RaycastHit2D[8];
        Collider2D activeSurface;
        HookPullable activePullable;
        Vector2 pullableLocalOffset;
        Vector2 throwDirection;
        Vector2 pullDirection;
        float flightDistance;
        float pullStartDistance;
        float pullElapsed;
        float freezeRemaining;
        float cooldownRemaining;
        ContactFilter2D groundFilter;
        ContactFilter2D throwFilter;

        void Awake()
        {
            if (aimTuning == null) aimTuning = Resources.Load<HookAimTuning>("HookAimTuning");
            if (tuning == null || input == null || body == null || hookVisual == null || aimCamera == null)
                Debug.LogError("[GrappleHook] tuning, input, body, hookVisual ve aimCamera atanmalı; kanca çalışmayacak.", this);
            groundFilter = new ContactFilter2D();
            groundFilter.SetLayerMask(LayerMask.GetMask("Ground"));
            groundFilter.useTriggers = false;
            // Proje ayarında queriesHitTriggers açık; kanca checkpoint ve dönüş bölgesi gibi görünmez trigger'lara çarpmasın.
            ConfigureThrowFilter();
            if (hookVisual != null) hookVisual.position = HandPosition();
        }

        void Update()
        {
            UpdateReticle();
        }

        // Kanca başı oyuncunun çocuğudur; saplıyken her kare dünya noktasına sabitlenmezse oyuncuyla
        // birlikte taşınır ve zincir uzunluğu sabit kalır (çekişte "çubuk" görüntüsü).
        void LateUpdate()
        {
            if (hookVisual == null) return;
            if (IsAnchoredState(State)) hookVisual.position = ActivePoint;
        }

        public static bool IsAnchoredState(HookState state) => state == HookState.Stuck || state == HookState.Pulling;

        void FixedUpdate()
        {
            if (tuning == null || input == null || body == null || hookVisual == null) return;
            var dt = Time.fixedDeltaTime;
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
            if (input.ConsumeThrow(tuning.inputBufferTime))
            {
                if (State == HookState.InHand && cooldownRemaining <= 0f) FireHook();
                else if (State != HookState.InHand && State != HookState.Returning) EnterReturning();
            }

            switch (State)
            {
                case HookState.InHand: TickInHand(); break;
                case HookState.Thrown: TickThrown(dt); break;
                case HookState.Stuck: TickStuck(dt); break;
                case HookState.Pulling: TickPulling(dt); break;
                case HookState.Reeling: TickReeling(dt); break;
                case HookState.Launch: TickLaunch(); break;
                case HookState.Returning: TickReturning(dt); break;
            }
        }

        void TickInHand()
        {
            hookVisual.position = HandPosition();
            if (armRig != null && armRig.HookHandTip != null) hookVisual.right = armRig.HookHandTip.right;
            else hookVisual.right = Vector2.right * bodyFacing();
        }

        void FireHook()
        {
            var origin = HandPosition();
            var delta = AimDirection() * Vector2.Distance(ShoulderPosition(), AimPoint);
            if (delta.sqrMagnitude <= Mathf.Epsilon) delta = Vector2.right * bodyFacing();
            throwDirection = delta.normalized;
            flightDistance = 0f;
            hookVisual.position = origin;
            hookVisual.right = throwDirection;
            activeSurface = null;
            ChangeState(HookState.Thrown);
        }

        void TickThrown(float dt)
        {
            var distance = Mathf.Min(tuning.throwSpeed * dt, Mathf.Max(0f, tuning.maxRange - flightDistance));
            ConfigureThrowFilter();
            var hit = HookAimQuery.FirstHit(hookVisual.position, throwDirection, distance, tuning.hookRadius, throwFilter, throwHits, body);
            if (hit.collider != null)
            {
                hookVisual.position = hit.point;
                if (hit.collider.GetComponentInParent<NonHookable>() != null)
                {
                    NonHookableHit?.Invoke(hit.collider);
                    EnterReturning();
                }
                else if ((tuning.pullableLayers.value & (1 << hit.collider.gameObject.layer)) != 0 && hit.collider.GetComponentInParent<HookPullable>() is HookPullable pullable && pullable.isActiveAndEnabled) StickPullable(hit, pullable);
                else if ((tuning.hookableLayers.value & (1 << hit.collider.gameObject.layer)) != 0) Stick(hit);
                else EnterReturning();
                return;
            }

            hookVisual.position += (Vector3)(throwDirection * distance);
            hookVisual.right = throwDirection;
            flightDistance += distance;
            if (flightDistance >= tuning.maxRange) EnterReturning();
        }

        public HookAimResult GetAimResult()
        {
            if (tuning == null || body == null) return new HookAimResult { State = HookAimState.None };
            ConfigureThrowFilter();
            var origin = HandPosition();
            var target = origin + AimDirection() * Vector2.Distance(ShoulderPosition(), AimPoint);
            return HookAimQuery.Query(
                origin, target, tuning.maxRange, tuning.hookRadius, throwFilter, throwHits,
                tuning.hookableLayers, tuning.pullableLayers, body);
        }

        void Stick(RaycastHit2D hit)
        {
            activePullable = null;
            activeSurface = hit.collider;
            ActivePoint = hit.point;
            ActiveNormal = hit.normal;
            hookVisual.position = ActivePoint;
            freezeRemaining = tuning.impactFreeze;
            body.ExternalControl = true;
            body.Velocity = Vector2.zero;
            traumaEvent?.Raise(tuning.traumaOnStick);
            ChangeState(HookState.Stuck);
        }

        void StickPullable(RaycastHit2D hit, HookPullable pullable)
        {
            activePullable = pullable;
            // Büyük ağır hedefte (boss, kalkanlı) çekiş gövde merkezine değil saplanılan noktaya gider.
            pullableLocalOffset = pullable.Body != null ? hit.point - pullable.Body.position : Vector2.zero;
            pullable.NotifyHooked();
            activeSurface = hit.collider;
            ActivePoint = hit.point;
            ActiveNormal = hit.normal;
            hookVisual.position = ActivePoint;
            if (pullable.WeightClass == HookWeightClass.Light)
            {
                body.ExternalControl = false;
                pullElapsed = 0f;
                ChangeState(HookState.Reeling);
            }
            else
            {
                freezeRemaining = tuning.impactFreeze;
                body.ExternalControl = true;
                body.Velocity = Vector2.zero;
                ChangeState(HookState.Stuck);
            }
        }

        void TickReeling(float dt)
        {
            var target = activePullable != null ? activePullable.Body : null;
            if (target == null) { EnterReturning(); return; }
            ActivePoint = target.position;
            hookVisual.position = ActivePoint;
            hookVisual.right = (Vector2)target.position - body.Position;
            pullElapsed += dt;
            Vector2 delta = HandPosition() - target.position;
            if (delta.magnitude <= tuning.pullableArriveDistance || pullElapsed >= tuning.pullableMaxTime)
            {
                target.linearVelocity = delta.sqrMagnitude > 0f ? -delta.normalized * tuning.pullableReleaseSpeed : Vector2.zero;
                var components = target.GetComponentsInParent<MonoBehaviour>();
                for (int i = 0; i < components.Length; i++)
                    if (components[i] is IDamageable damageable) { damageable.TakeHit(new HitInfo(0f, Vector2.zero, 0f, this, tuning.pullableStunDuration)); break; }
                ReleasePullable(); activeSurface = null;
                cooldownRemaining = tuning.hookCooldown;
                ChangeState(HookState.InHand);
                return;
            }
            float speed = activePullable.PullSpeedOverride > 0f ? activePullable.PullSpeedOverride : tuning.lightPullSpeed;
            target.linearVelocity = delta.normalized * speed;
        }

        void TickStuck(float dt)
        {
            if (activeSurface == null) { EnterReturning(); return; }
            if (activePullable != null && activePullable.Body != null)
                ActivePoint = activePullable.Body.position + pullableLocalOffset;
            hookVisual.position = ActivePoint;
            body.ExternalControl = true;
            body.Velocity = Vector2.zero;
            freezeRemaining -= dt;
            if (freezeRemaining <= 0f)
            {
                pullStartDistance = Vector2.Distance(body.Position, ActivePoint);
                pullElapsed = 0f;
                pullDirection = (ActivePoint - body.Position).normalized;
                ChangeState(HookState.Pulling);
            }
        }

        void TickPulling(float dt)
        {
            if (activeSurface == null) { ChangeState(HookState.Launch); return; }
            if (activePullable != null && activePullable.Body != null)
                ActivePoint = activePullable.Body.position + pullableLocalOffset;
            hookVisual.position = ActivePoint;
            body.ExternalControl = true;
            var offset = ActivePoint - body.Position;
            var remaining = offset.magnitude;
            if (remaining <= tuning.arriveDistance || pullElapsed >= tuning.maxPullTime)
            {
                ChangeState(HookState.Launch);
                return;
            }

            var direction = offset / remaining;
            pullDirection = direction;
            var progress = pullStartDistance <= Mathf.Epsilon ? 1f : 1f - remaining / pullStartDistance;
            var curveValue = tuning.pullSpeedCurve != null ? tuning.pullSpeedCurve.Evaluate(Mathf.Clamp01(progress)) : 1f;
            var speed = PullMath.GetPullSpeed(tuning.pullSpeed, curveValue, body.Velocity, direction, tuning.keepFasterIncomingSpeed);
            var castDistance = speed * dt;
            var hitCount = body.BodyCollider.Cast(direction, groundFilter, pullHits, castDistance);
            if (hitCount > 0)
            {
                var surfaceHit = false;
                for (var i = 0; i < hitCount; i++)
                    if (pullHits[i].collider == activeSurface) { surfaceHit = true; break; }
                if (surfaceHit)
                {
                    ChangeState(HookState.Launch);
                    return;
                }

                var tangentVelocity = PullMath.ProjectOntoTangent(direction * speed, pullHits[0].normal);
                if (tangentVelocity.sqrMagnitude <= Mathf.Epsilon)
                {
                    ChangeState(HookState.Launch);
                    return;
                }
                body.Velocity = tangentVelocity;
            }
            else body.Velocity = direction * speed;

            pullElapsed += dt;
            PullProgressChanged?.Invoke(progress);
            if (pullElapsed >= tuning.maxPullTime) ChangeState(HookState.Launch);
        }

        void TickLaunch()
        {
            var direction = pullDirection.sqrMagnitude > 0f ? pullDirection : throwDirection;
            body.Velocity = PullMath.GetExitVelocity(direction, tuning.pullSpeed, tuning.exitSpeedMult, tuning.exitUpMult);
            body.ExternalControl = false;
            body.OpenLaunchJumpWindow(tuning.postLaunchJumpWindow);
            activeSurface = null;
            ReleasePullable();
            cooldownRemaining = tuning.hookCooldown;
            ChangeState(HookState.InHand);
        }

        void TickReturning(float dt)
        {
            var destination = HandPosition();
            var offset = destination - (Vector2)hookVisual.position;
            var step = tuning.recallSpeed * dt;
            if (offset.magnitude <= Mathf.Max(step, tuning.arriveDistance))
            {
                hookVisual.position = destination;
                body.ExternalControl = false;
                activeSurface = null;
                cooldownRemaining = tuning.hookCooldown;
                ChangeState(HookState.InHand);
                return;
            }
            var direction = offset.normalized;
            hookVisual.position += (Vector3)(direction * step);
            hookVisual.right = direction;
        }

        /// <summary>Kancayı anında ele alır, çekişi bırakır. Ölüm ve yeniden doğmada kullanılır.</summary>
        public void ResetToHand()
        {
            if (body != null) body.ExternalControl = false;
            activeSurface = null;
            ReleasePullable();
            cooldownRemaining = 0f;
            if (hookVisual != null) hookVisual.position = HandPosition();
            ChangeState(HookState.InHand);
        }

        void EnterReturning()
        {
            body.ExternalControl = false;
            activeSurface = null;
            ReleasePullable();
            ChangeState(HookState.Returning);
        }

        void ReleasePullable()
        {
            if (activePullable != null) activePullable.NotifyReleased();
            activePullable = null;
            pullableLocalOffset = Vector2.zero;
        }

        void OnDisable() => ReleasePullable();

        void ChangeState(HookState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(next);
        }

        void UpdateReticle()
        {
            if (reticle == null || input == null || aimCamera == null) return;
            var screen = aimCamera.WorldToScreenPoint(AimPoint);
            var inset = aimTuning != null ? aimTuning.screenInsetPixels : 0f;
            var clamped = HookAimMath.ClampReticleScreenPoint(screen, new Vector2(Screen.width, Screen.height), inset);
            screen.x = clamped.x;
            screen.y = clamped.y;
            screen.z = -aimCamera.transform.position.z;
            reticle.position = aimCamera.ScreenToWorldPoint(screen);
        }

        Vector2 HandPosition()
        {
            if (body == null || tuning == null) return transform.position;
            if (armRig != null && armRig.HookHandTip != null) return armRig.HookHandTip.position;
            return body.Position + new Vector2(tuning.throwOriginOffset.x * bodyFacing(), tuning.throwOriginOffset.y);
        }

        Vector2 ShoulderPosition()
        {
            if (armRig == null) armRig = GetComponent<Game.Player.PlayerArmRig>();
            if (armRig != null)
            {
                var shoulder = armRig.transform.Find("HookArm");
                if (shoulder != null) return shoulder.position;
            }
            return body != null ? body.Position : (Vector2)transform.position;
        }

        Vector2 AimWorldPoint()
        {
            AssistedTargetPoint = null;
            var shoulder = ShoulderPosition();
            var raw = input.AimWorld(aimCamera, shoulder, aimTuning);
            var delta = raw - shoulder;
            if (delta.sqrMagnitude <= Mathf.Epsilon || aimTuning == null || aimTuning.aimAssistStrength <= 0f)
                return raw;

            var cone = input.CurrentAimDevice == PlayerInputReader.AimDevice.Gamepad
                ? aimTuning.gamepadConeDegrees : aimTuning.mouseConeDegrees;
            var candidates = Physics2D.OverlapCircleAll(shoulder, tuning.maxRange + aimTuning.targetSearchPadding);
            var points = new System.Collections.Generic.List<Vector2>();
            var visible = new System.Collections.Generic.List<bool>();
            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (candidate == null || (body != null && candidate.gameObject == body.gameObject)) continue;
                var layerBit = 1 << candidate.gameObject.layer;
                var pullable = candidate.GetComponentInParent<HookPullable>();
                if ((tuning.hookableLayers.value & layerBit) == 0 &&
                    ((tuning.pullableLayers.value & layerBit) == 0 || pullable == null || !pullable.isActiveAndEnabled || pullable.WeightClass != HookWeightClass.Light)) continue;
                var point = candidate.ClosestPoint(raw);
                var toPoint = point - shoulder;
                if (toPoint.sqrMagnitude <= Mathf.Epsilon) continue;
                var hits = Physics2D.RaycastAll(shoulder, toPoint.normalized, toPoint.magnitude);
                var first = default(RaycastHit2D);
                for (var hitIndex = 0; hitIndex < hits.Length; hitIndex++)
                {
                    if (body != null && body.BodyCollider != null && hits[hitIndex].collider != null &&
                        hits[hitIndex].collider.attachedRigidbody == body.BodyCollider.attachedRigidbody) continue;
                    if (first.collider == null || hits[hitIndex].distance < first.distance) first = hits[hitIndex];
                }
                points.Add(point);
                visible.Add(first.collider == candidate);
            }
            var selected = HookAimMath.SelectAssistTarget(shoulder, delta.normalized, tuning.maxRange, cone,
                aimTuning.angleWeight, aimTuning.distanceWeight, points.ToArray(), visible.ToArray());
            if (selected < 0) return raw;
            AssistedTargetPoint = points[selected];
            var targetDirection = (points[selected] - shoulder).normalized;
            var assisted = Vector2.Lerp(delta.normalized, targetDirection, aimTuning.aimAssistStrength).normalized;
            return shoulder + assisted * delta.magnitude;
        }

        Vector2 AimDirection()
        {
            var direction = AimPoint - ShoulderPosition();
            return direction.sqrMagnitude > Mathf.Epsilon ? direction.normalized : Vector2.right * bodyFacing();
        }

        void ConfigureThrowFilter() => throwFilter = HookAimQuery.CreateObstacleFilter(LayerMask.GetMask("Player"));

        int bodyFacing() => body != null ? body.Facing : 1;

        void OnDrawGizmos()
        {
            if (tuning == null || body == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(body.Position, tuning.maxRange);
            if (State == HookState.Pulling)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(body.Position, ActivePoint);
            }
        }
    }
}
