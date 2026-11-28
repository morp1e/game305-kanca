using Game.Visual;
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
        }

        void Start()
        {
            if (brain != null) PlayForState(brain.CurrentState);
        }

        void FixedUpdate()
        {
            if (brain == null || (brain.CurrentState != EnemyState.Wait && brain.CurrentState != EnemyState.Search)) return;
            string desiredClip = ClipName(brain.CurrentState, brain is FlyerBrain, brain.IsMoving);
            if (desiredClip != activeClipName) PlayForState(brain.CurrentState);
        }

        void OnDisable()
        {
            if (brain != null) brain.StateChanged -= HandleStateChanged;
        }

        void HandleStateChanged(EnemyState previous, EnemyState next) => PlayForState(next);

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
            string clip = ClipName(state, brain is FlyerBrain, brain.IsMoving);
            if (state == EnemyState.Search && brain.Definition != null && brain.Definition.visualSet != null &&
                brain.Definition.visualSet.Find(clip) == null && brain.Definition.visualSet.Find("idle") != null)
                clip = "idle";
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
                    return flyer ? "fly" : "walk";
                case EnemyState.Search:
                    return moving ? (flyer ? "fly" : "walk") : "idle";
                case EnemyState.Wait:
                    return moving ? (flyer ? "fly" : "walk") : "idle";
                case EnemyState.Notice:
                case EnemyState.Pulled:
                    return "idle";
                case EnemyState.Telegraph:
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
