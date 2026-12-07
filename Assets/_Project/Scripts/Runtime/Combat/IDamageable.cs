using UnityEngine;

namespace Game.Combat
{
    public interface IDamageable
    {
        HitResult TakeHit(HitInfo hit);
    }
}
