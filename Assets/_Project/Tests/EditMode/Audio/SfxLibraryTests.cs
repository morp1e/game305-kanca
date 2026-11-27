using Game.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Audio
{
    public class SfxLibraryTests
    {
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
