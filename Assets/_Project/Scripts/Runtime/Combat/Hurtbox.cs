using UnityEngine;

namespace Game.Combat
{
    /// <summary>Damage query collider, kept separate from the owner's movement body.</summary>
    [DisallowMultipleComponent]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] Collider2D hurtCollider;
        [SerializeField] MonoBehaviour damageOwner;

        public Collider2D Collider => hurtCollider;
        public IDamageable Damageable => damageOwner as IDamageable;
        public MonoBehaviour Owner => damageOwner;

        void Awake()
        {
            if (hurtCollider == null) hurtCollider = GetComponent<Collider2D>();
            if (damageOwner == null)
            {
                MonoBehaviour[] parents = GetComponentsInParent<MonoBehaviour>(true);
                foreach (MonoBehaviour candidate in parents)
                    if (candidate is IDamageable) { damageOwner = candidate; break; }
            }
            if (hurtCollider == null || Damageable == null)
                Debug.LogError("Hurtbox requires a collider and an IDamageable owner.", this);
        }
    }
}
