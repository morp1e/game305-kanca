using System.IO;
using Game.Audio;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Audio
{
    public static class SfxLibraryFactory
    {
        const string Root = "Assets/_Project/Audio/SFX";
        const string LibraryPath = "Assets/_Project/Resources/Audio/SfxLibrary.asset";

        [MenuItem("Tools/Necrosword/Content/Ses Kutuphanesini Kur")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources")) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources/Audio")) AssetDatabase.CreateFolder("Assets/_Project/Resources", "Audio");
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SfxLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            string[] folders = AssetDatabase.GetSubFolders(Root);
            var entries = new SfxLibrary.Entry[folders.Length];
            for (int i = 0; i < folders.Length; i++)
            {
                string name = Path.GetFileName(folders[i]);
                string[] guids = AssetDatabase.FindAssets(" t:AudioClip", new[] { folders[i] });
                var clips = new AudioClip[guids.Length];
                for (int c = 0; c < guids.Length; c++) clips[c] = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guids[c]));
                System.Array.Sort(clips, (a, b) => string.CompareOrdinal(a.name, b.name));
                var entry = new SfxLibrary.Entry
                {
                    eventName = name,
                    clips = clips,
                    volume = 0.75f,
                    pitchRandomness = 0.045f,
                    minimumInterval = name.StartsWith("footstep_") ? 0.22f : 0.04f,
                    gain = name == "brute_telegraph" ? 2.5f : 1f,
                    maximumDuration = name == "shockwave_rumble" ? 1.5f : 0f
                };
                entries[i] = entry;
                ConfigureImporters(folders[i]);
                if (clips.Length == 0) Debug.LogWarning("[SfxLibraryFactory] Olayda ses yok: " + name);
            }
            // Death reuses the hurt recordings, with a slower, less varied cue.
            var hurtEntry = System.Array.Find(entries, entry => entry.eventName == "player_hurt");
            if (hurtEntry != null)
            {
                System.Array.Resize(ref entries, entries.Length + 1);
                entries[entries.Length - 1] = new SfxLibrary.Entry
                {
                    eventName = "player_death",
                    clips = hurtEntry.clips,
                    volume = 0.75f,
                    pitchRandomness = 0.12f,
                    minimumInterval = 0.1f,
                    gain = 1f,
                    maximumDuration = 0f
                };
            }
            var serialized = new SerializedObject(library);
            var array = serialized.FindProperty("entries");
            array.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var row = array.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("eventName").stringValue = entries[i].eventName;
                row.FindPropertyRelative("clips").arraySize = entries[i].clips.Length;
                for (int c = 0; c < entries[i].clips.Length; c++) row.FindPropertyRelative("clips").GetArrayElementAtIndex(c).objectReferenceValue = entries[i].clips[c];
                row.FindPropertyRelative("volume").floatValue = entries[i].volume;
                row.FindPropertyRelative("pitchRandomness").floatValue = entries[i].pitchRandomness;
                row.FindPropertyRelative("minimumInterval").floatValue = entries[i].minimumInterval;
                row.FindPropertyRelative("gain").floatValue = entries[i].gain;
                row.FindPropertyRelative("maximumDuration").floatValue = entries[i].maximumDuration;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            library.WarnForMissingClips();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[SfxLibraryFactory] Ses kutuphanesi kuruldu: " + entries.Length + " olay.");
        }

        static void ConfigureImporters(string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets(" t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                var settings = importer.defaultSampleSettings;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                settings.loadType = clip != null && clip.length < 1.5f ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.75f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
        }
    }
}
