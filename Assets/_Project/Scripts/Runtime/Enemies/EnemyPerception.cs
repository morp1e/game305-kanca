using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Menzil, yön, görüş hattı ve gecikme/hafıza histerezisini tek yerde uygular.</summary>
    public sealed class EnemyPerception
    {
        public bool HasTarget { get; private set; }
        public bool HasSight { get; private set; }
        public bool HasMemory { get; private set; }
        public Vector2 LastSeenPosition { get; private set; }
        public float LastSeenTime { get; private set; }
        public Vector2 SightOrigin { get; private set; }
        public Vector2 SightEnd { get; private set; }
        public bool SightBlocked { get; private set; }
        float reactionRemaining;
        float lostRemaining;
        float lastTickFixedTime;
        bool hasTicked;
        bool candidateActive;

        public bool Tick(Transform observer, Player.PlayerHealth target, EnemyDefinition tuning, int facing, float deltaTime)
        {
            if (hasTicked && Mathf.Approximately(Time.fixedTime, lastTickFixedTime)) return HasTarget;
            lastTickFixedTime = Time.fixedTime;
            hasTicked = true;
            if (target == null || tuning == null)
            {
                HasSight = false;
                candidateActive = false;
                if (tuning != null && HasMemory && Time.time - LastSeenTime > tuning.memoryDuration) HasMemory = false;
                return HasTarget = false;
            }
            SightOrigin = observer.position;
            SightEnd = target.transform.position;
            Vector2 delta = SightEnd - SightOrigin;
            float radius = Vector2.Dot(delta, Vector2.right * facing) >= 0f
                ? tuning.detectionRadius : tuning.rearDetectionRadius;
            float effectiveRadius = HasTarget ? Mathf.Max(radius, tuning.loseTargetRadius) : radius;
            bool inRange = delta.sqrMagnitude <= effectiveRadius * effectiveRadius;
            SightBlocked = Physics2D.Raycast(SightOrigin, delta.normalized, delta.magnitude, tuning.groundLayers).collider != null;
            bool visible = inRange && !SightBlocked;
            HasSight = visible;
            if (visible)
            {
                LastSeenPosition = SightEnd;
                LastSeenTime = Time.time;
                HasMemory = true;
                lostRemaining = tuning.loseGrace;
                if (HasTarget) candidateActive = false;
                else if (!candidateActive)
                {
                    candidateActive = true;
                    reactionRemaining = tuning.reactionDelay;
                }
                else reactionRemaining = Mathf.Max(0f, reactionRemaining - deltaTime);
                if (candidateActive && reactionRemaining <= 0f) HasTarget = true;
            }
            else
            {
                candidateActive = false;
                reactionRemaining = tuning.reactionDelay;
                if (HasTarget)
                {
                    lostRemaining = Mathf.Max(0f, lostRemaining - deltaTime);
                    if (lostRemaining <= 0f) HasTarget = false;
                }
                if (HasMemory && Time.time - LastSeenTime > tuning.memoryDuration) HasMemory = false;
            }
            return HasTarget;
        }

        public void Reset(Vector2 position)
        {
            HasTarget = false;
            HasSight = false;
            HasMemory = false;
            LastSeenPosition = position;
            LastSeenTime = Time.time;
            reactionRemaining = 0f;
            lostRemaining = 0f;
            candidateActive = false;
            hasTicked = false;
        }
    }
}
