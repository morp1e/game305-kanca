using Game.Combat;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Combat
{
    [CustomEditor(typeof(AttackDefinition))]
    public sealed class AttackDefinitionEditor : UnityEditor.Editor
    {
        int frame;
        Transform previewCharacter;

        // ScriptableObject sahnede olmadigi icin OnSceneGUI cagrilmaz; Scene view'a elle baglanir.
        void OnEnable() { SceneView.duringSceneGui += DrawInScene; }
        void OnDisable() { SceneView.duringSceneGui -= DrawInScene; }
        void DrawInScene(SceneView view) { if (target != null) OnSceneGUI(); }

        public override void OnInspectorGUI()
        {
            var definition = (AttackDefinition)target;
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
            frame = EditorGUILayout.IntSlider("Active frame", frame, 0, Mathf.Max(0, definition.activeFrames - 1));
            previewCharacter = (Transform)EditorGUILayout.ObjectField("Preview character", previewCharacter, typeof(Transform), true);
            SceneView.RepaintAll();
            if (GUILayout.Button("Validate definition"))
            {
                if (definition.Validate(out string error)) Debug.Log("AttackDefinition is valid.", definition);
                else Debug.LogError(error, definition);
            }
            EditorGUILayout.HelpBox("Sahnedeki John'u (Player) Preview character alanina surukle. Scene view her hitbox'i onun uzerinde cizer; kaydirici ile kare sec. Kirmizi = secili aktif kare.", MessageType.Info);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }

        void OnSceneGUI()
        {
            var definition = (AttackDefinition)target;
            if (definition.hitboxes == null) return;
            Transform origin = previewCharacter != null ? previewCharacter : Selection.activeTransform;
            Vector3 position = origin != null ? origin.position : Vector3.zero;
            int facing = origin != null && origin.localScale.x < 0f ? -1 : 1;
            for (int i = 0; i < definition.hitboxes.Length; i++)
            {
                AttackFrameHitbox box = definition.hitboxes[i];
                Vector2 mirrored = AttackDefinition.MirrorOffset(box.offset, facing);
                Vector3 center = position + (Vector3)mirrored;
                Handles.color = box.activeFrame == frame ? new Color(1f, 0.1f, 0.1f, 0.9f) : new Color(1f, 0.35f, 0.2f, 0.2f);
                Handles.DrawWireCube(center, box.size);
            }
        }
    }
}
