using Game.Audio;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    public static class MusicFactory
    {
        const string Root = "Assets/_Project/Audio";
        const string Music = Root + "/Music";
        const string ResourcesFolder = Music + "/Resources/Music";
        const string PrefabPath = ResourcesFolder + "/MusicPlayer.prefab";

        [MenuItem("Tools/Necrosword/Content/Muzik ve Ambiyans Kur")]
        public static void BuildMusicRuntime()
        {
            EnsureFolder(ResourcesFolder);
            AudioClip church = LoadClip(Music + "/Church_Chapter.ogg");
            AudioClip boss = LoadClip(Music + "/Boss_HeavyDungeon.ogg");
            AudioClip ambience = LoadClip(Root + "/Ambience/Cathedral_PadsAndBells.ogg");
            MusicSettings settings = LoadOrCreateSettings();
            StringEvent bossStarted = AssetDatabase.LoadAssetAtPath<StringEvent>("Assets/_Project/Data/Events/Event_BossFightStarted.asset");
            GameEvent bossDefeated = AssetDatabase.LoadAssetAtPath<GameEvent>("Assets/_Project/Data/Events/Event_BossDefeated.asset");
            GameEvent playerRespawned = AssetDatabase.LoadAssetAtPath<GameEvent>("Assets/_Project/Data/Events/Event_PlayerRespawn.asset");
            if (bossStarted == null || bossDefeated == null || playerRespawned == null)
                throw new System.InvalidOperationException("Önce BossFactory olaylarını üretin, sonra müzik oynatıcısını kurun.");

            GameObject root = new GameObject("MusicPlayer");
            MusicPlayer player = root.AddComponent<MusicPlayer>();
            SerializedObject serialized = new SerializedObject(player);
            serialized.FindProperty("churchTrack").objectReferenceValue = church;
            serialized.FindProperty("bossTrack").objectReferenceValue = boss;
            serialized.FindProperty("ambienceTrack").objectReferenceValue = ambience;
            serialized.FindProperty("settings").objectReferenceValue = settings;
            serialized.FindProperty("bossStarted").objectReferenceValue = bossStarted;
            serialized.FindProperty("bossDefeated").objectReferenceValue = bossDefeated;
            serialized.FindProperty("playerRespawned").objectReferenceValue = playerRespawned;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Müzik oynatıcısı Resources/Music/MusicPlayer.prefab altında kuruldu.");
        }

        static AudioClip LoadClip(string path)
        {
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings sample = importer.defaultSampleSettings;
                sample.loadType = AudioClipLoadType.CompressedInMemory;
                sample.compressionFormat = AudioCompressionFormat.Vorbis;
                sample.quality = 0.7f;
                importer.defaultSampleSettings = sample;
                importer.SaveAndReimport();
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new System.InvalidOperationException("Ses dosyası bulunamadı: " + path);
            return clip;
        }

        static MusicSettings LoadOrCreateSettings()
        {
            const string path = Music + "/MusicSettings.asset";
            MusicSettings settings = AssetDatabase.LoadAssetAtPath<MusicSettings>(path);
            if (settings != null) return settings;
            settings = ScriptableObject.CreateInstance<MusicSettings>();
            AssetDatabase.CreateAsset(settings, path);
            return settings;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
