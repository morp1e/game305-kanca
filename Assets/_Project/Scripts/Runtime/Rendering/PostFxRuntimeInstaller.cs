using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.Rendering
{
    public static class PostFxRuntimeInstaller
    {
        const string ProfileResourcePath = "NecroswordPostFx";
        const string TuningResourcePath = "NecroswordPostFxTuning";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Camera camera = Camera.main;
            if (camera == null) return;

            VolumeProfile profile = Resources.Load<VolumeProfile>(ProfileResourcePath);
            PostFxTuning tuning = Resources.Load<PostFxTuning>(TuningResourcePath);
            if (profile == null || tuning == null) return;

            UniversalAdditionalCameraData cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null) cameraData = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;

            Volume volume = camera.GetComponent<Volume>();
            if (volume == null) volume = camera.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;

            PostFxPreferenceController controller = camera.GetComponent<PostFxPreferenceController>();
            if (controller == null) controller = camera.gameObject.AddComponent<PostFxPreferenceController>();
            controller.Configure(volume, tuning);
        }
    }
}
