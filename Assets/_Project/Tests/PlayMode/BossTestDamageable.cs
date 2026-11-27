using Game.Combat;
using UnityEngine;

namespace Game.Tests
{
    public sealed class BossTestDamageable : MonoBehaviour, IDamageable
    {
        public int HitCount { get; private set; }
        public float TotalDamage { get; private set; }

        public void TakeHit(HitInfo hit)
        {
            HitCount++;
            TotalDamage += hit.Damage;
        }
    }
}
