using Game.CameraRig;
using Game.Hook;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.CameraRig
{
    /// <summary>Takip hedefini mevcut Cinemachine rig'ine bağlar.</summary>
    public static class CameraRigFactory
    {
        const string TuningPath = "Assets/_Project/Data/Tuning/CameraTuning.asset";

        [MenuItem("Tools/Necrosword/Tuning/Kamera Rig Kur")]
        static void ConfigureSelectedPlayer()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null)
            {
                Debug.LogWarning("Kamera kurulumu için oyuncu objesini seçin.");
                return;
            }

            CameraTuning tuning = AssetDatabase.LoadAssetAtPath<CameraTuning>(TuningPath);
            ConfigureGeneratedCamera(selected.transform, Camera.main, tuning);
        }

        public static void ConfigureGeneratedCamera(Transform player, Camera outputCamera, CameraTuning tuning)
        {
            if (player == null) return;
            CinemachineCamera followCamera = FindFollowCamera(player);
            if (followCamera == null)
            {
                Debug.LogWarning("Oyuncuyu izleyen CinemachineCamera bulunamadı.", player);
                return;
            }

            CameraFollowTarget target = FindTarget(player);
            if (target == null)
            {
                var targetObject = new GameObject("CM_FollowTarget");
                Undo.RegisterCreatedObjectUndo(targetObject, "Kamera takip hedefi oluştur");
                target = Undo.AddComponent<CameraFollowTarget>(targetObject);
            }

            var body = player.GetComponent<Rigidbody2D>();
            var hook = player.GetComponent<GrappleHook>();
            Undo.RecordObject(target, "Kamera takip hedefini ayarla");
            target.Configure(player, body, hook, tuning);
            EditorUtility.SetDirty(target);
            Undo.RecordObject(followCamera, "Kamera takip hedefini bağla");
            followCamera.Follow = target.transform;
            EditorUtility.SetDirty(followCamera);
            if (outputCamera != null)
            {
                var brain = outputCamera.GetComponent<CinemachineBrain>();
                if (brain != null && tuning != null)
                {
                    Undo.RecordObject(brain, "Kamera geçiş süresini ayarla");
                    brain.DefaultBlend = new CinemachineBlendDefinition(
                        CinemachineBlendDefinition.Styles.EaseInOut, tuning.ArenaBlendDuration);
                    EditorUtility.SetDirty(brain);
                }
                EditorUtility.SetDirty(outputCamera);
            }
        }

        static CinemachineCamera FindFollowCamera(Transform player)
        {
            foreach (var camera in Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
                if (camera.Follow == player) return camera;
            return null;
        }

        static CameraFollowTarget FindTarget(Transform player)
        {
            foreach (var target in Object.FindObjectsByType<CameraFollowTarget>(FindObjectsSortMode.None))
                if (target.gameObject.scene == player.gameObject.scene) return target;
            return null;
        }
    }
}
