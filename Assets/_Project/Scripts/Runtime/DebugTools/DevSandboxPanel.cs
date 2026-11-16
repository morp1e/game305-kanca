using System.Collections.Generic;
using Game.Boss;
using Game.Combat;
using Game.Enemies;
using Game.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Game.DebugTools
{
    /// <summary>Yalnız Dev Sandbox sahnesinde bulunan deneme kontrolleri.</summary>
    public sealed class DevSandboxPanel : MonoBehaviour
    {
        [SerializeField] PlayerMotor player;
        [SerializeField] PlayerHealth playerHealth;
        [SerializeField] GameObject[] spawnPrefabs = new GameObject[5];
        [SerializeField] float spawnDistance = 4f;
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly Dictionary<Behaviour, bool> behaviourStates = new Dictionary<Behaviour, bool>();
        readonly Dictionary<Rigidbody2D, bool> bodyStates = new Dictionary<Rigidbody2D, bool>();
        int selectedType;
        int timeScaleIndex;
        bool visible;
        bool frozen;
        bool showColliders;
        Camera sceneCamera;

        public bool IsFrozen => frozen;
        public bool IsInvulnerable => playerHealth != null && playerHealth.DebugInvulnerable;

        void Awake()
        {
            if (playerHealth == null && player != null) playerHealth = player.GetComponent<PlayerHealth>();
            sceneCamera = Camera.main;
            HitstopService.Ensure(gameObject);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f2Key.wasPressedThisFrame) visible = !visible;
            if (visible)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectType(1);
                if (keyboard.digit2Key.wasPressedThisFrame) SelectType(2);
                if (keyboard.digit3Key.wasPressedThisFrame) SelectType(3);
                if (keyboard.digit4Key.wasPressedThisFrame) SelectType(4);
                if (keyboard.digit5Key.wasPressedThisFrame) SelectType(5);
                if (keyboard.f3Key.wasPressedThisFrame) SpawnSelected();
            }

            if (keyboard.f4Key.wasPressedThisFrame) KillAllEnemies();
            if (keyboard.f5Key.wasPressedThisFrame) ReloadScene();
            if (keyboard.f6Key.wasPressedThisFrame && playerHealth != null)
                playerHealth.DebugInvulnerable = !playerHealth.DebugInvulnerable;
            if (keyboard.f7Key.wasPressedThisFrame) SetFrozen(!frozen);
            if (keyboard.f8Key.wasPressedThisFrame) CycleTimeScale();
            if (keyboard.f9Key.wasPressedThisFrame) showColliders = !showColliders;
            if (frozen) FreezeNewEnemies();
        }

        void OnGUI()
        {
            if (visible)
            {
                string typeName = selectedType >= 0 && selectedType < spawnPrefabs.Length && spawnPrefabs[selectedType] != null
                    ? spawnPrefabs[selectedType].name
                    : "atanmadı";
                string text = "DEV SANDBOX\n1-5 Tür seç  |  F3 Spawn  |  F4 Düşmanları öldür" +
                    "\nF5 Sahneyi yenile  |  F6 Ölümsüzlük: " + IsInvulnerable +
                    "\nF7 AI/fizik dondur: " + frozen + "  |  F8 Yavaş çekim: " + DevSandboxMath.TimeScaleAt(timeScaleIndex).ToString("0.##") +
                    "\nF9 Collider: " + showColliders + "  |  Seçili: " + typeName + "\nF2 Paneli kapat";
                GUI.Box(new Rect(12f, 12f, 470f, 126f), text);
            }

            if (showColliders) DrawColliderBounds();
        }

        void SelectType(int number)
        {
            int index = DevSandboxMath.EnemyTypeFromNumber(number, spawnPrefabs.Length);
            if (index >= 0) selectedType = index;
        }

        void SpawnSelected()
        {
            if (player == null || selectedType < 0 || selectedType >= spawnPrefabs.Length || spawnPrefabs[selectedType] == null) return;
            Vector2 position = DevSandboxMath.SpawnPosition(player.transform.position, player.Facing, spawnDistance);
            GameObject instance = Instantiate(spawnPrefabs[selectedType], position, Quaternion.identity);
            spawned.Add(instance);
            BossBrain boss = instance.GetComponent<BossBrain>();
            if (boss != null) boss.BeginFight();
            if (frozen) FreezeNewEnemies();
        }

        void KillAllEnemies()
        {
            EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
            foreach (EnemyHealth enemy in enemies) enemy.KillForDebug();
            BossBrain[] bosses = FindObjectsByType<BossBrain>(FindObjectsSortMode.None);
            foreach (BossBrain boss in bosses) boss.KillForDebug();
            spawned.Clear();
        }

        void ReloadScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(scene.path)) SceneManager.LoadScene(scene.path);
            else SceneManager.LoadScene(scene.buildIndex);
        }

        void SetFrozen(bool value)
        {
            frozen = value;
            behaviourStates.Clear();
            bodyStates.Clear();
            if (frozen) FreezeNewEnemies();
            else RestoreEnemies();
        }

        void FreezeNewEnemies()
        {
            foreach (EnemyBrain brain in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) FreezeObject(brain);
            foreach (BossBrain brain in FindObjectsByType<BossBrain>(FindObjectsSortMode.None)) FreezeObject(brain);
        }

        void FreezeObject(Behaviour behaviour)
        {
            if (behaviour != null && !behaviourStates.ContainsKey(behaviour))
            {
                behaviourStates.Add(behaviour, behaviour.enabled);
                behaviour.enabled = false;
            }

            if (behaviour == null) return;
            Rigidbody2D[] bodies = behaviour.GetComponentsInChildren<Rigidbody2D>(true);
            foreach (Rigidbody2D body in bodies)
            {
                if (bodyStates.ContainsKey(body)) continue;
                bodyStates.Add(body, body.simulated);
                body.simulated = false;
            }
        }

        void RestoreEnemies()
        {
            foreach (KeyValuePair<Rigidbody2D, bool> item in bodyStates)
                if (item.Key != null) item.Key.simulated = item.Value;
            foreach (KeyValuePair<Behaviour, bool> item in behaviourStates)
                if (item.Key != null) item.Key.enabled = item.Value;
            bodyStates.Clear();
            behaviourStates.Clear();
        }

        void CycleTimeScale()
        {
            timeScaleIndex = DevSandboxMath.NextTimeScaleIndex(timeScaleIndex, 3);
            HitstopService.SetBaseTimeScale(DevSandboxMath.TimeScaleAt(timeScaleIndex));
        }

        void DrawColliderBounds()
        {
            if (sceneCamera == null) sceneCamera = Camera.main;
            if (sceneCamera == null) return;
            Color oldColor = GUI.color;
            GUI.color = Color.green;
            foreach (Collider2D collider in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
            {
                if (!collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                Bounds bounds = collider.bounds;
                Vector3 min = sceneCamera.WorldToScreenPoint(bounds.min);
                Vector3 max = sceneCamera.WorldToScreenPoint(bounds.max);
                Rect rect = Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
                GUI.Box(rect, GUIContent.none);
            }
            GUI.color = oldColor;
        }

        void OnDestroy()
        {
            if (frozen) RestoreEnemies();
            HitstopService.SetBaseTimeScale(1f);
        }
    }
}
