using Game.Combat;
using Game.Boss;
using Game.Enemies;
using Game.Hook;
using Game.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Audio
{
    public sealed class SfxEventBridge : MonoBehaviour
    {
        GrappleHook hook;
        SwordAttack sword;
        PlayerMotor motor;
        PlayerHealth playerHealth;
        EnemyBrain enemy;
        BossBrain boss;
        HookState previousHook;
        GameObject previousSelection;
        Button button;

        void Awake()
        {
            hook = GetComponent<GrappleHook>();
            sword = GetComponent<SwordAttack>();
            motor = GetComponent<PlayerMotor>();
            playerHealth = GetComponent<PlayerHealth>();
            enemy = GetComponent<EnemyBrain>();
            boss = GetComponent<BossBrain>();
            button = GetComponent<Button>();
            if (hook != null) { previousHook = hook.State; hook.StateChanged += OnHookState; }
            if (hook != null) hook.NonHookableHit += OnNonHookableHit;
            if (sword != null) { sword.SlashStarted += OnSlashStarted; sword.HitOccurred += OnHit; sword.LaunchStrikeHitOccurred += OnLaunchStrikeHit; sword.BlockedHitOccurred += OnBlocked; }
            if (motor != null) { motor.Jumped += OnJump; motor.Landed += OnLand; }
            if (playerHealth != null) { playerHealth.Damaged += OnPlayerHurt; playerHealth.Died += OnPlayerDeath; }
            if (enemy != null) enemy.StateChanged += OnEnemyState;
            if (boss != null)
            {
                boss.SlamStarted += OnBossSlam;
                boss.ShockwaveStarted += OnBossShockwave;
                boss.ShieldBashStarted += OnBossShieldBash;
                boss.ChargeStarted += OnBossCharge;
            }
            if (button != null) button.onClick.AddListener(OnButtonClick);
        }

        void OnDestroy()
        {
            if (hook != null) hook.StateChanged -= OnHookState;
            if (hook != null) hook.NonHookableHit -= OnNonHookableHit;
            if (sword != null) { sword.SlashStarted -= OnSlashStarted; sword.HitOccurred -= OnHit; sword.LaunchStrikeHitOccurred -= OnLaunchStrikeHit; sword.BlockedHitOccurred -= OnBlocked; }
            if (motor != null) { motor.Jumped -= OnJump; motor.Landed -= OnLand; }
            if (playerHealth != null) { playerHealth.Damaged -= OnPlayerHurt; playerHealth.Died -= OnPlayerDeath; }
            if (enemy != null) enemy.StateChanged -= OnEnemyState;
            if (boss != null)
            {
                boss.SlamStarted -= OnBossSlam;
                boss.ShockwaveStarted -= OnBossShockwave;
                boss.ShieldBashStarted -= OnBossShieldBash;
                boss.ChargeStarted -= OnBossCharge;
            }
            if (button != null) button.onClick.RemoveListener(OnButtonClick);
        }

        void Update()
        {
            if (motor != null && motor.IsGrounded && Mathf.Abs(motor.Velocity.x) > 0.01f) SfxPlayer.Play("footstep_stone");
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != previousSelection && selected != null) SfxPlayer.Play("ui_select");
            previousSelection = selected;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) SfxPlayer.Play("ui_back");
        }

        void OnHookState(HookState next)
        {
            if (previousHook == HookState.InHand && next == HookState.Thrown) SfxPlayer.Play("hook_throw");
            if (next == HookState.Stuck && previousHook != HookState.Stuck) NotifyHookStuck();
            if ((next == HookState.Pulling && previousHook == HookState.Stuck) || next == HookState.Reeling) SfxPlayer.Play("hook_pull");
            if (next == HookState.Returning) SfxPlayer.Play("hook_retract");
            previousHook = next;
        }

        void OnSlashStarted(int step, Vector2 pivot, float aimAngle, float arcDegrees,
            float windup, float active, float handTipDistance) => SfxPlayer.Play("sword_swing");

        void OnHit(Vector2 point, Vector2 direction, bool killed)
        {
            if (sword != null && sword.LastHitWasLaunchStrike) return;
            var ground = Physics2D.OverlapCircle(point, 0.12f, LayerMask.GetMask("Ground"));
            SfxPlayer.Play(ground != null ? "sword_hit_stone" : "sword_hit_flesh");
        }
        void OnLaunchStrikeHit(Vector2 point, Vector2 direction, bool killed) => SfxPlayer.Play("sword_hit_flesh");
        void OnBlocked(Vector2 point, Vector2 direction) => NotifyBlockedHit();
        void OnNonHookableHit(Collider2D surface) => SfxPlayer.Play("hook_deflect_metal");
        public void NotifyBlockedHit() => SfxPlayer.Play("sword_hit_shield");
        public void NotifyHookStuck() => SfxPlayer.Play("hook_stick_stone");
        void OnBossSlam() => SfxPlayer.Play("boss_slam");
        void OnBossShockwave() => SfxPlayer.Play("shockwave_rumble");
        void OnBossShieldBash() => SfxPlayer.Play("shield_bash");
        void OnBossCharge() => SfxPlayer.Play("shield_bash");
        void OnJump() => SfxPlayer.Play("jump");
        void OnPlayerHurt() => SfxPlayer.Play("player_hurt");
        void OnPlayerDeath() => SfxPlayer.Play("player_death");
        void OnButtonClick()
        {
            string name = gameObject.name.ToLowerInvariant();
            bool back = name.Contains("back") || name.Contains("resume") || name.Contains("close") || name.Contains("geri") || name.Contains("kapat");
            SfxPlayer.Play(back ? "ui_back" : "ui_select");
        }
        void OnEnemyState(EnemyState previous, EnemyState next)
        {
            if (next == EnemyState.Telegraph && enemy is BruteBrain) SfxPlayer.Play("brute_telegraph");
            if (next == EnemyState.Hurt || next == EnemyState.Stunned) SfxPlayer.Play("enemy_hurt");
        }

        void OnLand()
        {
            float speed = Mathf.Abs(motor != null ? motor.Velocity.y : 0f);
            SfxPlayer.Play(speed > SfxPlayer.HeavyLandingSpeed ? "land_heavy" : "land_soft");
        }
    }
}
