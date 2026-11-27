using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Boss;
using Game.CameraRig;
using Game.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.QA
{
    /// <summary>GPU ile sahne önizlemelerini ve 4x PNG çıktılarını üretir.</summary>
    public static class QaCaptureRunner
    {
        public const int ReferenceWidth = 480;
        public const int ReferenceHeight = 270;
        public const int ScaleFactor = 4;
        const string HeavyBossPrefabPath = "Assets/_Project/Prefabs/Boss/KalkanliAgir.prefab";
        const string SessionActiveKey = "Game.Editor.QA.Capture.Active";
        const string SessionShotsKey = "Game.Editor.QA.Capture.Shots";
        const string SessionOutputKey = "Game.Editor.QA.Capture.Output";
        const string SessionIndexKey = "Game.Editor.QA.Capture.Index";
        const string SessionFailureKey = "Game.Editor.QA.Capture.Failure";

        static int playStartFrame;
        static float playStartFixedTime;
        static int requiredFixedSteps;

        [Serializable]
        public sealed class QaShot
        {
            public string id;
            public string scene;
            public float[] playerPos;
            public bool cameraFollowsPlayer;
            public int steps;
            public string notes;
        }

        [Serializable]
        sealed class QaShotManifest
        {
            public QaShot[] shots;
        }

        [InitializeOnLoadMethod]
        static void RegisterPlayModeCallback()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Tools/QA/Çekim Listesini Çalıştır")]
        public static void CaptureFromCommandLine()
        {
            try
            {
                string[] arguments = Environment.GetCommandLineArgs();
                string manifestPath = GetArgument(arguments, "-qaShots");
                string outputDirectory = GetArgument(arguments, "-qaOut");
                if (string.IsNullOrWhiteSpace(manifestPath) || string.IsNullOrWhiteSpace(outputDirectory))
                    throw new ArgumentException("-qaShots ve -qaOut parametreleri gerekli.");

                manifestPath = Path.GetFullPath(manifestPath);
                outputDirectory = Path.GetFullPath(outputDirectory);
                Directory.CreateDirectory(outputDirectory);
                QaShot[] shots = ParseShotsJson(File.ReadAllText(manifestPath));
                Debug.Log("[QaCaptureRunner] Grafik aygıtı: " + SystemInfo.graphicsDeviceType + ". Çekim sayısı: " + shots.Length + ".");
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                    throw new InvalidOperationException("Unity grafik aygıtı açmadı; GPU ekran görüntüsü alınamıyor.");

                if (HasFlag(arguments, "-qaPlayMode"))
                {
                    BeginPlayModeSession(shots, outputDirectory);
                    return;
                }

                for (int i = 0; i < shots.Length; i++)
                    CaptureShot(shots[i], outputDirectory);

                Debug.Log("[QaCaptureRunner] Bütün çekimler tamamlandı: " + outputDirectory);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static void BeginPlayModeSession(QaShot[] shots, string outputDirectory)
        {
            SessionState.SetBool(SessionActiveKey, true);
            SessionState.SetString(SessionShotsKey, JsonUtility.ToJson(new QaShotManifest { shots = shots }));
            SessionState.SetString(SessionOutputKey, outputDirectory);
            SessionState.SetInt(SessionIndexKey, 0);
            SessionState.SetString(SessionFailureKey, string.Empty);
            StartPlayModeShot();
        }

        static void StartPlayModeShot()
        {
            QaShot[] shots = LoadSessionShots();
            int index = SessionState.GetInt(SessionIndexKey, 0);
            if (index >= shots.Length)
            {
                FinishPlayModeSession(0);
                return;
            }

            QaShot shot = shots[index];
            string scenePath = ResolveScenePath(shot.scene);
            Debug.Log("[QaCaptureRunner] Play Mode çekimi hazırlanıyor: " + shot.id + ".");
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            PlayerMotor player = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            if (player == null)
                throw new InvalidOperationException("Sahnede PlayerMotor bulunamadı: " + scenePath);

            PositionPlayer(player, shot.playerPos);
            HidePlayerVisualsIfRequested(player, shot.notes);
            StageHeavyBoss(shot, shot.playerPos);
            ConfigurePlayModeCamera(shot, player);
            EditorApplication.EnterPlaymode();
        }

        static void ConfigurePlayModeCamera(QaShot shot, PlayerMotor player)
        {
            Camera camera = Camera.main;
            if (camera == null)
                camera = UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera == null || !camera.isActiveAndEnabled)
                throw new InvalidOperationException("Sahnede etkin kamera bulunamadı: " + shot.scene);

            CinemachineCamera virtualCamera = FindVirtualCamera();
            if (virtualCamera == null)
            {
                Vector3 focus = shot.cameraFollowsPlayer ? player.transform.position : new Vector3(shot.playerPos[0], shot.playerPos[1], 0f);
                camera.transform.position = new Vector3(focus.x, focus.y, camera.transform.position.z);
                float directCameraSize = GetCameraSize(shot.notes);
                if (directCameraSize > 0f) camera.orthographicSize = directCameraSize;
                return;
            }

            if (shot.cameraFollowsPlayer)
            {
                virtualCamera.Follow = player.transform;
            }
            else
            {
                GameObject anchor = new GameObject("QA_StaticCameraAnchor");
                anchor.transform.position = new Vector3(shot.playerPos[0], shot.playerPos[1], 0f);
                virtualCamera.Follow = anchor.transform;
            }

            float cameraSize = GetCameraSize(shot.notes);
            if (cameraSize > 0f)
            {
                virtualCamera.Lens.OrthographicSize = cameraSize;
                camera.orthographicSize = cameraSize;
                if (IsCloseup(shot.notes)) DisablePixelPerfect(camera, virtualCamera);
            }
        }

        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(SessionActiveKey, false)) return;
            try
            {
                if (state == PlayModeStateChange.EnteredPlayMode)
                {
                    QaShot[] shots = LoadSessionShots();
                    QaShot shot = shots[SessionState.GetInt(SessionIndexKey, 0)];
                    PlayerMotor player = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include);
                    if (player == null)
                        throw new InvalidOperationException("Play Mode sahnesinde PlayerMotor bulunamadı: " + shot.scene);
                    PositionPlayer(player, shot.playerPos);
                    player.ExternalControl = true;
                    HidePlayerVisualsIfRequested(player, shot.notes);

                    CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
                    if (brain != null) brain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;
                    playStartFrame = Time.frameCount;
                    playStartFixedTime = Time.fixedTime;
                    requiredFixedSteps = Mathf.Max(2, shot.steps);
                    EditorApplication.update -= CaptureAfterPlaySteps;
                    EditorApplication.update += CaptureAfterPlaySteps;
                }
                else if (state == PlayModeStateChange.EnteredEditMode)
                {
                    EditorApplication.update -= CaptureAfterPlaySteps;
                    string failure = SessionState.GetString(SessionFailureKey, string.Empty);
                    if (!string.IsNullOrEmpty(failure))
                    {
                        Debug.LogError("[QaCaptureRunner] Play Mode çekimi başarısız: " + failure);
                        FinishPlayModeSession(1);
                        return;
                    }

                    int nextIndex = SessionState.GetInt(SessionIndexKey, 0) + 1;
                    SessionState.SetInt(SessionIndexKey, nextIndex);
                    if (nextIndex >= LoadSessionShots().Length)
                    {
                        FinishPlayModeSession(0);
                    }
                    else
                    {
                        EditorApplication.delayCall += StartPlayModeShot;
                    }
                }
            }
            catch (Exception exception)
            {
                FailPlayModeSession(exception);
            }
        }

        static void CaptureAfterPlaySteps()
        {
            if (!EditorApplication.isPlaying) return;
            int elapsedSteps = Mathf.FloorToInt((Time.fixedTime - playStartFixedTime) / Mathf.Max(0.0001f, Time.fixedDeltaTime));
            if (elapsedSteps < requiredFixedSteps || Time.frameCount < playStartFrame + 2) return;

            try
            {
                QaShot[] shots = LoadSessionShots();
                QaShot shot = shots[SessionState.GetInt(SessionIndexKey, 0)];
                Camera camera = Camera.main;
                if (camera == null)
                    camera = UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
                if (camera == null || !camera.isActiveAndEnabled)
                    throw new InvalidOperationException("Play Mode sahnesinde etkin kamera bulunamadı: " + shot.scene);

                string outputDirectory = SessionState.GetString(SessionOutputKey, string.Empty);
                RenderPngPair(camera, Path.Combine(outputDirectory, shot.id));
                Debug.Log("[QaCaptureRunner] Play Mode çekimi tamamlandı: " + shot.id + ".");
                EditorApplication.update -= CaptureAfterPlaySteps;
                EditorApplication.ExitPlaymode();
            }
            catch (Exception exception)
            {
                FailPlayModeSession(exception);
            }
        }

        static void FailPlayModeSession(Exception exception)
        {
            Debug.LogException(exception);
            SessionState.SetString(SessionFailureKey, exception.ToString());
            EditorApplication.update -= CaptureAfterPlaySteps;
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            else FinishPlayModeSession(1);
        }

        static void FinishPlayModeSession(int exitCode)
        {
            EditorApplication.update -= CaptureAfterPlaySteps;
            SessionState.SetBool(SessionActiveKey, false);
            SessionState.EraseString(SessionShotsKey);
            SessionState.EraseString(SessionOutputKey);
            SessionState.EraseString(SessionFailureKey);
            Debug.Log("[QaCaptureRunner] Play Mode çekim oturumu tamamlandı. Çıkış kodu: " + exitCode + ".");
            EditorApplication.Exit(exitCode);
        }

        static QaShot[] LoadSessionShots()
        {
            return ParseShotsJson(SessionState.GetString(SessionShotsKey, string.Empty));
        }

        public static QaShot[] ParseShotsJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new FormatException("Çekim JSON dosyası boş.");

            QaShotManifest manifest = JsonUtility.FromJson<QaShotManifest>(json);
            if (manifest == null || manifest.shots == null || manifest.shots.Length == 0)
                throw new FormatException("JSON içinde en az bir shots girdisi olmalı.");

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < manifest.shots.Length; i++)
            {
                QaShot shot = manifest.shots[i];
                if (shot == null || !IsSafeId(shot.id))
                    throw new FormatException("Çekim kimliği boş veya dosya adına uygun değil: sıra " + i + ".");
                if (!ids.Add(shot.id))
                    throw new FormatException("Çekim kimliği tekrarlanıyor: " + shot.id + ".");
                if (string.IsNullOrWhiteSpace(shot.scene))
                    throw new FormatException("Sahne yolu boş: " + shot.id + ".");
                if (shot.playerPos == null || shot.playerPos.Length != 2)
                    throw new FormatException("playerPos iki sayı içermeli: " + shot.id + ".");
                if (shot.steps < 0)
                    throw new FormatException("steps negatif olamaz: " + shot.id + ".");
            }

            return manifest.shots;
        }

        static void CaptureShot(QaShot shot, string outputDirectory)
        {
            string scenePath = ResolveScenePath(shot.scene);
            Debug.Log("[QaCaptureRunner] Başlıyor: " + shot.id + " | " + scenePath + " | not: " + shot.notes);
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            PlayerMotor player = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            if (player == null)
                throw new InvalidOperationException("Sahnede PlayerMotor bulunamadı: " + scenePath);

            PositionPlayer(player, shot.playerPos);
            HidePlayerVisualsIfRequested(player, shot.notes);
            StageHeavyBoss(shot, shot.playerPos);
            SimulateRequestedSteps(shot.steps);

            Camera camera = Camera.main;
            if (camera == null)
                camera = UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera == null || !camera.isActiveAndEnabled)
                throw new InvalidOperationException("Sahnede etkin kamera bulunamadı: " + scenePath);

            bool closeup = IsCloseup(shot.notes);
            CinemachineBrain brain = camera.GetComponent<CinemachineBrain>();
            CinemachineCamera virtualCamera = FindVirtualCamera();
            GameObject staticAnchor = null;
            if (brain != null && virtualCamera != null)
            {
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                if (shot.cameraFollowsPlayer)
                {
                    virtualCamera.Follow = player.transform;
                }
                else
                {
                    staticAnchor = new GameObject("QA_StaticCameraAnchor");
                    staticAnchor.transform.position = new Vector3(shot.playerPos[0], shot.playerPos[1], 0f);
                    virtualCamera.Follow = staticAnchor.transform;
                }

                float cameraSize = GetCameraSize(shot.notes);
                if (cameraSize > 0f)
                {
                    virtualCamera.Lens.OrthographicSize = cameraSize;
                    camera.orthographicSize = cameraSize;
                    if (closeup) DisablePixelPerfect(camera, virtualCamera);
                }

                EnableParallaxCallbacks();
                brain.ManualUpdate(Time.frameCount + 1, -1f);
                ApplyParallaxLateUpdate();
            }
            else
            {
                Vector3 focus = shot.cameraFollowsPlayer ? player.transform.position : new Vector3(shot.playerPos[0], shot.playerPos[1], 0f);
                camera.transform.position = new Vector3(focus.x, focus.y, camera.transform.position.z);
                float cameraSize = GetCameraSize(shot.notes);
                if (cameraSize > 0f) camera.orthographicSize = cameraSize;
            }

            Physics2D.SyncTransforms();
            RenderPngPair(camera, Path.Combine(outputDirectory, shot.id));
            DisableParallaxCallbacks();
            if (staticAnchor != null) UnityEngine.Object.DestroyImmediate(staticAnchor);
            Debug.Log("[QaCaptureRunner] Tamamlandı: " + shot.id + ". Oyuncu davranışı editör önizlemesinde çalıştırılmadı.");
        }

        static void PositionPlayer(PlayerMotor player, float[] position)
        {
            Vector3 target = new Vector3(position[0], position[1], player.transform.position.z);
            player.transform.position = target;
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = new Vector2(target.x, target.y);
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
        }

        static void SimulateRequestedSteps(int steps)
        {
            if (steps == 0) return;
            SimulationMode2D previousMode = Physics2D.simulationMode;
            try
            {
                Physics2D.simulationMode = SimulationMode2D.Script;
                for (int i = 0; i < steps; i++)
                    Physics2D.Simulate(Time.fixedDeltaTime);
            }
            finally
            {
                Physics2D.simulationMode = previousMode;
            }
        }

        static void StageHeavyBoss(QaShot shot, float[] playerPosition)
        {
            if (string.IsNullOrEmpty(shot.notes) || shot.notes.IndexOf("Kalkanlı Ağır", StringComparison.OrdinalIgnoreCase) < 0)
                return;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HeavyBossPrefabPath);
            if (prefab == null)
                throw new FileNotFoundException("Kalkanlı Ağır prefabı bulunamadı: " + HeavyBossPrefabPath);

            BossBrain[] bosses = UnityEngine.Object.FindObjectsByType<BossBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < bosses.Length; i++)
                if (bosses[i].name.IndexOf("KalkanliAgir", StringComparison.OrdinalIgnoreCase) >= 0)
                    return;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "QA_Preview_KalkanliAgir";
            instance.transform.position = new Vector3(playerPosition[0] + 6f, playerPosition[1], 0f);
            Debug.Log("[QaCaptureRunner] Kalkanlı Ağır yalnızca bu önizleme belleğine eklendi; sahne kaydedilmeyecek.");
        }

        static CinemachineCamera FindVirtualCamera()
        {
            CinemachineCamera[] cameras = UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
                if (cameras[i].isActiveAndEnabled) return cameras[i];
            return null;
        }

        static void DisablePixelPerfect(Camera camera, CinemachineCamera virtualCamera)
        {
            PixelPerfectCamera pixelPerfect = camera.GetComponent<PixelPerfectCamera>();
            if (pixelPerfect != null) pixelPerfect.enabled = false;
            CinemachinePixelPerfect virtualPixelPerfect = virtualCamera.GetComponent<CinemachinePixelPerfect>();
            if (virtualPixelPerfect != null) virtualPixelPerfect.enabled = false;
        }

        static void EnableParallaxCallbacks()
        {
            ParallaxLayer[] layers = UnityEngine.Object.FindObjectsByType<ParallaxLayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < layers.Length; i++) InvokeLifecycle(layers[i], "OnEnable");
        }

        static void ApplyParallaxLateUpdate()
        {
            ParallaxLayer[] layers = UnityEngine.Object.FindObjectsByType<ParallaxLayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < layers.Length; i++) InvokeLifecycle(layers[i], "LateUpdate");
        }

        static void DisableParallaxCallbacks()
        {
            ParallaxLayer[] layers = UnityEngine.Object.FindObjectsByType<ParallaxLayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < layers.Length; i++) InvokeLifecycle(layers[i], "OnDisable");
        }

        static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method != null) method.Invoke(target, null);
        }

        static string ResolveScenePath(string scene)
        {
            if (scene.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                if (File.Exists(scene)) return scene.Replace('\\', '/');
                string absolute = Path.GetFullPath(scene);
                if (File.Exists(absolute)) return absolute;
            }

            string[] matches = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(scene) + " t:Scene");
            for (int i = 0; i < matches.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(matches[i]);
                if (path == scene || Path.GetFileNameWithoutExtension(path) == scene)
                    return path;
            }

            throw new FileNotFoundException("Çekim sahnesi bulunamadı: " + scene);
        }

        static string GetArgument(string[] arguments, string key)
        {
            for (int i = 0; i + 1 < arguments.Length; i++)
                if (arguments[i] == key) return arguments[i + 1];
            return null;
        }

        static bool HasFlag(string[] arguments, string flag)
        {
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i] == flag) return true;
            return false;
        }

        static bool IsSafeId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            for (int i = 0; i < id.Length; i++)
            {
                char character = id[i];
                if (!(character >= 'a' && character <= 'z') && !(character >= 'A' && character <= 'Z')
                    && !(character >= '0' && character <= '9') && character != '_' && character != '-')
                    return false;
            }
            return true;
        }

        static bool IsCloseup(string notes)
        {
            return !string.IsNullOrEmpty(notes)
                && notes.IndexOf("yakın plan", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static float GetCameraSize(string notes)
        {
            if (string.IsNullOrEmpty(notes)) return 0f;
            if (notes.IndexOf("yakın plan", StringComparison.OrdinalIgnoreCase) >= 0) return 6.5f;
            if (notes.IndexOf("geniş genel görünüm", StringComparison.OrdinalIgnoreCase) >= 0) return 32f;
            return 0f;
        }

        static void HidePlayerVisualsIfRequested(PlayerMotor player, string notes)
        {
            if (string.IsNullOrEmpty(notes)
                || notes.IndexOf("oyuncuyu gizle", StringComparison.OrdinalIgnoreCase) < 0)
                return;

            SpriteRenderer[] renderers = player.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = false;
        }

        static void RenderPngPair(Camera camera, string fileStem)
        {
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture reference = new RenderTexture(ReferenceWidth, ReferenceHeight, 24, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point,
                name = "QA_Reference_480x270"
            };
            RenderTexture enlarged = new RenderTexture(ReferenceWidth * ScaleFactor, ReferenceHeight * ScaleFactor, 0, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point,
                name = "QA_Upscale_4x"
            };
            Texture2D referencePixels = null;
            Texture2D enlargedPixels = null;
            try
            {
                reference.Create();
                enlarged.Create();
                camera.targetTexture = reference;
                camera.Render();

                referencePixels = ReadTexture(reference, ReferenceWidth, ReferenceHeight);
                File.WriteAllBytes(fileStem + ".png", referencePixels.EncodeToPNG());

                Graphics.Blit(reference, enlarged);
                enlargedPixels = ReadTexture(enlarged, ReferenceWidth * ScaleFactor, ReferenceHeight * ScaleFactor);
                File.WriteAllBytes(fileStem + "_4x.png", enlargedPixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                if (referencePixels != null) UnityEngine.Object.DestroyImmediate(referencePixels);
                if (enlargedPixels != null) UnityEngine.Object.DestroyImmediate(enlargedPixels);
                reference.Release();
                enlarged.Release();
                UnityEngine.Object.DestroyImmediate(reference);
                UnityEngine.Object.DestroyImmediate(enlarged);
            }
        }

        static Texture2D ReadTexture(RenderTexture source, int width, int height)
        {
            RenderTexture.active = source;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
            texture.Apply(false, false);
            return texture;
        }
    }
}
