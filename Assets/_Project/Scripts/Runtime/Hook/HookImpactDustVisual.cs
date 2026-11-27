using System.Collections;
using UnityEngine;

namespace Game.Hook
{
    /// <summary>Kanca saplanınca üç karelik toz çizimini oynatır.</summary>
    public sealed class HookImpactDustVisual : MonoBehaviour
    {
        [SerializeField] GrappleHook hook;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite[] frames;
        [SerializeField, Min(0f)] float frameSeconds = 0.04f;
        Coroutine routine;

        public int CurrentFrame { get; private set; } = -1;

        void OnEnable()
        {
            if (hook != null) hook.StateChanged += OnHookStateChanged;
        }

        void OnDisable()
        {
            if (hook != null) hook.StateChanged -= OnHookStateChanged;
            StopEffect();
        }

        void OnHookStateChanged(HookState state)
        {
            if (state == HookState.Stuck) Play();
        }

        public void Play()
        {
            if (routine != null) StopCoroutine(routine);
            if (hook != null) transform.position = hook.ActivePoint;
            routine = StartCoroutine(Animate());
        }

        IEnumerator Animate()
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0)
            {
                StopEffect();
                yield break;
            }

            spriteRenderer.enabled = true;
            for (int i = 0; i < frames.Length; i++)
            {
                CurrentFrame = i;
                spriteRenderer.sprite = frames[i];
                if (frameSeconds > 0f) yield return new WaitForSeconds(frameSeconds);
                else yield return null;
            }

            StopEffect();
        }

        void StopEffect()
        {
            routine = null;
            CurrentFrame = -1;
            if (spriteRenderer == null) return;
            spriteRenderer.enabled = false;
            spriteRenderer.sprite = null;
        }
    }
}
