using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public class PlayerTriggerLayerTests
    {
        const BindingFlags Methods = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void PlayerListeningTriggersCanCollideWithPlayerInScenesAndPrefabs()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            Assert.That(playerLayer, Is.GreaterThanOrEqualTo(0), "Player layer is missing");
            var failures = new List<string>();
            var found = new HashSet<string>();

            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes/Levels", "Assets/_Project/Scenes/Sandbox" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    foreach (GameObject root in scene.GetRootGameObjects()) Inspect(root, path, playerLayer, found, failures);
                }
                finally { EditorSceneManager.CloseScene(scene, true); }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try { Inspect(root, path, playerLayer, found, failures); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            Assert.That(found.Count, Is.GreaterThan(0), "No player-listening trigger colliders were scanned");
            TestContext.WriteLine("Player-listening trigger inventory:\n" + string.Join("\n", found.OrderBy(entry => entry)));
            Assert.That(failures, Is.Empty, "Player-listening triggers with disabled collision pairs:\n" + string.Join("\n", failures));
        }

        static void Inspect(GameObject root, string path, int playerLayer, HashSet<string> found, List<string> failures)
        {
            foreach (Collider2D collider in root.GetComponentsInChildren<Collider2D>(true))
            {
                if (!collider.isTrigger) continue;
                var listeners = collider.GetComponentsInParent<MonoBehaviour>(true)
                    .Where(component => component != null && component.GetType().GetMethod("OnTriggerEnter2D", Methods) != null)
                    .ToArray();
                if (listeners.Length == 0) continue;
                string entry = $"{path}:{GetPath(collider.transform)} layer={LayerMask.LayerToName(collider.gameObject.layer)}({collider.gameObject.layer}) listeners={string.Join(",", listeners.Select(x => x.GetType().Name).Distinct())}";
                found.Add(entry);
                if (Physics2D.GetIgnoreLayerCollision(collider.gameObject.layer, playerLayer)) failures.Add(entry);
            }
        }

        static string GetPath(Transform transform)
        {
            var names = new Stack<string>();
            while (transform != null) { names.Push(transform.name); transform = transform.parent; }
            return string.Join("/", names);
        }
    }
}
