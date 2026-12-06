using System.IO;
using Game.Editor.Build;
using Game.Editor.Import;
using Game.Editor.Visual;
using Game.Player;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Visual
{
    public sealed class PlayerSocketBindingTests
    {
        static readonly string[] PrefabPaths =
        {
            "Assets/_Project/Prefabs/Player.prefab",
            "Assets/_Project/Prefabs/PlayerRig.prefab"
        };

        [TearDown]
        public void RestoreV2PrefabBindingsAfterLegacySocketTest()
        {
            JohnV2VisualSetFactory.AssignExisting();
            AssetDatabase.SaveAssets();
        }

        [Test]
        public void BindingRepairedPlayerAndPlayerRigSurvivesReloadAndIsIdempotent()
        {
            ContentPipeline.BindPlayerSockets();
            var firstPass = new string[PrefabPaths.Length];
            for (int i = 0; i < PrefabPaths.Length; i++)
                firstPass[i] = File.ReadAllText(PrefabPaths[i]);

            ContentPipeline.BindPlayerSockets();
            SpriteSocketSet set = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(SpriteSocketSetImporter.AssetPath);
            Assert.That(set, Is.Not.Null);
            Assert.That(set.Frames, Has.Length.EqualTo(41));

            for (int i = 0; i < PrefabPaths.Length; i++)
            {
                string path = PrefabPaths[i];
                Assert.That(File.ReadAllText(path), Is.EqualTo(firstPass[i]), path + " changed on second bind");
                GameObject prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    PlayerArmRig rig = prefab.GetComponentInChildren<PlayerArmRig>(true);
                    Assert.That(rig, Is.Not.Null, path);
                    PlayerAnimDriver driver = rig.GetComponentInChildren<PlayerAnimDriver>(true);
                    Assert.That(driver, Is.Not.Null, path);
                    Assert.That(rig.SocketSet, Is.EqualTo(set), path);
                    Transform shoulder = rig.transform.Find("AimShoulderSocket");
                    Assert.That(shoulder, Is.Not.Null, path);
                    Assert.That(rig.ShoulderAimSocket, Is.EqualTo(shoulder), path);
                    Assert.That(CountShoulders(rig.transform), Is.EqualTo(1), path);
                    Assert.That(new SerializedObject(driver).FindProperty("socketSet").objectReferenceValue,
                        Is.EqualTo(set), path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
        }

        static int CountShoulders(Transform player)
        {
            int count = 0;
            foreach (Transform child in player)
                if (child.name == "AimShoulderSocket") count++;
            return count;
        }
    }
}
