using System;
using System.IO;
using Game.Rendering;
using UnityEditor;
using UnityEngine;
using System.Collections;
using System.Reflection;

namespace Game.Editor.Rendering
{
    public static class PostFxFactory
    {
        const string DataDirectory = "Assets/_Project/Data/Rendering";
        const string ResourcesDirectory = DataDirectory + "/Resources";
        const string ProfilePath = ResourcesDirectory + "/NecroswordPostFx.asset";
        const string TuningPath = ResourcesDirectory + "/NecroswordPostFxTuning.asset";

        [MenuItem("Tools/Necrosword/Content/Post FX Profilini Kur")]
        public static void Build()
        {
            EnsureFolder(DataDirectory);
            EnsureFolder(ResourcesDirectory);
            PostFxTuning tuning = GetOrCreateTuning();
            ScriptableObject profile = GetOrCreateProfile();
            ConfigureProfile(profile, tuning);
            ConfigureCameraPrefabs(profile, tuning);
            EditorUtility.SetDirty(tuning);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PostFxFactory] Post FX tuning ve VolumeProfile kuruldu.");
        }

        static void ConfigureCameraPrefabs(ScriptableObject profile, PostFxTuning tuning)
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            int configured = 0;
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponentInChildren<Camera>(true) == null) continue;
                ConfigureCameraPrefab(path, profile, tuning);
                configured++;
            }
            if (configured == 0)
                Debug.Log("[PostFxFactory] Prefab klasöründe kamera bulunmadı; sahne kameraları runtime kurucusuyla bağlanacak.");
        }

        static void ConfigureCameraPrefab(string path, ScriptableObject profile, PostFxTuning tuning)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Camera camera = root.GetComponentInChildren<Camera>(true);
                if (camera == null) return;

                Type volumeType = ResolveType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
                Component volume = camera.GetComponent(volumeType);
                if (volume == null) volume = camera.gameObject.AddComponent(volumeType);
                SetProperty(volume, "isGlobal", true);
                SetProperty(volume, "priority", 10f);
                SetProperty(volume, "sharedProfile", profile);

                Type cameraDataType = ResolveType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
                Component cameraData = camera.GetComponent(cameraDataType);
                if (cameraData == null) cameraData = camera.gameObject.AddComponent(cameraDataType);
                SetProperty(cameraData, "renderPostProcessing", true);

                Type controllerType = ResolveType("Game.Rendering.PostFxPreferenceController, Game.Runtime");
                Component controller = camera.GetComponent(controllerType);
                if (controller == null) controller = camera.gameObject.AddComponent(controllerType);
                SerializedObject serializedController = new SerializedObject(controller);
                serializedController.FindProperty("volume").objectReferenceValue = volume;
                serializedController.FindProperty("tuning").objectReferenceValue = tuning;
                serializedController.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static PostFxTuning GetOrCreateTuning()
        {
            PostFxTuning tuning = AssetDatabase.LoadAssetAtPath<PostFxTuning>(TuningPath);
            if (tuning != null) return tuning;
            tuning = ScriptableObject.CreateInstance<PostFxTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            return tuning;
        }

        static ScriptableObject GetOrCreateProfile()
        {
            ScriptableObject profile = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ProfilePath);
            if (profile != null) return profile;
            Type profileType = ResolveType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
            profile = ScriptableObject.CreateInstance(profileType);
            profile.name = "NecroswordPostFx";
            AssetDatabase.CreateAsset(profile, ProfilePath);
            return profile;
        }

        static void ConfigureProfile(ScriptableObject profile, PostFxTuning tuning)
        {
            object bloom = GetOrAdd(profile, "Bloom");
            SetActive(bloom, true);
            SetParameter(bloom, "threshold", tuning.bloomThreshold);
            SetParameter(bloom, "intensity", tuning.bloomIntensity);
            SetParameter(bloom, "scatter", tuning.bloomScatter);
            SetParameter(bloom, "tint", tuning.bloomTint);

            object vignette = GetOrAdd(profile, "Vignette");
            SetActive(vignette, true);
            SetParameter(vignette, "intensity", tuning.vignetteIntensity);
            SetParameter(vignette, "smoothness", tuning.vignetteSmoothness);
            SetParameter(vignette, "rounded", false);

            object color = GetOrAdd(profile, "ColorAdjustments");
            SetActive(color, true);
            SetParameter(color, "contrast", tuning.contrast);
            SetParameter(color, "saturation", tuning.saturation);
            SetParameter(color, "colorFilter", tuning.colorFilter);

            object lgg = GetOrAdd(profile, "LiftGammaGain");
            SetActive(lgg, true);
            SetParameter(lgg, "lift", tuning.lift);
            SetParameter(lgg, "gamma", tuning.gamma);
            SetParameter(lgg, "gain", tuning.gain);

            object grain = GetOrAdd(profile, "FilmGrain");
            SetActive(grain, true);
            SetParameter(grain, "intensity", tuning.filmGrainIntensity);

            object aberration = GetOrAdd(profile, "ChromaticAberration");
            SetActive(aberration, false);
            SetParameter(aberration, "intensity", 0f);
        }

        static object GetOrAdd(ScriptableObject profile, string shortTypeName)
        {
            Type componentType = ResolveType("UnityEngine.Rendering.Universal." + shortTypeName + ", Unity.RenderPipelines.Universal.Runtime");
            FieldInfo componentsField = profile.GetType().GetField("components", BindingFlags.Instance | BindingFlags.Public);
            IList components = (IList)componentsField.GetValue(profile);
            for (int i = components.Count - 1; i >= 0; i--)
                if (components[i] == null) components.RemoveAt(i);
            foreach (object component in components)
                if (component != null && componentType.IsInstanceOfType(component)) return component;

            MethodInfo addMethod = profile.GetType().GetMethod("Add", new[] { typeof(Type), typeof(bool) });
            object created = addMethod.Invoke(profile, new object[] { componentType, true });
            AssetDatabase.AddObjectToAsset((UnityEngine.Object)created, profile);
            return created;
        }

        static void SetActive(object component, bool value)
        {
            FieldInfo active = component.GetType().GetField("active", BindingFlags.Instance | BindingFlags.Public);
            active.SetValue(component, value);
        }

        static void SetProperty(object target, string name, object value)
        {
            PropertyInfo property = target.GetType().GetProperty(name);
            property.SetValue(target, value);
        }

        static void SetParameter(object component, string name, object value)
        {
            FieldInfo field = component.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public);
            object parameter = field.GetValue(component);
            Type parameterType = parameter.GetType();
            PropertyInfo overrideState = parameterType.GetProperty("overrideState");
            if (overrideState != null) overrideState.SetValue(parameter, true);
            PropertyInfo valueProperty = parameterType.GetProperty("value");
            if (value is Color color && valueProperty.PropertyType == typeof(Vector4))
                value = new Vector4(color.r, color.g, color.b, color.a);
            valueProperty.SetValue(parameter, value);
        }

        static System.Type ResolveType(string name)
        {
            Type type = Type.GetType(name);
            if (type == null) throw new System.InvalidOperationException("URP post FX türü bulunamadı: " + name);
            return type;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
