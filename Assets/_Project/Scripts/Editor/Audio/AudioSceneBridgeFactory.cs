using Game.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor.Audio
{
    public static class AudioSceneBridgeFactory
    {
        [MenuItem("Tools/Necrosword/Content/Acik Sahneye Ses Koprulerini Ekle")]
        public static void AttachToOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            int added = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = 0; i < behaviours.Length; i++)
                {
                    var item = behaviours[i];
                    if (!(item is Game.Hook.GrappleHook || item is Game.Combat.SwordAttack || item is Game.Player.PlayerMotor || item is Game.Player.PlayerHealth || item is Game.Enemies.EnemyBrain || item is Game.Boss.BossBrain)) continue;
                    if (item.GetComponent<SfxEventBridge>() == null) { Undo.AddComponent<SfxEventBridge>(item.gameObject); added++; }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[AudioSceneBridgeFactory] Ses koprusu eklendi: " + added);
        }
    }
}
