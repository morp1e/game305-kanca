using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Audio
{
    public sealed class SfxBridgeBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartBootstrap()
        {
            var host = new GameObject("SfxBridgeBootstrap");
            DontDestroyOnLoad(host);
            host.AddComponent<SfxBridgeBootstrap>();
        }

        void Awake() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;
        void Start() => StartCoroutine(AttachLoop());

        IEnumerator AttachLoop()
        {
            while (true)
            {
                var hooks = FindObjectsByType<Game.Hook.GrappleHook>(FindObjectsSortMode.None);
                for (int i = 0; i < hooks.Length; i++) Attach(hooks[i].gameObject);
                var swords = FindObjectsByType<Game.Combat.SwordAttack>(FindObjectsSortMode.None);
                for (int i = 0; i < swords.Length; i++) Attach(swords[i].gameObject);
                var motors = FindObjectsByType<Game.Player.PlayerMotor>(FindObjectsSortMode.None);
                for (int i = 0; i < motors.Length; i++) Attach(motors[i].gameObject);
                var players = FindObjectsByType<Game.Player.PlayerHealth>(FindObjectsSortMode.None);
                for (int i = 0; i < players.Length; i++) Attach(players[i].gameObject);
                var enemies = FindObjectsByType<Game.Enemies.EnemyBrain>(FindObjectsSortMode.None);
                for (int i = 0; i < enemies.Length; i++) Attach(enemies[i].gameObject);
                var bosses = FindObjectsByType<Game.Boss.BossBrain>(FindObjectsSortMode.None);
                for (int i = 0; i < bosses.Length; i++) Attach(bosses[i].gameObject);
                var buttons = FindObjectsByType<Button>(FindObjectsSortMode.None);
                for (int i = 0; i < buttons.Length; i++) Attach(buttons[i].gameObject);
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var hook in root.GetComponentsInChildren<Game.Hook.GrappleHook>(true)) Attach(hook.gameObject);
                foreach (var sword in root.GetComponentsInChildren<Game.Combat.SwordAttack>(true)) Attach(sword.gameObject);
                foreach (var motor in root.GetComponentsInChildren<Game.Player.PlayerMotor>(true)) Attach(motor.gameObject);
                foreach (var player in root.GetComponentsInChildren<Game.Player.PlayerHealth>(true)) Attach(player.gameObject);
                foreach (var enemy in root.GetComponentsInChildren<Game.Enemies.EnemyBrain>(true)) Attach(enemy.gameObject);
                foreach (var boss in root.GetComponentsInChildren<Game.Boss.BossBrain>(true)) Attach(boss.gameObject);
                foreach (var button in root.GetComponentsInChildren<Button>(true)) Attach(button.gameObject);
            }
        }
        static void Attach(GameObject target)
        {
            if (target != null && target.GetComponent<SfxEventBridge>() == null) target.AddComponent<SfxEventBridge>();
        }
    }
}
