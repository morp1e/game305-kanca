using Game.Combat;
using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Combat
{
    [CustomEditor(typeof(AttackDefinition))]
    public sealed class AttackDefinitionEditor : UnityEditor.Editor
    {
        Transform previewCharacter;
        void OnEnable() { SceneView.duringSceneGui += DrawInScene; }
        void OnDisable() { SceneView.duringSceneGui -= DrawInScene; }
        void DrawInScene(SceneView view) { if (target != null) OnSceneGUI(); }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var definition = (AttackDefinition)target;
            EditorGUILayout.LabelField("Timing", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Total / startup / active / recovery (ms)",
                $"{definition.TotalDurationMs} / {definition.StartupDurationMs} / {definition.ActiveDurationMs} / {definition.RecoveryDurationMs}");
            EditorGUILayout.PropertyField(serializedObject.FindProperty("frameDurationsMs"), new GUIContent("Frame durations (ms)"), true);
            SerializedProperty hitFrame = serializedObject.FindProperty("hitFrame");
            hitFrame.intValue = Mathf.Max(1, EditorGUILayout.IntField("HIT frame", hitFrame.intValue + 1)) - 1;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Aim and hitbox", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("pivotOffset"), new GUIContent("Pivot offset"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("aimRadius"), new GUIContent("Aim radius"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("hitboxSize"), new GUIContent("Size"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("aimConeDegrees"), new GUIContent("Aim cone (half-angle)"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("aimCenterAngleDegrees"), new GUIContent("Aim center angle"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("clipKey"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("visualArcDegrees"));
            previewCharacter = (Transform)EditorGUILayout.ObjectField("Preview character", previewCharacter, typeof(Transform), true);
            EditorGUILayout.HelpBox("Scene view kırmızı koni sınırlarını ve merkez/iki kenar kutusunu gösterir. Play mode'da yalnız aktif kutu kırmızıdır.", MessageType.Info);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Impact and cancel", EditorStyles.boldLabel);
            foreach (string field in new[] { "damage", "knockback", "hitstopFrames", "stun", "placeholderArt", "sourceNote" })
                EditorGUILayout.PropertyField(serializedObject.FindProperty(field), true);
            if (GUILayout.Button("Validate definition"))
            {
                if (definition.Validate(out string error)) Debug.Log("AttackDefinition is valid.", definition);
                else Debug.LogError(error, definition);
            }
            serializedObject.ApplyModifiedProperties();
            SceneView.RepaintAll();
        }

        void OnSceneGUI()
        {
            var definition = (AttackDefinition)target;
            Transform origin = previewCharacter != null ? previewCharacter : Selection.activeTransform;
            Vector3 position = origin != null ? origin.position : Vector3.zero;
            PlayerArmRig rig = origin != null ? origin.GetComponentInParent<PlayerArmRig>() : null;
            int facing = rig != null ? rig.Facing : origin != null && origin.localScale.x < 0f ? -1 : 1;
            Vector2 pivot = (Vector2)position + AttackDefinition.MirrorOffset(definition.pivotOffset, facing);
            float centerAngle = definition.aimCenterAngleDegrees;
            if (Mathf.Abs(centerAngle) <= 0.001f && facing < 0) centerAngle = 180f;
            float cone = Mathf.Clamp(definition.aimConeDegrees, 0f, 90f);
            float rayLength = definition.aimRadius + definition.hitboxSize.magnitude * 0.5f;
            Handles.color = new Color(1f, 0.1f, 0.1f, 0.9f);
            Handles.DrawLine(pivot, pivot + Direction(centerAngle - cone) * rayLength);
            Handles.DrawLine(pivot, pivot + Direction(centerAngle + cone) * rayLength);
            DrawBox(pivot, definition, centerAngle - cone);
            DrawBox(pivot, definition, centerAngle);
            DrawBox(pivot, definition, centerAngle + cone);
        }

        static Vector2 Direction(float angle)
        {
            float radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        static void DrawBox(Vector2 pivot, AttackDefinition definition, float angle)
        {
            Vector2 center = pivot + Direction(angle) * definition.aimRadius;
            Matrix4x4 old = Handles.matrix;
            Handles.matrix = Matrix4x4.TRS(center, Quaternion.Euler(0f, 0f, angle), Vector3.one);
            Handles.DrawWireCube(Vector3.zero, definition.hitboxSize);
            Handles.matrix = old;
        }
    }
}
