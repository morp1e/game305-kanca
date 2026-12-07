using System.IO;
using Game.Boss;
using Game.Boss.Presentation;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.Boss
{
    /// <summary>Kalkanlı Ağır arena prefabına sunum olaylarını ve bileşenini bağlar.</summary>
    public static class BossPresentationFactory
    {
        const string EventPath = "Assets/_Project/Data/Events";
        const string ArenaPath = "Assets/_Project/Prefabs/Bosses/BossArena_ShieldedHeavy.prefab";

        [MenuItem("Tools/Necrosword/Content/Boss Sunumunu Kur")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(EventPath);
            GameEvent phaseRoar = GetOrCreate<GameEvent>(EventPath + "/Event_BossPhaseRoar.asset");
            FloatEvent trauma = AssetDatabase.LoadAssetAtPath<FloatEvent>(EventPath + "/Event_CameraTrauma.asset");
            if (trauma == null) trauma = GetOrCreate<FloatEvent>(EventPath + "/Event_CameraTrauma.asset");

            if (!File.Exists(ArenaPath))
            {
                Debug.LogError("Önce Tools/Necrosword/Content/Shielded Heavy'i Kur çalıştırılmalı.");
                return;
            }

            GameObject arena = PrefabUtility.LoadPrefabContents(ArenaPath);
            try
            {
                BossArena arenaController = arena.GetComponent<BossArena>();
                BossBrain boss = arena.GetComponentInChildren<BossBrain>(true);
                Unity.Cinemachine.CinemachineCamera camera = arena.GetComponentInChildren<Unity.Cinemachine.CinemachineCamera>(true);
                if (arenaController == null || boss == null)
                {
                    Debug.LogError("Kalkanlı Ağır arena prefabında BossArena veya BossBrain yok.");
                    return;
                }

                BossPresentation presentation = arena.GetComponent<BossPresentation>();
                if (presentation == null) presentation = arena.AddComponent<BossPresentation>();
                var arenaData = new SerializedObject(arenaController);
                var data = new SerializedObject(presentation);
                Copy(arenaData, data, "fightStarted");
                Copy(arenaData, data, "bossHealth");
                Copy(arenaData, data, "bossDefeated");
                Copy(arenaData, data, "playerRespawn");
                data.FindProperty("boss").objectReferenceValue = boss;
                data.FindProperty("definition").objectReferenceValue = boss.Definition;
                data.FindProperty("arenaCamera").objectReferenceValue = camera;
                data.FindProperty("phaseRoar").objectReferenceValue = phaseRoar;
                data.FindProperty("trauma").objectReferenceValue = trauma;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(presentation);
                PrefabUtility.SaveAsPrefabAsset(arena, ArenaPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(arena); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void Copy(SerializedObject from, SerializedObject to, string propertyName)
        {
            to.FindProperty(propertyName).objectReferenceValue = from.FindProperty(propertyName).objectReferenceValue;
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
