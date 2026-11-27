using System;
using Game.Visual;
using UnityEngine;

namespace Game.Boss
{
    /// <summary>Boss durumlarını görsel kliplere çevirir; mekanik süreleri animasyona aktarır.</summary>
    public sealed class BossAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("Boss görselindeki animasyon oynatıcı.")]
        SpriteAnimPlayer player;
        BossState currentState;
        float durationRemaining;
        bool movingAttack;
        BossAttack currentAttack;
        bool playingHurt;
        bool subscribedToPlayer;

        void Awake() => EnsurePlayerBinding();

        void EnsurePlayerBinding()
        {
            if (player == null) player = GetComponent<SpriteAnimPlayer>();
            if (player != null && !subscribedToPlayer)
            {
                player.ClipFinished += OnClipFinished;
                subscribedToPlayer = true;
            }
        }

        void Update()
        {
            durationRemaining = Mathf.Max(0f, durationRemaining - Time.deltaTime);
        }

        public void PlayState(BossState state, float durationSeconds = 0f, bool isMovingAttack = false, BossAttack attack = null)
        {
            EnsurePlayerBinding();
            if (player == null) return;

            currentState = state;
            durationRemaining = durationSeconds;
            movingAttack = isMovingAttack;
            currentAttack = attack;
            playingHurt = false;
            string clipName = AvailableClipFor(state, isMovingAttack, attack);
            if (UsesDuration(state) && durationSeconds > 0f) player.Play(clipName, durationSeconds);
            else player.Play(clipName);
        }

        public void PlayHurt()
        {
            EnsurePlayerBinding();
            if (player == null) return;
            playingHurt = true;
            player.Play("hurt");
        }

        public void SetFlip(bool faceLeft)
        {
            EnsurePlayerBinding();
            player?.SetFlip(faceLeft);
        }

        public static string ClipFor(BossState state, bool isMovingAttack = false, BossAttack attack = null)
        {
            if (state == BossState.Patrol || state == BossState.Chase) return "walk";
            if (attack != null)
            {
                bool bash = attack.id != null && attack.id.IndexOf("bash", StringComparison.OrdinalIgnoreCase) >= 0;
                if (state == BossState.Telegraph)
                {
                    if (attack.movement == BossMoveType.Slam) return "slam_windup";
                    if (bash) return "bash_windup";
                }
                if (state == BossState.Active)
                {
                    if (attack.movement == BossMoveType.Slam) return "slam_impact";
                    if (bash) return "bash_hit";
                    if (attack.movement == BossMoveType.Charge) return "charge";
                }
            }
            return GenericClipFor(state, isMovingAttack);
        }

        string AvailableClipFor(BossState state, bool isMovingAttack, BossAttack attack)
        {
            string requested = ClipFor(state, isMovingAttack, attack);
            return player.GetClipDuration(requested) > 0f ? requested : GenericClipFor(state, isMovingAttack);
        }

        static string GenericClipFor(BossState state, bool isMovingAttack)
        {
            switch (state)
            {
                case BossState.Telegraph: return "windup";
                case BossState.Active: return isMovingAttack ? "move" : "attack";
                case BossState.Recover:
                case BossState.ShieldRewind: return "recover";
                case BossState.Staggered: return "stagger";
                case BossState.Dead: return "death";
                case BossState.Dormant:
                case BossState.Intro:
                case BossState.Idle:
                case BossState.Select:
                case BossState.PhaseTransition:
                default: return "idle";
            }
        }

        static bool UsesDuration(BossState state)
        {
            return state == BossState.Telegraph || state == BossState.Active ||
                   state == BossState.Recover || state == BossState.Staggered;
        }

        void OnClipFinished(string clipName)
        {
            if (!playingHurt || clipName != "hurt") return;
            playingHurt = false;
            if (player == null) return;

            string clipNameToResume = AvailableClipFor(currentState, movingAttack, currentAttack);
            if (UsesDuration(currentState) && durationRemaining > 0f)
                player.Play(clipNameToResume, durationRemaining);
            else player.Play(clipNameToResume);
        }

        void OnDestroy()
        {
            if (player != null && subscribedToPlayer) player.ClipFinished -= OnClipFinished;
        }
    }
}
