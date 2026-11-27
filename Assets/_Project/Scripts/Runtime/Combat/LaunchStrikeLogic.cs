using UnityEngine;

namespace Game.Combat
{
    public struct LaunchStrikeBonus
    {
        public float Damage;
        public float Knockback;
        public float Hitstop;
        public float Stun;
        public float Trauma;
        public float CameraKick;
    }

    public sealed class LaunchStrikeLogic
    {
        float remaining;
        bool consumed;

        public bool IsActive => remaining > 0f && !consumed;
        public float Remaining => remaining;

        public void Open(float duration)
        {
            remaining = Mathf.Max(0f, duration);
            consumed = false;
        }

        public void Close()
        {
            remaining = 0f;
            consumed = true;
        }

        public void Tick(float deltaTime)
        {
            if (remaining <= 0f || consumed) return;
            remaining = Mathf.Max(0f, remaining - Mathf.Max(0f, deltaTime));
            if (remaining <= 0f) consumed = true;
        }

        public bool Consume()
        {
            if (!IsActive) return false;
            consumed = true;
            remaining = 0f;
            return true;
        }

        public static LaunchStrikeBonus CalculateBonus(float damage, float knockback, float hitstop,
            float stun, float trauma, float cameraKick, float damageMultiplier,
            float knockbackMultiplier, float hitstopBonus, float stunBonus,
            float traumaMultiplier, float cameraKickMultiplier)
        {
            return new LaunchStrikeBonus
            {
                Damage = damage * Mathf.Max(0f, damageMultiplier),
                Knockback = knockback * Mathf.Max(0f, knockbackMultiplier),
                Hitstop = hitstop + Mathf.Max(0f, hitstopBonus),
                Stun = stun + Mathf.Max(0f, stunBonus),
                Trauma = trauma * Mathf.Max(0f, traumaMultiplier),
                CameraKick = cameraKick * Mathf.Max(0f, cameraKickMultiplier)
            };
        }
    }
}
