using System.Collections.Generic;
using Game.Hook;
using Game.Player;
using UnityEngine;

namespace Game.Level
{
    /// <summary>Oyuncu bastığında veya kanca saplandığında kısa süre titreyip kaybolan blok.</summary>
    public sealed class CrumbleBlock : MonoBehaviour
    {
        [SerializeField] Collider2D solidCollider;
        [SerializeField] Transform visual;
        [SerializeField] SpriteRenderer visualRenderer;
        [SerializeField] float shakeDuration = 0.5f;
        [SerializeField] float respawnDelay = 3f;
        [SerializeField] float shakeDistance = 0.045f;
        [SerializeField] Vector2 blockSize = Vector2.one;

        readonly List<GrappleHook> hooks = new List<GrappleHook>();
        CrumbleLogic logic;
        Vector3 visualOrigin;
        Vector2 colliderOffset;
        float hookSearchTimer;

        void Awake()
        {
            if (solidCollider == null) solidCollider = GetComponent<Collider2D>();
            if (visual == null) visual = transform;
            if (visualRenderer == null) visualRenderer = GetComponentInChildren<SpriteRenderer>();
            if (solidCollider != null)
            {
                colliderOffset = solidCollider.offset;
                if (solidCollider is BoxCollider2D boxCollider) blockSize = boxCollider.size;
                else blockSize = solidCollider.bounds.size;
            }
            visualOrigin = visual.localPosition;
            logic = new CrumbleLogic(shakeDuration, respawnDelay);
        }

        void OnEnable() => RefreshHooks();

        /// <summary>Başka bir seviye olayı veya test doğrudan bloğu tetikleyebilir.</summary>
        public void Trigger() => logic?.Trigger();

        void Update()
        {
            if (hooks.Count == 0)
            {
                hookSearchTimer -= Time.deltaTime;
                if (hookSearchTimer <= 0f) RefreshHooks();
            }

            bool playerInside = IsPlayerInside();
            if (playerInside) logic.Trigger();
            if (IsHookedToThisBlock()) logic.Trigger();
            logic.Tick(Time.deltaTime, playerInside);
            ApplyState();
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            PlayerMotor motor = collision.collider.GetComponentInParent<PlayerMotor>();
            if (motor == null || !motor.IsGrounded) return;
            Collider2D playerCollider = motor.BodyCollider;
            if (playerCollider != null && playerCollider.bounds.min.y >= GetComponent<Collider2D>().bounds.max.y - 0.08f)
                logic?.Trigger();
        }

        void OnDisable()
        {
            for (int i = 0; i < hooks.Count; i++)
                if (hooks[i] != null) hooks[i].StateChanged -= OnHookStateChanged;
            hooks.Clear();
        }

        void RefreshHooks()
        {
            hooks.Clear();
            hooks.AddRange(FindObjectsByType<GrappleHook>(FindObjectsSortMode.None));
            for (int i = 0; i < hooks.Count; i++) hooks[i].StateChanged += OnHookStateChanged;
            hookSearchTimer = 1f;
        }

        void OnHookStateChanged(HookState state)
        {
            if ((state == HookState.Stuck || state == HookState.Pulling) && IsHookedToThisBlock())
                logic?.Trigger();
        }

        bool IsHookedToThisBlock()
        {
            Bounds bounds = BlockBounds();
            bounds.Expand(0.12f);
            for (int i = hooks.Count - 1; i >= 0; i--)
            {
                GrappleHook hook = hooks[i];
                if (hook == null) { hooks.RemoveAt(i); continue; }
                if ((hook.State == HookState.Stuck || hook.State == HookState.Pulling) && bounds.Contains(hook.ActivePoint)) return true;
            }
            return false;
        }

        bool IsPlayerInside()
        {
            Bounds bounds = BlockBounds();
            Collider2D[] overlaps = Physics2D.OverlapBoxAll(bounds.center, bounds.size * 0.9f, 0f, LayerMask.GetMask("Player"));
            for (int i = 0; i < overlaps.Length; i++)
                if (overlaps[i].GetComponentInParent<PlayerMotor>() != null) return true;
            return false;
        }

        void ApplyState()
        {
            bool visible = logic.IsVisible;
            if (!visible && solidCollider != null)
            {
                Collider2D disappearingSurface = solidCollider;
                solidCollider = null;
                Destroy(disappearingSurface);
            }
            else if (visible && solidCollider == null)
            {
                BoxCollider2D restoredCollider = gameObject.AddComponent<BoxCollider2D>();
                restoredCollider.size = blockSize;
                restoredCollider.offset = colliderOffset;
                solidCollider = restoredCollider;
            }
            if (visualRenderer != null) visualRenderer.enabled = visible;
            if (!visible)
            {
                visual.localPosition = visualOrigin;
                return;
            }

            if (logic.State == CrumbleState.Shaking)
            {
                float phase = Time.time * 42f;
                visual.localPosition = visualOrigin + new Vector3(Mathf.Sin(phase), Mathf.Cos(phase * 1.31f), 0f) * shakeDistance;
            }
            else visual.localPosition = visualOrigin;
        }

        Bounds BlockBounds()
        {
            if (solidCollider != null) return solidCollider.bounds;
            Vector3 center = transform.TransformPoint(colliderOffset);
            Vector3 size = Vector3.Scale((Vector3)blockSize, transform.lossyScale);
            return new Bounds(center, size);
        }
    }
}
