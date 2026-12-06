using Game.Combat;
using Game.Hook;
using Game.Player;
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Game.Enemies
{
    /// <summary>Düşmanların ortak hedef bulma, durum, kanca ve fizik altyapısı.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth), typeof(HookPullable))]
    [RequireComponent(typeof(ContactDamage))]
    public abstract class EnemyBrain : MonoBehaviour
    {
        [SerializeField] EnemyDefinition definition;
        [SerializeField] PlayerHealth player;
        [SerializeField] SpriteRenderer bodyRenderer;
        [SerializeField] Game.Visual.SpriteAnimPlayer visualPlayer;
        protected Rigidbody2D Body  {
            get;
            private set;
        }
        protected EnemyDefinition Tuning => definition;
        public bool HasTelegraphSuperArmor => State == EnemyState.Telegraph;
        public event Action<EnemyState, EnemyState> StateChanged;
        public EnemyState CurrentState => State;
        public EnemyDefinition Definition => definition;
        public Vector2 LastSeenPosition { get; private set; }
        public float LastSeenTime { get; private set; }
        public IReadOnlyList<EnemyTransitionRecord> TransitionHistory
        {
            get
            {
                var result = new List<EnemyTransitionRecord>(transitionHistoryCount);
                int start = (transitionHistoryNext - transitionHistoryCount + transitionHistory.Length) % transitionHistory.Length;
                for (int i = 0; i < transitionHistoryCount; i++) result.Add(transitionHistory[(start + i) % transitionHistory.Length]);
                return result;
            }
        }
        public bool IsPatrolSentinel => patrol.IsSentinel;
        public Vector2 PatrolSegment => new Vector2(patrol.Left, patrol.Right);
        public float ReturnTargetX => returnTargetX;
        public int DebugFacing => Facing;
        public Vector2 DebugSightOrigin => perception.SightOrigin;
        public Vector2 DebugSightEnd => perception.SightEnd;
        public bool DebugSightBlocked => perception.SightBlocked;
        public bool DebugHasMemory => perception.HasMemory;
        public bool IsMoving => Body != null && (Tuning != null && Tuning.gravityScale > 0f
            ? Mathf.Abs(Body.linearVelocity.x) > .01f
            : Body.linearVelocity.sqrMagnitude > .01f);
        public float StunDuration => hurtRemaining;
        public virtual float RecoveryDuration => definition != null ? definition.recoverDuration : 0f;
        protected PlayerHealth Target => player;
        protected HookPullable Pullable  {
            get;
            private set;
        }
        protected ContactDamage Contact  {
            get;
            private set;
        }
        protected EnemyState State  {
            get;
            private set;
        }
        protected float StateTime  {
            get;
            private set;
        }
        protected Vector2 Home  {
            get;
            private set;
        }
        protected int Facing { get; set; } = 1;
        bool telegraphVisual;
        Color baseRendererColor;
        Transform shieldVisual;
        Vector3 shieldBasePosition;
        Vector3 shieldBaseScale;
        Quaternion shieldBaseRotation;
        bool hasSeenPlayer;
        bool searchReachedPosition;
        float searchLookTime;
        int searchStartingFacing = 1;
        float waitNextTokenAttempt;
        float patrolTurnPauseRemaining;
        float patrolEndDwellRemaining;
        float lastPatrolTurnTime;
        bool hasPatrolTurn;
        bool patrolTurnPending;
        float reprobeRemaining;
        float returnTargetX;
        float returnReengageUntil;
        float chaseProgressElapsed;
        float chaseProgressAnchorX;
        readonly PatrolController patrol = new PatrolController();
        readonly EnemyPerception perception = new EnemyPerception();
        readonly EnemyTransitionRecord[] transitionHistory = new EnemyTransitionRecord[16];
        int transitionHistoryNext;
        int transitionHistoryCount;
        protected bool HasTarget => player != null && (player.GetComponent<Game.Level.RespawnController>() == null || !player.GetComponent<Game.Level.RespawnController>().IsDead);
        protected Vector2 TargetPosition => player != null ? player.transform.position : transform.position;
        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Pullable = GetComponent<HookPullable>();
            Contact = GetComponent<ContactDamage>();
            if (visualPlayer == null) visualPlayer = GetComponentInChildren<Game.Visual.SpriteAnimPlayer>();
            if (bodyRenderer == null && visualPlayer != null) bodyRenderer = visualPlayer.GetComponent<SpriteRenderer>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            if (bodyRenderer != null) baseRendererColor = bodyRenderer.color;
            shieldVisual = transform.Find("Shield");
            if (shieldVisual != null)
            {
                shieldBasePosition = shieldVisual.localPosition;
                shieldBaseScale = shieldVisual.localScale;
                shieldBaseRotation = shieldVisual.localRotation;
            }
            if (player == null) player = FindFirstObjectByType<PlayerHealth>();
            Home = transform.position;
            perception.Reset(transform.position);
            LastSeenPosition = transform.position;
            LastSeenTime = Time.time;
            MeasurePatrol();
            Pullable.Hooked += HandleHooked;
            Pullable.Released += HandleReleased;
            if (Tuning != null) ConfigureBody();
        }
        protected virtual void OnDestroy()  {
            EnemyAttackCoordinator.Release(this);
            if (Pullable != null)  {
                Pullable.Hooked -= HandleHooked;
                Pullable.Released -= HandleReleased;
            }
        }
        protected virtual void OnDisable()
        {
            if (State == EnemyState.Telegraph || State == EnemyState.Attack || State == EnemyState.Recover)
                ChangeState(EnemyState.Wait, "Disabled during attack");
            EnemyAttackCoordinator.Release(this);
        }
        protected virtual void FixedUpdate()
        {
            patrolTurnPauseRemaining = Mathf.Max(0f, patrolTurnPauseRemaining - Time.fixedDeltaTime);
            patrolEndDwellRemaining = Mathf.Max(0f, patrolEndDwellRemaining - Time.fixedDeltaTime);
            if (State == EnemyState.Dead) return;
            if (Pullable.IsHooked && Pullable.WeightClass == HookWeightClass.Light)  {
                ChangeState(EnemyState.Pulled, "Hook attached");
                Contact.Suppressed = true;
                return;
            }
            if (State == EnemyState.Pulled) ResolveResumeState("Hook released");
            StateTime += Time.fixedDeltaTime;
            bool seesPlayer = CanSeePlayer();
            if (perception.HasSight)
            {
                LastSeenPosition = TargetPosition;
                LastSeenTime = Time.time;
                hasSeenPlayer = true;
            }
            if (State == EnemyState.Stunned || State == EnemyState.Hurt)
            {
                // Kılıcın geri itmesi sıfırlanmaz, söner; uçan düşmanda dikey hız da söner.
                Vector2 velocity = Body.linearVelocity;
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, Tuning.hurtDeceleration * Time.fixedDeltaTime);
                if (Tuning.gravityScale <= 0f) velocity.y = Mathf.MoveTowards(velocity.y, 0f, Tuning.hurtDeceleration * Time.fixedDeltaTime);
                Body.linearVelocity = velocity;
                if (StateTime >= hurtRemaining)
                {
                    ResolveResumeState("Interruption ended");
                }
                return;
            }
            if ((State == EnemyState.Chase || State == EnemyState.Notice) && HasExceededLeash)
                ChangeState(EnemyState.Return, "Leash exceeded");
            if (State == EnemyState.Return)
            {
                if (seesPlayer && !HasExceededLeash)
                {
                    if (Time.time >= returnReengageUntil) ChangeState(EnemyState.Chase, "Return reengage cooldown elapsed");
                    else
                    {
                        Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                        UpdateVisual();
                        return;
                    }
                }
                else
                {
                    TickReturn();
                    UpdateVisual();
                    return;
                }
            }
            if (State == EnemyState.Chase && Tuning.stuckTime > 0f && Tuning.stuckMinProgress > 0f)
            {
                if (Mathf.Abs(transform.position.x - chaseProgressAnchorX) >= Tuning.stuckMinProgress)
                {
                    chaseProgressAnchorX = transform.position.x;
                    chaseProgressElapsed = 0f;
                }
                else chaseProgressElapsed += Time.fixedDeltaTime;
                if (chaseProgressElapsed >= Tuning.stuckTime)
                {
                    ChangeState(EnemyState.Search, "Chase made no horizontal progress");
                    TickSearch();
                    UpdateVisual();
                    return;
                }
            }
            if (State == EnemyState.Search)
            {
                if (seesPlayer) ChangeState(EnemyState.Notice, "Player reacquired");
                else
                {
                    if (!TryTickWaitOrSearch()) TickSearch();
                    UpdateVisual();
                    return;
                }
            }
            if (State == EnemyState.Patrol && seesPlayer && Time.time >= returnReengageUntil) ChangeState(EnemyState.Notice, "Player detected");
            else if (ShouldSearchForLostPlayer())
            {
                ChangeState(EnemyState.Search, "Target lost");
                TickSearch();
                UpdateVisual();
                return;
            }
            if (State == EnemyState.Wait)
            {
                if (!TryTickWaitOrSearch()) TickWait();
                UpdateVisual();
                return;
            }
            if (!seesPlayer && (State == EnemyState.Chase || State == EnemyState.Notice))
            {
                SetHorizontal(0f);
                if (HasExceededLeash)
                    ChangeState(EnemyState.Return, "Leash exceeded");
                UpdateVisual();
                return;
            }
            TickState();
            UpdateVisual();
        }
        float hurtRemaining;
        protected abstract void TickState();
        protected virtual bool TryTickWaitOrSearch() => false;
        protected virtual void ApplyLocomotion(Vector2 desiredVelocity)
        {
            Body.linearVelocity = desiredVelocity;
        }
        protected virtual Vector2 ReturnTarget() => new Vector2(returnTargetX, Home.y);
        protected virtual bool HasExceededLeash => Vector2.Distance(transform.position, Home) > Tuning.leashDistance;
        protected virtual bool HasReachedReturnTarget() => Tuning.gravityScale <= 0f
            ? Vector2.Distance(transform.position, ReturnTarget()) <= Tuning.searchArrivalTolerance
            : Mathf.Abs(returnTargetX - transform.position.x) <= Tuning.patrolArrivalEpsilon;

        internal void HandleAttackTokenRevoked()
        {
            if (State == EnemyState.Telegraph || State == EnemyState.Attack || State == EnemyState.Recover)
                ChangeState(EnemyState.Wait, "Attack token revoked");
        }

        protected bool CanSeePlayer() => Tuning != null && perception.Tick(transform,
            HasTarget ? player : null, Tuning, Facing, Time.fixedDeltaTime);
        protected void ChangeState(EnemyState state, string reason)  {
            EnemyState previous = State;
            if (previous == state) return;
            if (!EnemyMath.CanTransition(GetType(), previous, state))
            {
#if UNITY_EDITOR
                Debug.LogError($"Geçersiz düşman durumu geçişi: {GetType().Name} {previous} -> {state}. Neden: {reason}", this);
#endif
                return;
            }
            // Telegraph isteğini alt sınıf verir; token yoksa taban tek noktadan Wait'e indirir.
            if (state == EnemyState.Telegraph && !EnemyAttackCoordinator.TryAcquire(this, Tuning != null ? Tuning.attackTokenCost : 1))
                state = EnemyState.Wait;
            if (EnemyMath.ShouldReleaseAttackToken(previous, state))
                EnemyAttackCoordinator.Release(this);
            OnStateExit(previous, state);
            if (state == EnemyState.Search && previous != EnemyState.Search)
            {
                searchReachedPosition = false;
                searchLookTime = 0f;
                if (LastSeenPosition.x >= transform.position.x) Facing = 1;
                else Facing = -1;
            }
            if (state == EnemyState.Return) returnTargetX = patrol.Nearest(transform.position.x);
            if (state == EnemyState.Return) returnReengageUntil = Time.time + (Tuning != null ? Tuning.reengageCooldown : 0f);
            if (state == EnemyState.Chase)
            {
                chaseProgressElapsed = 0f;
                chaseProgressAnchorX = transform.position.x;
            }
            if (state == EnemyState.Wait)
                waitNextTokenAttempt = Mathf.Max(.01f, Tuning != null ? Tuning.attackTokenRetryInterval : .25f);
            State = state;
            StateTime = 0f;
            transitionHistory[transitionHistoryNext] = new EnemyTransitionRecord(previous, state, reason, Time.time);
            transitionHistoryNext = (transitionHistoryNext + 1) % transitionHistory.Length;
            transitionHistoryCount = Mathf.Min(transitionHistoryCount + 1, transitionHistory.Length);
            Contact.Suppressed = state == EnemyState.Hurt || state == EnemyState.Stunned || state == EnemyState.Pulled || state == EnemyState.Dead;
            OnStateChanged(state);
            OnStateEnter(state, previous);
            StateChanged?.Invoke(previous, state);
        }
        protected virtual void OnStateChanged(EnemyState state)  {
        }
        protected virtual void OnStateExit(EnemyState previous, EnemyState next) { }
        protected virtual void OnStateEnter(EnemyState state, EnemyState previous) { }
        void HandleHooked()  {
            if (Pullable.WeightClass == HookWeightClass.Light) ChangeState(EnemyState.Pulled, "Hook attached");
        }
        void HandleReleased()  {
            if (State == EnemyState.Pulled) ResolveResumeState("Hook released");
        }
        void UpdateVisual()
        {
            if (shieldVisual != null)
            {
                bool lowered = State == EnemyState.Recover;
                shieldVisual.localPosition = new Vector3(Mathf.Abs(shieldBasePosition.x) * Facing,
                    shieldBasePosition.y - (lowered ? shieldBaseScale.y * .2f : 0f), shieldBasePosition.z);
                shieldVisual.localScale = new Vector3(Mathf.Abs(shieldBaseScale.x) * Facing, shieldBaseScale.y, shieldBaseScale.z);
                shieldVisual.localRotation = shieldBaseRotation * Quaternion.Euler(0f, 0f, lowered ? -18f * Facing : 0f);
            }
            if (bodyRenderer == null) return;
            if (visualPlayer != null) visualPlayer.SetFlip(Facing < 0);
            if (State == EnemyState.Telegraph)
            {
                float strength = Tuning == null || Tuning.visualSet != null ? (Tuning != null ? Tuning.telegraphTintStrength : 0f) : 1f;
                bodyRenderer.color = Color.Lerp(baseRendererColor, Tuning != null ? Tuning.telegraphColor : Color.yellow, Mathf.PingPong(Time.time * 12f, 1f) * strength);
                telegraphVisual = true;
            }
            else
            {
                if (telegraphVisual)
                {
                    bodyRenderer.color = baseRendererColor;
                    telegraphVisual = false;
                }
            }
        }
        void ConfigureBody()  {
            Body.bodyType = RigidbodyType2D.Dynamic;
            Body.gravityScale = Tuning.gravityScale;
            Body.constraints = RigidbodyConstraints2D.FreezeRotation;
            // Geri itmeyi kılıç dürtüyle verir; direnç kütleyle uygulanır (1 = neredeyse kıpırdamaz, oyuncu da itemez).
            Body.mass = Mathf.Lerp(1f, 50f, Mathf.Clamp01(Tuning.knockbackResistance));
        }
        public virtual bool BlocksHit(HitInfo hit)
        {
            if (Tuning == null || hit.Damage <= 0f || Tuning.shieldArcDegrees <= 0f || State == EnemyState.Recover) return false;
            Vector2 attacker = hit.Source is Component component ? component.transform.position : (Vector2)transform.position - hit.Direction;
            bool blocked = ShieldMath.IsBlocked(Vector2.right * Facing, transform.position, attacker, Tuning.shieldArcDegrees);
            if (blocked && bodyRenderer != null) StartCoroutine(ShieldFlash());
            return blocked;
        }
        System.Collections.IEnumerator ShieldFlash()
        {
            Color original = bodyRenderer.color;
            bodyRenderer.color = Color.white;
            yield return new WaitForSeconds(.08f);
            if (bodyRenderer != null) bodyRenderer.color = original;
        }
        public void NotifyHit(HitInfo hit)
        {
            if (State == EnemyState.Dead || State == EnemyState.Telegraph) return;
            if (hit.Damage > 0f)
            {
                hurtRemaining = hit.StunDuration > 0f ? hit.StunDuration : Tuning.hurtStunDuration;
                ChangeState(EnemyState.Hurt, "Damage received");
                return;
            }
            if (hit.StunDuration <= 0f) return;
            hurtRemaining = hit.StunDuration;
            ChangeState(EnemyState.Stunned, "Stun received");
        }
        public void SetDead()  {
            ChangeState(EnemyState.Dead, "Health depleted");
            Body.linearVelocity = Vector2.zero;
            enabled = false;
        }
        public void ResetBrain()  {
            EnemyAttackCoordinator.Release(this);
            enabled = true;
            Home = transform.position;
            Facing = 1;
            patrolTurnPauseRemaining = 0f;
            patrolEndDwellRemaining = 0f;
            hasPatrolTurn = false;
            patrolTurnPending = false;
            hurtRemaining = 0f;
            hasSeenPlayer = false;
            searchReachedPosition = false;
            LastSeenPosition = transform.position;
            LastSeenTime = Time.time;
            perception.Reset(transform.position);
            MeasurePatrol();
            ChangeState(EnemyState.Patrol, "Brain reset");
            OnBrainReset();
        }
        protected virtual void OnBrainReset() { }

        /// <summary>Engelde veya kenarda durur, hedefe bakan yönü korur.</summary>
        protected bool CanAdvanceOnGround()
        {
            Collider2D collider = GetComponent<Collider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(transform.position, Vector3.one);
            Vector2 wallOrigin = new Vector2(bounds.center.x + Facing * (bounds.extents.x + Tuning.patrolWallInset), bounds.center.y);
            bool wall = Physics2D.Raycast(wallOrigin, Vector2.right * Facing, Tuning.patrolWallProbeDistance, Tuning.groundLayers).collider != null;
            bool ground = HasGroundAhead(bounds);
            return !wall && ground;
        }
        protected bool GroundOrWallAhead()
        {
            return GroundOrWallAhead(true);
        }
        protected bool GroundOrWallAhead(bool enforcePatrolRange)
        {
            bool patrolTurn = enforcePatrolRange && State == EnemyState.Patrol;
            if (patrolTurn) return TickPatrolSegment();

            Collider2D collider = GetComponent<Collider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(transform.position, Vector3.one);
            bool wall = HasWallAhead(bounds, Facing);
            bool ground = HasGroundAhead(bounds, Facing);
            bool obstacleAhead = EnemyMath.ShouldTurnAtWall(wall) || EnemyMath.ShouldTurnAtEdge(ground);
            if (!obstacleAhead) return true;
            Facing *= -1;
            return false;
        }
        bool TickPatrolSegment()
        {
            reprobeRemaining -= Time.fixedDeltaTime;
            if (reprobeRemaining <= 0f) MeasurePatrol(false);
            if (patrol.IsSentinel)
            {
                return false;
            }
            bool outsideLeft = transform.position.x < patrol.Left - Tuning.patrolArrivalEpsilon;
            bool outsideRight = transform.position.x > patrol.Right + Tuning.patrolArrivalEpsilon;
            float targetX = outsideLeft ? patrol.Left : outsideRight ? patrol.Right : patrol.Target(Facing);
            float epsilon = Tuning.patrolArrivalEpsilon;
            if (patrolTurnPending)
            {
                if (patrolEndDwellRemaining > 0f) return false;
                Facing *= -1;
                lastPatrolTurnTime = Time.time;
                hasPatrolTurn = true;
                patrolTurnPending = false;
                patrolTurnPauseRemaining = Tuning.turnPause;
                return false;
            }
            if ((outsideLeft && Facing < 0) || (outsideRight && Facing > 0))
            {
                BeginPatrolTurnWait();
                return false;
            }
            if (patrolTurnPauseRemaining > 0f || patrolEndDwellRemaining > 0f) return false;
            if (Mathf.Abs(transform.position.x - targetX) <= epsilon)
            {
                if (outsideLeft || outsideRight) return false;
                BeginPatrolTurnWait();
                return false;
            }
            Collider2D collider = GetComponent<Collider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(transform.position, Vector3.one);
            if (!HasGroundAhead(bounds, Facing) || HasWallAhead(bounds, Facing))
            {
                patrol.ShortenAt(transform.position.x, Facing, epsilon);
                BeginPatrolTurnWait();
                return false;
            }
            return true;
        }
        void BeginPatrolTurnWait()
        {
            float sinceLastTurn = hasPatrolTurn ? Time.time - lastPatrolTurnTime : Tuning.minTurnInterval;
            float intervalWait = Mathf.Max(0f, Tuning.minTurnInterval - sinceLastTurn);
            patrolEndDwellRemaining = Mathf.Max(Tuning.patrolEndDwell, intervalWait);
            patrolTurnPending = true;
        }
        void MeasurePatrol(bool resetTurnClock = true)
        {
            if (Tuning == null) return;
            Collider2D collider = GetComponent<Collider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(transform.position, Vector3.one);
            patrol.Measure(Home, bounds, Tuning);
            if (patrol.IsSentinel) Facing = 1;
            if (resetTurnClock)
            {
                hasPatrolTurn = false;
                patrolTurnPending = false;
                patrolEndDwellRemaining = 0f;
                patrolTurnPauseRemaining = 0f;
            }
            reprobeRemaining = Tuning.reprobeInterval;
        }
        bool HasWallAhead(Bounds bounds, int direction)
        {
            Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + Tuning.patrolWallInset), bounds.center.y);
            return Physics2D.Raycast(origin, Vector2.right * direction, Tuning.patrolWallProbeDistance, Tuning.groundLayers).collider != null;
        }
        bool HasGroundAhead(Bounds bounds)
        {
            return HasGroundAhead(bounds, Facing);
        }
        bool HasGroundAhead(Bounds bounds, int direction)
        {
            Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + Tuning.patrolGroundInset),
                bounds.min.y + Tuning.patrolGroundInset);
            float probeWidth = Mathf.Max(Tuning.probeMinWidth, bounds.size.x * Tuning.probeWidthRatio);
            Vector2 probeSize = new Vector2(probeWidth, Tuning.probeHeight);
            return Physics2D.BoxCast(origin, probeSize, 0f, Vector2.down, Tuning.patrolGroundProbeDistance, Tuning.groundLayers).collider != null;
        }
        bool ShouldSearchForLostPlayer()
        {
            if (!hasSeenPlayer || State == EnemyState.Search || State == EnemyState.Attack || State == EnemyState.Telegraph || State == EnemyState.Recover ||
                State == EnemyState.Hurt || State == EnemyState.Stunned || State == EnemyState.Pulled || State == EnemyState.Dead || State == EnemyState.Return)
                return false;

            float grace = Mathf.Max(0f, Tuning.loseGrace);
            return Time.time - LastSeenTime >= grace;
        }
        void TickSearch()
        {
            bool grounded = Tuning.gravityScale > 0f;
            if (!searchReachedPosition)
            {
                if (EnemyMath.IsSearchPositionReached(transform.position, LastSeenPosition, grounded, Tuning.moveSpeed, Tuning.searchArrivalTolerance))
                {
                    ArriveAtSearchPosition();
                }
                else if (grounded)
                {
                    int destinationFacing = LastSeenPosition.x >= transform.position.x ? 1 : -1;
                    Facing = destinationFacing;
                    if (!GroundOrWallAhead(false))
                    {
                        Facing = destinationFacing;
                        SetHorizontal(0f);
                        ArriveAtSearchPosition();
                    }
                    else
                    {
                        SetHorizontal(Tuning.moveSpeed);
                    }
                }
                else
                {
                    Vector2 delta = LastSeenPosition - (Vector2)transform.position;
                    Vector2 direction = delta.normalized;
                    ApplyLocomotion(direction * Tuning.moveSpeed);
                    if (Mathf.Abs(direction.x) > .001f) Facing = direction.x > 0f ? 1 : -1;
                }
                return;
            }

            Body.linearVelocity = Vector2.zero;
            searchLookTime += Time.fixedDeltaTime;
            Facing = EnemyMath.SearchFacing(searchStartingFacing, searchLookTime, Tuning.lookInterval);
            if (searchLookTime >= Mathf.Max(0f, Tuning.searchDuration))
            {
                hasSeenPlayer = false;
                ChangeState(EnemyState.Return, "Search completed");
            }
        }
        void ArriveAtSearchPosition()
        {
            searchReachedPosition = true;
            searchLookTime = 0f;
            searchStartingFacing = Facing;
            Body.linearVelocity = Vector2.zero;
        }
        void TickReturn()
        {
            if (Tuning.gravityScale <= 0f)
            {
                Vector2 destination = ReturnTarget();
                Vector2 delta = destination - (Vector2)transform.position;
                if (HasReachedReturnTarget()) { CompleteReturn(); return; }
                ApplyLocomotion(delta.normalized * Tuning.moveSpeed);
                if (Mathf.Abs(delta.x) > .001f) Facing = delta.x > 0f ? 1 : -1;
                return;
            }
            float deltaX = returnTargetX - transform.position.x;
            if (HasReachedReturnTarget()) { CompleteReturn(); return; }
            Facing = deltaX > 0f ? 1 : -1;
            if (!GroundOrWallAhead(false))
            {
                Home = transform.position;
                MeasurePatrol();
                CompleteReturn();
                return;
            }
            SetHorizontal(Tuning.moveSpeed);
        }
        void CompleteReturn()
        {
            Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
            Home = transform.position;
            hasSeenPlayer = false;
            searchReachedPosition = false;
            MeasurePatrol();
            ChangeState(EnemyState.Patrol, "Returned home and rebuilt patrol segment");
        }
        void ResolveResumeState(string reason)
        {
            if (CanSeePlayer()) ChangeState(EnemyState.Notice, reason + ": player visible");
            else if (hasSeenPlayer && Time.time - LastSeenTime <= Tuning.memoryDuration) ChangeState(EnemyState.Search, reason + ": remembered target");
            else ChangeState(EnemyState.Return, reason + ": resume patrol");
        }
        void TickWait()
        {
            FaceTarget();
            Vector2 targetDelta = TargetPosition - (Vector2)transform.position;
            bool twoDimensional = Tuning.gravityScale <= 0f;
            float spacingSpeed = Mathf.Min(Tuning.moveSpeed, Tuning.waitMoveSpeed);
            Vector2 direction = EnemyMath.SpacingDirection(targetDelta, Tuning.preferredSpacing,
                Tuning.spacingTolerance, twoDimensional, Facing);
            if (direction.sqrMagnitude <= Mathf.Epsilon || spacingSpeed <= 0f)
            {
                if (twoDimensional) Body.linearVelocity = Vector2.zero;
                else SetHorizontal(0f);
            }
            else if (twoDimensional)
            {
                Body.linearVelocity = direction * spacingSpeed;
                FaceTarget();
            }
            else
            {
                Facing = direction.x > 0f ? 1 : -1;
                if (GroundOrWallAhead()) SetHorizontal(spacingSpeed);
                else SetHorizontal(0f);
                FaceTarget();
            }

            if (StateTime < waitNextTokenAttempt) return;
            waitNextTokenAttempt = StateTime + Mathf.Max(.01f, Tuning.attackTokenRetryInterval);
            if (EnemyAttackCoordinator.TryAcquire(this, Tuning != null ? Tuning.attackTokenCost : 1)) ChangeState(EnemyState.Notice, "Attack token granted");
        }
        protected void SetHorizontal(float speed)  {
            if (State == EnemyState.Patrol && Tuning != null &&
                (patrol.IsSentinel || patrolTurnPauseRemaining > 0f || patrolEndDwellRemaining > 0f))
                speed = 0f;
            Body.linearVelocity = new Vector2(Facing * speed, Body.linearVelocity.y);
        }
        protected void FaceTarget()  {
            if (HasTarget) Facing = TargetPosition.x >= transform.position.x ? 1 : -1;
        }
    }
}
