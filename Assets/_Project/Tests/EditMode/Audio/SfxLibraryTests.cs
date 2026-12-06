using Game.Audio;
using NUnit.Framework;
using System.IO;
using System.Text.RegularExpressions;
using Game.Editor.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Audio
{
    public class SfxLibraryTests
    {
        [Test]
        public void FactoryLibraryContainsEverySfxEventBridgeEvent()
        {
            SfxLibraryFactory.Build();
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>("Assets/_Project/Resources/Audio/SfxLibrary.asset");
            Assert.That(library, Is.Not.Null);

            string bridgePath = Path.Combine(Application.dataPath, "_Project/Scripts/Runtime/Audio/SfxEventBridge.cs");
            string source = File.ReadAllText(bridgePath);
            var calls = Regex.Matches(source, @"SfxPlayer\.Play\(([^;]+)\);");
            var eventNames = new System.Collections.Generic.HashSet<string>();
            foreach (Match call in calls)
            {
                foreach (Match literal in Regex.Matches(call.Groups[1].Value, "\\\"([a-z][a-z0-9_]*)\\\""))
                    eventNames.Add(literal.Groups[1].Value);
            }

            Assert.That(eventNames, Is.Not.Empty);
            foreach (string eventName in eventNames)
                Assert.That(library.Find(eventName), Is.Not.Null, "Missing SFX event: " + eventName);
        }

        [Test]
        public void MissingClipEmitsWarning()
        {
            var library = ScriptableObject.CreateInstance<SfxLibrary>();
            try
            {
                var serialized = new SerializedObject(library);
                var entries = serialized.FindProperty("entries");
                entries.arraySize = 1;
                entries.GetArrayElementAtIndex(0).FindPropertyRelative("eventName").stringValue = "missing_test";
                entries.GetArrayElementAtIndex(0).FindPropertyRelative("clips").arraySize = 0;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                LogAssert.Expect(LogType.Warning, "[SfxLibrary] Olayda ses yok: missing_test");
                library.WarnForMissingClips();
            }
            finally { Object.DestroyImmediate(library); }
        }
    }
}
