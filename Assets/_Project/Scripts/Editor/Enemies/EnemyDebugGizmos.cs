using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Enemies
{
    public static class EnemyDebugGizmos
    {
        const string SettingsPath = "Assets/_Project/Data/Enemies/EnemyDebugSettings.asset";

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        static void Draw(EnemyBrain brain, GizmoType gizmoType)
        {
            EnemyDebugSettings settings = AssetDatabase.LoadAssetAtPath<EnemyDebugSettings>(SettingsPath);
            if (settings == null) return;
            Vector3 position = brain.transform.position;
            if (settings.showPatrol)
            {
                Vector2 segment = brain.PatrolSegment;
                Vector3 left = new Vector3(segment.x, position.y, position.z);
                Vector3 right = new Vector3(segment.y, position.y, position.z);
                Handles.color = brain.IsPatrolSentinel ? Color.gray : Color.cyan;
                Handles.DrawLine(left, right, 3f);
                Handles.SphereHandleCap(0, left, Quaternion.identity, .12f, EventType.Repaint);
                Handles.SphereHandleCap(0, right, Quaternion.identity, .12f, EventType.Repaint);
            }
            if (settings.showProbes && brain.Definition != null)
            {
                Vector3 wallStart = position + Vector3.right * brain.DebugFacing * .5f;
                Handles.color = Color.yellow;
                Handles.DrawLine(wallStart, wallStart + Vector3.right * brain.DebugFacing * brain.Definition.patrolWallProbeDistance);
                Vector3 groundStart = position + Vector3.right * brain.DebugFacing * .6f + Vector3.down * .8f;
                Handles.DrawLine(groundStart, groundStart + Vector3.down * brain.Definition.patrolGroundProbeDistance);
            }
            if (settings.showPerception && brain.Definition != null)
            {
                Handles.color = new Color(1f, .8f, .1f, .65f);
                Handles.DrawWireDisc(position, Vector3.forward, brain.Definition.detectionRadius);
                Handles.color = new Color(.3f, .6f, 1f, .65f);
                Handles.DrawWireDisc(position, Vector3.forward, brain.Definition.rearDetectionRadius);
                Handles.color = brain.DebugSightBlocked ? Color.red : Color.green;
                Handles.DrawLine(brain.DebugSightOrigin, brain.DebugSightEnd);
                if (brain.DebugHasMemory) Handles.SphereHandleCap(0, brain.LastSeenPosition, Quaternion.identity, .16f, EventType.Repaint);
            }
            if (brain.CurrentState == EnemyState.Return)
            {
                Vector3 returnTarget = new Vector3(brain.ReturnTargetX, position.y, position.z);
                Handles.color = Color.magenta;
                Handles.DrawDottedLine(position, returnTarget, 3f);
                Handles.SphereHandleCap(0, returnTarget, Quaternion.identity, .16f, EventType.Repaint);
            }
            if (settings.showStateLabel)
                Handles.Label(position + Vector3.up * .8f, brain.CurrentState.ToString());
            Handles.color = Color.white;
        }
    }
}
