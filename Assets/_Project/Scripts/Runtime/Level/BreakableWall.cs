using System.Collections;
using Game.Combat;
using UnityEngine;

namespace Game.Level
{
    /// <summary>Üç kılıç darbesinde kalıcı olarak yıkılan, sabit duvar bloğu.</summary>
    public sealed class BreakableWall : MonoBehaviour, IDamageable
    {
        [SerializeField] Collider2D solidCollider;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] ParticleSystem debris;
        [SerializeField] Color flashColor = Color.white;
        [SerializeField] float flashDuration = 0.09f;
        [SerializeField] float shakeDuration = 0.12f;
        [SerializeField] float shakeDistance = 0.035f;

        static readonly Color CrackedColor = new Color(0.28f, 0.3f, 0.32f);
        BreakableWallLogic logic;
        Color baseColor;
        Color damageColor;
        Vector3 visualOrigin;
        float reactionRemaining;
        float flashRemaining;
        bool broken;

        public int HitPoints => logic != null ? logic.HitPoints : 3;
        public bool IsBroken => broken;

        void Awake()
        {
            if (solidCollider == null) solidCollider = GetComponent<Collider2D>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (visual != null)
            {
                baseColor = visual.color;
                damageColor = baseColor;
                visualOrigin = visual.transform.localPosition;
            }
            logic = new BreakableWallLogic(3);
        }

        void Update()
        {
            if (reactionRemaining <= 0f || visual == null || broken) return;
            reactionRemaining = Mathf.Max(0f, reactionRemaining - Time.deltaTime);
            flashRemaining = Mathf.Max(0f, flashRemaining - Time.deltaTime);
            float strength = reactionRemaining / Mathf.Max(shakeDuration, Mathf.Epsilon);
            float phase = Time.time * 70f;
            visual.transform.localPosition = visualOrigin + Vector3.right * (Mathf.Sin(phase) * shakeDistance * strength);
            visual.color = flashRemaining > 0f ? Color.Lerp(damageColor, flashColor, 0.75f) : damageColor;
            if (reactionRemaining <= 0f)
            {
                visual.transform.localPosition = visualOrigin;
                visual.color = damageColor;
            }
        }

        public HitResult TakeHit(HitInfo hit)
        {
            if (broken || logic == null) return HitResult.Ignored;
            bool brokeNow = logic.ApplyHit();
            damageColor = Color.Lerp(baseColor, CrackedColor, (3f - logic.HitPoints) / 3f);
            if (brokeNow)
            {
                broken = true;
                if (solidCollider != null) solidCollider.enabled = false;
                if (visual != null) visual.enabled = false;
                if (debris != null) debris.Play();
                SolidCellRegistry registry = FindRegistry();
                Grid grid = registry != null ? registry.GetComponent<Grid>() : null;
                if (registry != null && grid != null) registry.Remove(grid.WorldToCell(transform.position));
                return HitResult.Killed;
            }

            reactionRemaining = shakeDuration;
            flashRemaining = flashDuration;
            if (visual != null) visual.color = flashColor;
            return HitResult.Damaged;
        }

        SolidCellRegistry FindRegistry()
        {
            SolidCellRegistry parentRegistry = GetComponentInParent<SolidCellRegistry>();
            if (parentRegistry != null) return parentRegistry;

            SolidCellRegistry[] registries = FindObjectsByType<SolidCellRegistry>(FindObjectsSortMode.None);
            foreach (SolidCellRegistry registry in registries)
            {
                if (registry.gameObject.scene != gameObject.scene) continue;
                if (registry.GetComponent<Grid>() != null) return registry;
            }
            return null;
        }
    }
}
