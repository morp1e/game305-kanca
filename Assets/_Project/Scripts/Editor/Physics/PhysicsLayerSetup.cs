using UnityEditor;
using UnityEngine;

namespace Game.Editor.Physics
{
    /// <summary>Kancanın 2D etkileşim çiftlerini Unity fizik matrisi üzerinden kurar.</summary>
    public static class PhysicsLayerSetup
    {
        [MenuItem("Tools/Necrosword/Setup/Fizik Katmanlarini Duzelt")]
        public static void ConfigurePlayerTriggerCollision()
        {
            int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
            int player = LayerMask.NameToLayer("Player");
            if (ignoreRaycast < 0 || player < 0)
            {
                Debug.LogError("Ignore Raycast veya Player katmanı bulunamadı.");
                return;
            }

            Physics2D.IgnoreLayerCollision(ignoreRaycast, player, false);
            AssetDatabase.SaveAssets();
            Debug.Log("2D fizik: Ignore Raycast ile Player trigger etkileşimi etkin.");
        }
    }
}
