using Game.Combat;
using Game.Hook;
using Game.Player;
using System;
using UnityEngine;
namespace Game.Enemies
{
    /// <summary>Düşmanların ortak hedef bulma, durum, kanca ve fizik altyapısı.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth), typeof(HookPullable))]
    [RequireComponent(typeof(ContactDamage))]
    public abstract class EnemyBrain : MonoBehaviour
    {
        protected const float StationaryPatrolRangeThreshold = .05f;
        [SerializeField] EnemyDefinition definition;
        [SerializeField] PlayerHealth player;
        [SerializeField] LayerMask groundLayers;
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
        bool hasPatrolTurn;
        float lastPatrolTurnX;
        bool patrolMovementLocked;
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
            if (groundLayers.value == 0) groundLayers = LayerMask.GetMask("Ground");
            Home = transform.position;
            LastSeenPosition = transform.position;
            LastSeenTime = Time.time;
            State = EnemyState.Patrol;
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
                ChangeState(EnemyState.Wait);
            EnemyAttackCoordinator.Release(this);
        }
        protected virtual void FixedUpdate()
        {
            patrolTurnPauseRemaining = Mathf.Max(0f, patrolTurnPauseRemaining - Time.fixedDeltaTime);
            if (State == EnemyState.Dead) return;
            if (Pullable.IsHooked && Pullable.WeightClass == HookWeightClass.Light)  {
                ChangeState(EnemyState.Pulled);
                Contact.Suppressed = true;
                return;
            }
            if (State == EnemyState.Pulled) ChangeState(EnemyState.Patrol);
            StateTime += Time.fixedDeltaTime;
            bool seesPlayer = CanSeePlayer();
            if (seesPlayer)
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
                    if (seesPlayer) ChangeState(EnemyState.Notice);
                    else if (ShouldSearchForLostPlayer()) ChangeState(EnemyState.Search);
                    else ChangeState(hasSeenPlayer ? EnemyState.Chase : EnemyState.Patrol);
                }
                return;
            }
            if (State == EnemyState.Search)
            {
                if (seesPlayer) ChangeState(EnemyState.Notice);
                else
                {
                    if (!TryTickWaitOrSearch()) TickSearch();
                    UpdateVisual();
                    return;
                }
            }
            if (State == EnemyState.Patrol && seesPlayer) ChangeState(EnemyState.Notice);
            else if (ShouldSearchForLostPlayer())
            {
                ChangeState(EnemyState.Search);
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
                UpdateVisual();
                return;
            }
            TickState();
            UpdateVisual();
        }
        float hurtRemaining;
        protected abstract void TickState();
        protected virtual bool TryTickWaitOrSearch() => false;

        internal void HandleAttackTokenRevoked()
        {
            if (State == EnemyState.Telegraph || State == EnemyState.Attack || State == EnemyState.Recover)
                ChangeState(EnemyState.Wait);
        }

        protected bool CanSeePlayer()
        {
            if (!HasTarget || Tuning == null || Vector2.Distance(transform.position, TargetPosition) > Tuning.detectionRadius) return false;
            Vector2 delta = TargetPosition - (Vector2)transform.position;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, delta.normalized, delta.magnitude, groundLayers);
            return hit.collider == null;
        }
        protected void ChangeState(EnemyState state)  {
            EnemyState previous = State;
            if (previous == state) return;
            // Telegraph isteğini alt sınıf verir; token yoksa taban tek noktadan Wait'e indirir.
            if (state == EnemyState.Telegraph && !EnemyAttackCoordinator.TryAcquire(this))
                state = EnemyState.Wait;
            if (EnemyMath.ShouldReleaseAttackToken(previous, state))
                EnemyAttackCoordinator.Release(this);
            if (state == EnemyState.Search && previous != EnemyState.Search)
            {
                searchReachedPosition = false;
                searchLookTime = 0f;
                if (LastSeenPosition.x >= transform.position.x) Facing = 1;
                else Facing = -1;
            }
            if (state == EnemyState.Wait)
                waitNextTokenAttempt = Mathf.Max(.01f, Tuning != null ? Tuning.attackTokenRetryInterval : .25f);
            State = state;
            StateTime = 0f;
            Contact.Suppressed = state == EnemyState.Hurt || state == EnemyState.Stunned || state == EnemyState.Pulled || state == EnemyState.Dead;
            OnStateChanged(state);
            StateChanged?.Invoke(previous, state);
        }
        protected virtual void OnStateChanged(EnemyState state)  {
        }
        void HandleHooked()  {
            if (Pullable.WeightClass == HookWeightClass.Light) ChangeState(EnemyState.Pulled);
        }
        void HandleReleased()  {
            if (State == EnemyState.Pulled) ChangeState(EnemyState.Patrol);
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
        public bool BlocksHit(HitInfo hit)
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
                ChangeState(EnemyState.Hurt);
                return;
            }
            if (hit.StunDuration <= 0f) return;
            hurtRemaining = hit.StunDuration;
            ChangeState(EnemyState.Stunned);
        }
        public void SetDead()  {
            ChangeState(EnemyState.Dead);
            Body.linearVelocity = Vector2.zero;
            enabled = false;
        }
        public void ResetBrain()  {
            EnemyAttackCoordinator.Release(this);
            enabled = true;
            Home = transform.position;
            Facing = 1;
            patrolTurnPauseRemaining = 0f;
            hasPatrolTurn = false;
            lastPatrolTurnX = transform.position.x;
            patrolMovementLocked = false;
            hurtRemaining = 0f;
            hasSeenPlayer = false;
            searchReachedPosition = false;
            LastSeenPosition = transform.position;
            LastSeenTime = Time.time;
            ChangeState(EnemyState.Patrol);
            OnBrainReset();
        }
        protected virtual void OnBrainReset() { }

        /// <summary>Engelde veya kenarda durur, hedefe bakan yönü korur.</summary>
        protected bool CanAdvanceOnGround()
        {
            Collider2D collider = GetComponent<Collider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(transform.position, Vector3.one);
            Vector2 wallOrigin = new Vector2(bounds.center.x + Facing * (bounds.extents.x + .03f), bounds.center.y);
            bool wall = Physics2D.Raycast(wallOrigin, Vector2.right * Facing, .2f, groundLayers).collider != null;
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
            if (patrolTurn) patrolMovementLocked = false;
            if (patrolTurn && Tuning.patrolRange <= StationaryPatrolRangeThreshold)
            {
                patrolMovementLocked = true;
                return false;
            }

            Collider2D collider = GetComponent<Collider2D>();
            Bounds bounds = collider != null ? collider.bounds : new Bounds(transform.position, Vector3.one);
            bool wall = HasWallAhead(bounds, Facing);
            bool ground = HasGroundAhead(bounds, Facing);
            float homeOffset = transform.position.x - Home.x;
            bool atPatrolLimit = enforcePatrolRange &&
                (Facing > 0 ? homeOffset >= Tuning.patrolRange : homeOffset <= -Tuning.patrolRange);
            bool obstacleAhead = EnemyMath.ShouldTurnAtWall(wall) || EnemyMath.ShouldTurnAtEdge(ground);
            bool needsTurn = obstacleAhead || atPatrolLimit;
            if (!needsTurn) return true;
            if (patrolTurn) return TryTurnAtPatrol();
            Facing *= -1;
            return false;
        }
        bool TryTurnAtPatrol()
        {
            patrolMovementLocked = true;
            float currentX = transform.position.x;
            if (!CanTurnDuringPatrol(Tuning.patrolRange, patrolTurnPauseRemaining, hasPatrolTurn,
                    currentX, lastPatrolTurnX, Tuning.minTravelBetweenTurns))
                return false;

            Facing *= -1;
            lastPatrolTurnX = currentX;
            hasPatrolTurn = true;
            patrolTurnPauseRemaining = Mathf.Max(0f, Tuning.turnPause);
            return false;
        }
        public static bool CanTurnDuringPatrol(float patrolRange, float turnPauseRemaining, bool hasTurned,
            float currentX, float lastTurnX, float minTravelBetweenTurns)
        {
            if (patrolRange <= StationaryPatrolRangeThreshold || turnPauseRemaining > 0f)
                return false;
            return !hasTurned || Mathf.Abs(currentX - lastTurnX) >= Mathf.Max(0f, minTravelBetweenTurns);
        }
        bool HasWallAhead(Bounds bounds, int direction)
        {
            Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + .03f), bounds.center.y);
            return Physics2D.Raycast(origin, Vector2.right * direction, .2f, groundLayers).collider != null;
        }
        bool HasGroundAhead(Bounds bounds)
        {
            return HasGroundAhead(bounds, Facing);
        }
        bool HasGroundAhead(Bounds bounds, int direction)
        {
            Vector2 origin = new Vector2(bounds.center.x + direction * (bounds.extents.x + .05f),
                bounds.min.y + .05f);
            float probeWidth = Mathf.Max(.08f, bounds.size.x * .1f);
            Vector2 probeSize = new Vector2(probeWidth, .02f);
            return Physics2D.BoxCast(origin, probeSize, 0f, Vector2.down, .15f, groundLayers).collider != null;
        }
        bool ShouldSearchForLostPlayer()
        {
            if (!hasSeenPlayer || State == EnemyState.Search || State == EnemyState.Attack || State == EnemyState.Telegraph || State == EnemyState.Recover ||
                State == EnemyState.Hurt || State == EnemyState.Stunned || State == EnemyState.Pulled || State == EnemyState.Dead)
                return false;

            bool outsideLoseRadius = HasTarget && Vector2.Distance(transform.position, TargetPosition) > Tuning.loseTargetRadius;
            float grace = Mathf.Max(0f, Tuning.targetLostGraceDuration);
            return outsideLoseRadius || Time.time - LastSeenTime >= grace;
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
                    Body.linearVelocity = direction * Tuning.moveSpeed;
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
                ChangeState(EnemyState.Patrol);
            }
        }
        void ArriveAtSearchPosition()
        {
            searchReachedPosition = true;
            searchLookTime = 0f;
            searchStartingFacing = Facing;
            Body.linearVelocity = Vector2.zero;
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
            if (EnemyAttackCoordinator.TryAcquire(this)) ChangeState(EnemyState.Notice);
        }
        protected void SetHorizontal(float speed)  {
            if (State == EnemyState.Patrol && Tuning != null &&
                (Tuning.patrolRange <= StationaryPatrolRangeThreshold || patrolTurnPauseRemaining > 0f || patrolMovementLocked))
                speed = 0f;
            Body.linearVelocity = new Vector2(Facing * speed, Body.linearVelocity.y);
        }
        protected void FaceTarget()  {
            if (HasTarget) Facing = TargetPosition.x >= transform.position.x ? 1 : -1;
        }
    }
}
