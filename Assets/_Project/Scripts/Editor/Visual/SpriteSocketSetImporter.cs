using System;
using UnityEditor;
using UnityEngine;
using Game.Visual;
using Game.Player;

namespace Game.Editor.Visual
{
    public static class SpriteSocketSetImporter
    {
        public const string JsonPath = "Assets/_Project/Art/Characters/John/sockets.json";
        public const string AssetPath = "Assets/_Project/Data/Visual/JohnSpriteSockets.asset";
        const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";

        [Serializable] sealed class SocketFile { public SocketRecord[] frames; }
        [Serializable] sealed class SocketRecord
        {
            public int frame;
            public Vector2 shoulder;
            public Vector2 hook_hand;
            public Vector2 sword_grip;
        }

        [MenuItem("Tools/Necrosword/Content/John Soketlerini Aktar ve Prefaba Bağla")]
        public static void ImportAndAssignJohn()
        {
            ImportJsonToAsset();
            SpriteSocketSet set = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(AssetPath);
            GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                PlayerArmRig rig = prefab.GetComponent<PlayerArmRig>();
                PlayerAnimDriver driver = prefab.GetComponentInChildren<PlayerAnimDriver>(true);
                if (rig == null || driver == null) throw new InvalidOperationException("Player prefabında rig/anim driver yok.");
                Transform shoulder = prefab.transform.Find("AimShoulderSocket");
                if (shoulder == null)
                {
                    var socket = new GameObject("AimShoulderSocket");
                    shoulder = socket.transform;
                    shoulder.SetParent(prefab.transform, false);
                }
                SetObject(rig, "socketSet", set);
                SetObject(rig, "shoulderAimSocket", shoulder);
                SetObject(driver, "socketSet", set);
                PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("John SpriteSocketSet aktarıldı, gerçek asset kaydedildi ve Player prefabına bağlandı.");
        }

        public static SpriteSocketSet ImportJsonToAsset()
        {
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            if (json == null) throw new InvalidOperationException("John sockets.json bulunamadı: " + JsonPath);
            SocketFile parsed = JsonUtility.FromJson<SocketFile>(json.text);
            if (parsed == null || parsed.frames == null || parsed.frames.Length != 41)
                throw new InvalidOperationException("John için 41 kare soketi gerekli.");

            SpriteSocketSet set = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SpriteSocketSet>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }
            var serializedSet = new SerializedObject(set);
            SerializedProperty frames = serializedSet.FindProperty("frames");
            frames.arraySize = parsed.frames.Length;
            for (int i = 0; i < parsed.frames.Length; i++)
            {
                SocketRecord source = parsed.frames[i];
                SerializedProperty target = frames.GetArrayElementAtIndex(i);
                target.FindPropertyRelative("index").intValue = source.frame;
                target.FindPropertyRelative("shoulderPixel").vector2Value = source.shoulder;
                target.FindPropertyRelative("hookHandPixel").vector2Value = source.hook_hand;
                target.FindPropertyRelative("swordGripPixel").vector2Value = source.sword_grip;
            }
            serializedSet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) throw new InvalidOperationException(target.name + " alanı bulunamadı: " + propertyName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
