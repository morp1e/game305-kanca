using Game.Visual;
using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Düşman mekanik durumlarını görsel animasyon kliplerine bağlar.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(EnemyVisualFeedback))]
    public sealed class EnemyAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("Durum değişikliklerini bildiren düşman beyni.")]
        EnemyBrain brain;
        [SerializeField, Tooltip("Animasyon oynatıcısı.")]
        SpriteAnimPlayer player;
        SpriteRenderer spriteRenderer;
        Sprite fallbackSprite;
        string activeClipName;

        public event Action<string> FrameEvent;
        public bool CanReceiveFrameEvents(string clipName)
        {
            return player != null && player.isActiveAndEnabled && player.gameObject.activeInHierarchy &&
                TryGetFrameEventTime(clipName, 0f, out _);
        }

        void Awake()
        {
            if (brain == null) brain = GetComponent<EnemyBrain>();
            if (player == null) player = GetComponentInChildren<SpriteAnimPlayer>();
            if (player != null) spriteRenderer = player.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (fallbackSprite == null && spriteRenderer != null)
                fallbackSprite = spriteRenderer.sprite;
            if (GetComponent<EnemyVisualFeedback>() == null)
                gameObject.AddComponent<EnemyVisualFeedback>();
        }

        void OnEnable()
        {
            if (brain != null) brain.StateChanged += HandleStateChanged;
            if (player != null) player.FrameEvent += HandleFrameEvent;
        }

        void Start()
        {
            if (brain != null) PlayForState(brain.CurrentState);
        }

        void FixedUpdate()
        {
            if (brain == null || (brain.CurrentState != EnemyState.Wait && brain.CurrentState != EnemyState.Search &&
                brain.CurrentState != EnemyState.Patrol && brain.CurrentState != EnemyState.Chase &&
                brain.CurrentState != EnemyState.Flee)) return;
            string desiredClip = ClipNameForBrain(brain.CurrentState);
            if (desiredClip != activeClipName) PlayForState(brain.CurrentState);
        }

        void OnDisable()
        {
            if (brain != null) brain.StateChanged -= HandleStateChanged;
            if (player != null) player.FrameEvent -= HandleFrameEvent;
        }

        void HandleFrameEvent(string clipName) => FrameEvent?.Invoke(clipName);
        void HandleStateChanged(EnemyState previous, EnemyState next) => PlayForState(next);

        string ClipNameForBrain(EnemyState state)
        {
            string clip = ClipName(state, brain is FlyerBrain, brain.IsMoving);
            if (state == EnemyState.Patrol && brain is FlyerBrain && clip == "idle" &&
                brain.Definition != null && brain.Definition.visualSet != null && brain.Definition.visualSet.Find("idle") == null &&
                brain.Definition.visualSet.Find("fly") != null)
                return "fly";
            if (state == EnemyState.Search && brain.Definition != null && brain.Definition.visualSet != null &&
                brain.Definition.visualSet.Find(clip) == null && brain.Definition.visualSet.Find("idle") != null)
                return "idle";
            return clip;
        }

        public bool TryGetFrameEventTime(string clipName, float playbackDuration, out float eventTime)
        {
            return TryGetFrameEventTime(brain != null && brain.Definition != null ? brain.Definition.visualSet : null,
                clipName, playbackDuration, out eventTime);
        }

        public static bool TryGetFrameEventTime(SpriteAnimSet visualSet, string clipName, float playbackDuration,
            out float eventTime)
        {
            eventTime = 0f;
            SpriteAnimClip clip = visualSet != null ? visualSet.Find(clipName) : null;
            if (clip == null || clip.frames == null || clip.frames.Length == 0 ||
                clip.eventFrame < 0 || clip.eventFrame >= clip.frames.Length) return false;
            float frameDuration = playbackDuration > 0f
                ? playbackDuration / clip.frames.Length
                : 1f / Mathf.Max(.01f, clip.fps);
            eventTime = clip.eventFrame * frameDuration;
            return true;
        }

        public void ResetToIdle()
        {
            if (player == null || brain == null) return;
            if (brain.Definition == null || brain.Definition.visualSet == null || brain.Definition.visualSet.Find("idle") == null)
            {
                player.Stop();
                activeClipName = null;
                if (spriteRenderer != null) spriteRenderer.sprite = fallbackSprite;
                return;
            }
            activeClipName = "idle";
            player.Play("idle", true);
        }

        void PlayForState(EnemyState state)
        {
            if (player == null || brain == null) return;
            string clip = ClipNameForBrain(state);
            if (brain.Definition == null || brain.Definition.visualSet == null || brain.Definition.visualSet.Find(clip) == null)
            {
                player.Stop();
                activeClipName = clip;
                if (spriteRenderer != null) spriteRenderer.sprite = fallbackSprite;
                return;
            }
            if (state == EnemyState.Wait && activeClipName == clip) return;
            activeClipName = clip;
            if (state == EnemyState.Telegraph)
                player.Play(clip, brain.Definition != null ? brain.Definition.telegraphDuration : 0f);
            else if (state == EnemyState.Attack)
                player.Play(clip, brain.Definition != null ? brain.Definition.attackDuration : 0f);
            else if (state == EnemyState.Hurt || state == EnemyState.Stunned)
                player.Play(clip, brain.StunDuration);
            else if (state == EnemyState.Recover)
                player.Play(clip, brain.RecoveryDuration);
            else if (state == EnemyState.Dead)
                player.Play(clip, false);
            else
                player.Play(clip);
        }

        public static string ClipName(EnemyState state, bool flyer)
        {
            return ClipName(state, flyer, false);
        }

        public static string ClipName(EnemyState state, bool flyer, bool moving)
        {
            switch (state)
            {
                case EnemyState.Patrol:
                case EnemyState.Chase:
                case EnemyState.Flee:
                    return moving ? (flyer ? "fly" : "walk") : "idle";
                case EnemyState.Search:
                    return moving ? (flyer ? "fly" : "walk") : "idle";
                case EnemyState.Wait:
                    return moving ? (flyer ? "fly" : "walk") : "idle";
                case EnemyState.Notice:
                case EnemyState.Pulled:
                    return "idle";
                case EnemyState.Telegraph:
                case EnemyState.Blink:
                    return "windup";
                case EnemyState.Attack:
                    return "attack";
                case EnemyState.Recover:
                    return "recover";
                case EnemyState.Hurt:
                case EnemyState.Stunned:
                    return "hurt";
                case EnemyState.Dead:
                    return "death";
                default:
                    return "idle";
            }
        }
    }
}
