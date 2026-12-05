using UnityEngine;

namespace Game.Enemies
{
    [CreateAssetMenu(menuName = "Kanca/Dusman/Enemy Debug Settings", fileName = "EnemyDebugSettings")]
    public sealed class EnemyDebugSettings : ScriptableObject
    {
        public bool showPatrol = true;
        public bool showProbes = true;
        public bool showPerception = true;
        public bool showStateLabel = true;
    }
}
