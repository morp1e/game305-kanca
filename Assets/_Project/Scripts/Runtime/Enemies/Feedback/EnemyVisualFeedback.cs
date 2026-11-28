using System.Collections;
using System.Collections.Generic;
using Game.CameraRig;
using Game.Combat;
using Game.Player;
using Game.Visual;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Düşman isabeti, blok, düşük can ve ölüm görsel tepkilerini yönetir.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyVisualFeedback : MonoBehaviour
    {
        static readonly List<EnemyVisualFeedback> Active = new List<EnemyVisualFeedback>();

        [SerializeField] EnemyVisualFeedbackTuning tuning;

        EnemyHealth health;
        EnemyBrain brain;
        SpriteRenderer sprite;
        Transform visualRoot;
        Transform shield;
        Vector3 visualBasePosition;
        Vector3 shieldBasePosition;
        Color spriteBaseColor;
        Coroutine hitRoutine;
        Coroutine shieldRoutine;
        Coroutine deathRoutine;
        ParticleSystem sparks;
        bool reduced;
        bool lowHealthActive;
        float attackRefresh;
        readonly HashSet<SwordAttack> subscribedAttacks = new HashSet<SwordAttack>();

        void Awake()
        {
            health = GetComponent<EnemyHealth>();
            brain = GetComponent<EnemyBrain>();
            SpriteAnimPlayer anim = GetComponentInChildren<SpriteAnimPlayer>(true);
            sprite = anim != null ? anim.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>(true);
            visualRoot = sprite != null ? sprite.transform : null;
            if (visualRoot != null) visualBasePosition = visualRoot.localPosition;
            if (sprite != null) spriteBaseColor = sprite.color;
            shield = transform.Find("Shield");
            if (shield != null) shieldBasePosition = shield.localPosition;
            ConfigureSparks();
        }

        void OnEnable()
        {
            Active.Add(this);
            if (brain != null) brain.StateChanged += OnStateChanged;
            RefreshSwordSubscriptions();
            reduced = PlayerPrefs.GetInt(ShakePreferenceMath.ReducedKey, 0) == 1;
        }

        void OnDisable()
        {
            Active.Remove(this);
            if (brain != null) brain.StateChanged -= OnStateChanged;
            ClearSwordSubscriptions();
            StopFeedback();
        }

        void Update()
        {
            attackRefresh -= Time.unscaledDeltaTime;
            if (attackRefresh <= 0f)
            {
                attackRefresh = .5f;
                RefreshSwordSubscriptions();
                reduced = PlayerPrefs.GetInt(ShakePreferenceMath.ReducedKey, 0) == 1;
            }
            if (health == null || sprite == null || visualRoot == null) return;
            bool lowHealth = tuning != null && !health.IsDead && !reduced && tuning.lowHealthShakeDistance > 0f && health.MaxHealth > 0f &&
                             health.Health / health.MaxHealth <= tuning.lowHealthFraction && visualRoot != transform;
            if (lowHealth)
            {
                float phase = Time.unscaledTime * tuning.lowHealthShakeFrequency;
                Vector3 offset = new Vector3(Mathf.Sin(phase), Mathf.Sin(phase * 1.37f) * .5f, 0f) * tuning.lowHealthShakeDistance;
                visualRoot.localPosition = visualBasePosition + offset;
                lowHealthActive = true;
            }
            else if (lowHealthActive)
            {
                visualRoot.localPosition = visualBasePosition;
                lowHealthActive = false;
            }
        }

        void OnStateChanged(EnemyState previous, EnemyState next)
        {
            if ((next == EnemyState.Hurt || next == EnemyState.Stunned) && !reduced)
                PlayHit(((Vector2)transform.position - PlayerPosition()).normalized);
            else if (next == EnemyState.Dead)
            {
                if (!reduced) PlayDeathKick(Vector2.left);
            }
        }

        void RefreshSwordSubscriptions()
        {
            SwordAttack[] attacks = FindObjectsByType<SwordAttack>(FindObjectsSortMode.None);
            for (int i = 0; i < attacks.Length; i++)
            {
                if (attacks[i] == null || !subscribedAttacks.Add(attacks[i])) continue;
                attacks[i].HitOccurred += OnSwordHit;
                attacks[i].BlockedHitOccurred += OnSwordBlocked;
            }
        }

        void ClearSwordSubscriptions()
        {
            foreach (SwordAttack attack in subscribedAttacks)
            {
                if (attack == null) continue;
                attack.HitOccurred -= OnSwordHit;
                attack.BlockedHitOccurred -= OnSwordBlocked;
            }
            subscribedAttacks.Clear();
        }

        void OnSwordHit(Vector2 point, Vector2 direction, bool killed)
        {
            if (Nearest(point) != this || reduced) return;
            if (killed) PlayDeathKick(direction);
            else PlayHit(direction);
        }

        void OnSwordBlocked(Vector2 point, Vector2 direction)
        {
            if (Nearest(point) == this && !reduced) PlayBlocked(point, direction);
        }

        static EnemyVisualFeedback Nearest(Vector2 point)
        {
            EnemyVisualFeedback nearest = null;
            float best = float.PositiveInfinity;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                EnemyVisualFeedback candidate = Active[i];
                if (candidate == null || candidate.sprite == null || candidate.health == null) continue;
                float distance = Vector2.Distance(point, candidate.sprite.bounds.ClosestPoint(point));
                if (distance < best) { best = distance; nearest = candidate; }
            }
            return nearest;
        }

        void PlayHit(Vector2 direction)
        {
            if (sprite == null || visualRoot == null || visualRoot == transform) return;
            if (hitRoutine != null) StopCoroutine(hitRoutine);
            hitRoutine = StartCoroutine(HitReaction(direction));
        }

        IEnumerator HitReaction(Vector2 direction)
        {
            if (tuning == null) yield break;
            sprite.color = tuning.flashColor;
            float elapsed = 0f;
            float duration = Mathf.Max(tuning.flashDuration, tuning.hitShakeDuration);
            Vector2 away = direction.sqrMagnitude > 0.001f ? -direction.normalized : Vector2.left;
            while (elapsed < duration)
            {
                float flash = Mathf.Clamp01((tuning.flashDuration - elapsed) / Mathf.Max(tuning.flashDuration, .001f));
                sprite.color = Color.Lerp(spriteBaseColor, tuning.flashColor, flash);
                float envelope = 1f - Mathf.Clamp01(elapsed / Mathf.Max(tuning.hitShakeDuration, .001f));
                visualRoot.localPosition = visualBasePosition + (Vector3)(away * ShakePreferenceMath.Scale(tuning.hitShakeDistance, reduced) * envelope);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            sprite.color = spriteBaseColor;
            visualRoot.localPosition = visualBasePosition;
            hitRoutine = null;
        }

        void PlayBlocked(Vector2 point, Vector2 direction)
        {
            if (shield == null || tuning == null) return;
            if (shieldRoutine != null) StopCoroutine(shieldRoutine);
            shieldRoutine = StartCoroutine(ShieldReaction(direction));
            if (sparks != null)
            {
                sparks.transform.position = point;
                Vector2 outward = direction.sqrMagnitude > 0.001f ? -direction.normalized : Vector2.left;
                var emit = new ParticleSystem.EmitParams
                {
                    startColor = Color.white,
                    startLifetime = tuning.sparkLifetime,
                    velocity = outward * tuning.sparkSpeed + Random.insideUnitCircle * tuning.sparkSpeed * .45f,
                    startSize = .035f
                };
                sparks.Emit(emit, 5);
            }
        }

        IEnumerator ShieldReaction(Vector2 direction)
        {
            float elapsed = 0f;
            Vector3 side = new Vector3(Mathf.Sign(direction.x == 0f ? 1f : direction.x), 0f, 0f);
            if (tuning == null) yield break;
            while (elapsed < tuning.shieldShakeDuration)
            {
                float envelope = 1f - Mathf.Clamp01(elapsed / Mathf.Max(tuning.shieldShakeDuration, .001f));
                shield.localPosition = shieldBasePosition + side * ShakePreferenceMath.Scale(tuning.shieldShakeDistance, reduced) * envelope * Mathf.Sin(elapsed * 90f);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            shield.localPosition = shieldBasePosition;
            shieldRoutine = null;
        }

        void PlayDeathKick(Vector2 direction)
        {
            deathDirection = direction;
            if (tuning == null || visualRoot == null || visualRoot == transform || deathRoutine != null) return;
            if (hitRoutine != null) { StopCoroutine(hitRoutine); hitRoutine = null; }
            if (shieldRoutine != null) { StopCoroutine(shieldRoutine); shieldRoutine = null; }
            deathRoutine = StartCoroutine(DeathKick(direction));
        }

        IEnumerator DeathKick(Vector2 direction)
        {
            while (HitstopService.Instance != null && HitstopService.Instance.IsActive) yield return null;
            yield return null;
            direction = deathDirection;
            Vector2 away = direction.sqrMagnitude > .001f ? -direction.normalized : Vector2.left;
            float elapsed = 0f;
            if (tuning == null) yield break;
            while (elapsed < tuning.deathKickDuration)
            {
                float envelope = 1f - Mathf.Clamp01(elapsed / Mathf.Max(tuning.deathKickDuration, .001f));
                visualRoot.localPosition = visualBasePosition + (Vector3)(away * ShakePreferenceMath.Scale(tuning.deathKickDistance, reduced) * envelope);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            visualRoot.localPosition = visualBasePosition;
            deathRoutine = null;
        }

        Vector2 deathDirection;

        Vector2 PlayerPosition()
        {
            PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
            return player != null ? (Vector2)player.transform.position : (Vector2)transform.position + Vector2.right;
        }

        void ConfigureSparks()
        {
            if (shield == null) return;
            GameObject sparkObject = new GameObject("BlockedSparks", typeof(ParticleSystem));
            sparkObject.transform.SetParent(shield, false);
            sparks = sparkObject.GetComponent<ParticleSystem>();
            var main = sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = tuning != null ? tuning.sparkLifetime : 0f;
            main.startSpeed = 0f;
            main.startSize = .035f;
            main.startColor = Color.white;
            main.maxParticles = 12;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var renderer = sparkObject.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                renderer.material = new Material(shader);
                sparkMaterial = renderer.material;
            }
        }

        void StopFeedback()
        {
            if (hitRoutine != null) StopCoroutine(hitRoutine);
            if (shieldRoutine != null) StopCoroutine(shieldRoutine);
            if (deathRoutine != null) StopCoroutine(deathRoutine);
            hitRoutine = shieldRoutine = deathRoutine = null;
            if (sprite != null) sprite.color = spriteBaseColor;
            if (visualRoot != null) visualRoot.localPosition = visualBasePosition;
            if (shield != null) shield.localPosition = shieldBasePosition;
        }

        Material sparkMaterial;

        void OnDestroy()
        {
            if (sparkMaterial != null) Destroy(sparkMaterial);
        }
    }
}
