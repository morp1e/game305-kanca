using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Game.Boss;
using Game.Atmosphere;
using Game.CameraRig;
using Game.Combat;
using Game.Core;
using Game.Dialogue;
using Game.Feedback;
using Game.Hook;
using Game.Input;
using Game.Player;
using Game.Visual;
using Game.VFX.Ambient;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Editor.QA
{
    /// <summary>GPU ile sahne önizlemelerini ve 4x PNG çıktılarını üretir.</summary>
    public static class QaCaptureRunner
    {
        public const int ReferenceWidth = 480;
        public const int ReferenceHeight = 270;
        public const int ScaleFactor = 4;
        const string HeavyBossPrefabPath = "Assets/_Project/Prefabs/Bosses/KalkanliAgir.prefab";
        const string SessionActiveKey = "Game.Editor.QA.Capture.Active";
        const string SessionShotsKey = "Game.Editor.QA.Capture.Shots";
        const string SessionOutputKey = "Game.Editor.QA.Capture.Output";
        const string SessionIndexKey = "Game.Editor.QA.Capture.Index";
        const string SessionFailureKey = "Game.Editor.QA.Capture.Failure";

        static int playStartFrame;
        static float playStartFixedTime;
        static int requiredFixedSteps;
        static int hookProbeStage;
        static float hookProbeStartedAt;
        static int lastHookProbeFrame = -1;
        static string hookProbeCsvPath;
        static StringBuilder hookProbeCsv;
        static GrappleHook hookProbeHook;
        static PlayerAnimDriver hookProbeDriver;
        static bool hookProbeComplete;
        static int hookSequenceCount;
        static int hookSequenceLastFrame;
        static int actionSequenceCount;
        static int actionSequenceLastFrame;
        static int actionCaptureFrame;
        static int actionStartFrame;
        static bool actionStarted;
        static PlayerMotor actionMotor;
        static int actionComboIndex;
        static int actionComboCount;
        static int actionExpectedStep;
        static float actionNextPressTime;
        static PlayerInputReader actionInput;

        [Serializable]
        public sealed class QaShot
        {
            public string id;
            public string scene;
            public float[] playerPos;
            public bool cameraFollowsPlayer;
            public int steps;
            public string notes;
            public string menuState;
            public bool hookPullSequence;
            public float[] hookAimPoint;
            [Tooltip("Kanca çekişinde kanca elden çıktıktan sonra art arda çekilecek kare sayısı; 0 kapalı.")]
            public int sequenceFrames;
            [Tooltip("Kare dizisi dosya önadı; boşsa shot id kullanılır.")]
            public string sequencePrefix;
            [Tooltip("Çekim için Screen Space Overlay kanvaslarını geçici olarak çekim kamerasına bağlar.")]
            public bool includeOverlayCanvases;
            public bool cameraSrgbComparison;
            public bool showSwordHitbox;
            public float swordHitboxLengthOverride;
            public bool useSwordPoseFrame;
            public int swordPoseFrame;
            public QaAction action;
        }

        [Serializable]
        public sealed class QaAction
        {
            public string type;
            public string direction;
            public string motion;
            public int comboIndex;
            public int profileIndex;
            public float[] target;
            public int framesAfter;
            public int delayFrames;
            public string cue;
            public string text;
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
                    var gameplayShots = new List<QaShot>();
                    foreach (var shot in shots)
                    {
                        if (!string.IsNullOrEmpty(shot.menuState)) CaptureMenuShot(shot, outputDirectory);
                        else gameplayShots.Add(shot);
                    }
                    if (gameplayShots.Count > 0) BeginPlayModeSession(gameplayShots.ToArray(), outputDirectory);
                    else EditorApplication.Exit(0);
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

                    playStartFrame = Time.frameCount;
                    playStartFixedTime = Time.fixedTime;
                    actionCaptureFrame = playStartFrame + 2;
                    actionSequenceCount = 0;
                    actionSequenceLastFrame = -1;
                    // Start() yayınları (can HUD'u gibi) ve Canvas layout ilk iki fizik adımında hazır olmayabilir.
                    requiredFixedSteps = shot.useSwordPoseFrame ? Mathf.Max(1, shot.steps) : Mathf.Max(8, shot.steps);

                    if (shot.hookPullSequence) StartHookPullProbe(shot, player);

                    actionMotor = player;
                    actionStarted = false;
                    if (HasAction(shot.action) && shot.action.delayFrames > 0)
                        actionStartFrame = Time.frameCount + shot.action.delayFrames;
                    else if (HasAction(shot.action))
                    {
                        StartAction(shot, player);
                        actionStarted = true;
                    }

                    CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
                    if (brain != null) brain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;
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
            try
            {
                if (Time.frameCount > playStartFrame + 900)
                    throw new TimeoutException("QA saldırı çekimi 15 saniyede tamamlanmadı.");
                QaShot[] shots = LoadSessionShots();
                QaShot shot = shots[SessionState.GetInt(SessionIndexKey, 0)];
                if (shot.hookPullSequence)
                {
                    AdvanceHookPullProbe(shot);
                    return;
                }

                AdvanceAction(shot);

                int elapsedSteps = Mathf.FloorToInt((Time.fixedTime - playStartFixedTime) / Mathf.Max(0.0001f, Time.fixedDeltaTime));
                if (elapsedSteps < requiredFixedSteps || Time.frameCount < Mathf.Max(playStartFrame + 2, actionCaptureFrame)) return;

                Camera camera = Camera.main;
                if (camera == null)
                    camera = UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
                if (camera == null || !camera.isActiveAndEnabled)
                    throw new InvalidOperationException("Play Mode sahnesinde etkin kamera bulunamadı: " + shot.scene);

                string outputDirectory = SessionState.GetString(SessionOutputKey, string.Empty);
                if (HasAction(shot.action) && shot.action.type == "swordAttack")
                {
                    SwordAttack sword = UnityEngine.Object.FindFirstObjectByType<SwordAttack>(FindObjectsInactive.Include);
                    PlayerAnimDriver driver = UnityEngine.Object.FindFirstObjectByType<PlayerAnimDriver>(FindObjectsInactive.Include);
                    Debug.Log("[QaCaptureRunner] Saldırı kanıtı: " + shot.id + " | step=" +
                        (sword != null ? (sword.CurrentStep + 1).ToString(CultureInfo.InvariantCulture) : "missing") +
                        " | swinging=" + (sword != null && sword.IsSwinging) +
                        " | slashFrame=" + (sword != null && sword.GetComponentInChildren<SwordVisual>(true) != null ? sword.GetComponentInChildren<SwordVisual>(true).CurrentSpriteFrame.ToString(CultureInfo.InvariantCulture) : "missing") +
                        " | clip=" + (driver != null ? driver.ActiveClipName : "missing") + ".");
                }
                if (!shot.hookPullSequence && shot.sequenceFrames > 0)
                {
                    if (Time.frameCount == actionSequenceLastFrame) return;
                    actionSequenceLastFrame = Time.frameCount;
                    string prefix = string.IsNullOrWhiteSpace(shot.sequencePrefix) ? shot.id : shot.sequencePrefix;
                    RenderPngPair(camera, Path.Combine(outputDirectory,
                        prefix + "_" + actionSequenceCount.ToString("00", CultureInfo.InvariantCulture)),
                        shot.includeOverlayCanvases, shot.cameraSrgbComparison);
                    actionSequenceCount++;
                    Debug.Log("[QaCaptureRunner] Play Mode ardışık karesi: " + shot.id + " | " +
                        actionSequenceCount.ToString(CultureInfo.InvariantCulture) + "/" + shot.sequenceFrames + ".");
                    if (actionSequenceCount < shot.sequenceFrames) return;
                }
                else
                {
                    if (shot.id == "font_boss_arena")
                    {
                        var bossPresentationCanvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                        foreach (var candidate in bossPresentationCanvas)
                            if (candidate.gameObject.name == "BossPresentationCanvas") candidate.enabled = false;
                    }
                    GameObject hitboxGizmo = null;
                    Material hitboxMaterial = null;
                    if (shot.showSwordHitbox)
                    {
                        SwordAttack sword = UnityEngine.Object.FindFirstObjectByType<SwordAttack>(FindObjectsInactive.Include);
                        if (sword == null || !sword.TryGetCurrentHitbox(out Vector2 start, out Vector2 tip, out float radius, true))
                            throw new InvalidOperationException("Kılıç vuruş karesinde etkin kapsül bulunamadı: " + shot.id);
                        if (shot.swordHitboxLengthOverride > 0f)
                            tip = start + (tip - start).normalized * shot.swordHitboxLengthOverride;
                        hitboxGizmo = CreateSwordHitboxGizmo(start, tip, radius, out hitboxMaterial);
                    }
                    try
                    {
                        RenderPngPair(camera, Path.Combine(outputDirectory, shot.id), shot.includeOverlayCanvases, shot.cameraSrgbComparison);
                    }
                    finally
                    {
                        if (hitboxGizmo != null) UnityEngine.Object.DestroyImmediate(hitboxGizmo);
                        if (hitboxMaterial != null) UnityEngine.Object.DestroyImmediate(hitboxMaterial);
                    }
                    Debug.Log("[QaCaptureRunner] Play Mode çekimi tamamlandı: " + shot.id + ".");
                }
                EditorApplication.update -= CaptureAfterPlaySteps;
                EditorApplication.ExitPlaymode();
            }
            catch (Exception exception)
            {
                FailPlayModeSession(exception);
            }
        }

        static void StartHookPullProbe(QaShot shot, PlayerMotor motor)
        {
            if (shot.hookAimPoint == null || shot.hookAimPoint.Length != 2)
                throw new FormatException("hookPullSequence için hookAimPoint iki değer içermeli: " + shot.id);

            GrappleHook hook = motor.GetComponent<GrappleHook>();
            PlayerInputReader input = motor.GetComponent<PlayerInputReader>();
            PlayerAnimDriver driver = motor.GetComponentInChildren<PlayerAnimDriver>(true);
            SpriteAnimPlayer animPlayer = motor.GetComponentInChildren<SpriteAnimPlayer>(true);
            PlayerArmRig armRig = motor.GetComponent<PlayerArmRig>();
            if (hook == null || input == null || driver == null)
                throw new InvalidOperationException("Kanca çekiş probe'u için GrappleHook, PlayerInputReader ve PlayerAnimDriver gerekli.");

            input.SetPointerWorldOverride(new Vector2(shot.hookAimPoint[0], shot.hookAimPoint[1]));
            // QA çekiminde oyuncuyu hedefe bakarken kaydırmadan başlat; kanca fiziği yine gerçek sahne collider'larıyla çalışır.
            motor.ExternalControl = true;
            motor.Velocity = Vector2.zero;
            string outputDirectory = SessionState.GetString(SessionOutputKey, string.Empty);
            hookProbeCsvPath = Path.Combine(outputDirectory, shot.id + ".csv");
            hookProbeCsv = new StringBuilder(4096);
            hookProbeCsv.AppendLine("time,frame,hook_state,player_x,player_y,velocity_x,velocity_y,grounded,external_control,clip,sprite,visual_z,scale_x,scale_y,pull_elapsed,pull_progress,camera_target_x,camera_target_y,chain_hand_x,chain_hand_y,chain_tip_x,chain_tip_y,hook_tip_x,hook_tip_y,chain_hook_gap");
            lastHookProbeFrame = -1;
            hookProbeStage = 0;
            hookProbeComplete = false;
            hookProbeHook = hook;
            hookProbeDriver = driver;
            hookProbeHook.StateChanged += OnHookProbeStateChanged;
            hookProbeHook.PullProgressChanged += OnHookProbePullProgressChanged;
            hookProbeDriver.VisualPoseUpdated += OnHookProbeVisualPoseUpdated;
            hookProbeStartedAt = Time.realtimeSinceStartup;
            hookSequenceCount = 0;
            hookSequenceLastFrame = -1;
            // Kare dizisinde her kare sabit 1/60 sn ilerler; batchmode'un düzensiz kare süresi hareketi bozmaz.
            if (shot.sequenceFrames > 0) Time.captureFramerate = 60;
            input.TriggerThrowForTest();
        }

        static void AdvanceHookPullProbe(QaShot shot)
        {
            if (hookProbeComplete)
            {
                UnsubscribeHookProbeEvents();
                SaveHookProbeCsv();
                EditorApplication.update -= CaptureAfterPlaySteps;
                EditorApplication.ExitPlaymode();
                return;
            }

            if (Time.realtimeSinceStartup - hookProbeStartedAt > 60f)
                throw new TimeoutException("Kanca çekiş probe'u beklenen aşamaları tamamlamadı.");

            PlayerMotor motor = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            GrappleHook hook = motor != null ? motor.GetComponent<GrappleHook>() : null;
            PlayerAnimDriver driver = motor != null ? motor.GetComponentInChildren<PlayerAnimDriver>(true) : null;
            if (hook == null || driver == null) throw new InvalidOperationException("Kanca probe'u sırasında oyuncu veya animasyon sürücüsü kayboldu.");
            SpriteAnimPlayer animPlayer = motor.GetComponentInChildren<SpriteAnimPlayer>(true);
            CaptureHookSequenceFrame(shot, hook, motor);
            if (hookProbeStage == 2 && hook.State == HookState.Reeling && hookSequenceCount >= 3)
                CaptureHookProbeFrame(2);
            if (hookProbeStage >= 4 && hook.State == HookState.InHand &&
                (shot.sequenceFrames <= 0 || hookSequenceCount >= Mathf.Min(8, shot.sequenceFrames)))
                hookProbeComplete = true;
            RecordHookProbeSample(hook, motor, driver);
        }

        static void OnHookProbeStateChanged(HookState state)
        {
            if (hookProbeStage == 0 && state == HookState.Thrown) CaptureHookProbeFrame(0);
            else if (hookProbeStage == 1 && (state == HookState.Stuck || state == HookState.Reeling)) CaptureHookProbeFrame(1);
            else if (hookProbeStage == 2 && (state == HookState.Pulling || state == HookState.Reeling)) CaptureHookProbeFrame(2);
            else if (hookProbeStage == 3 && state == HookState.Launch) CaptureHookProbeFrame(3);
            else if (hookProbeStage == 3 && state == HookState.InHand) CaptureHookProbeFrame(3);
        }

        static void OnHookProbePullProgressChanged(float progress)
        {
            if (hookProbeHook == null || hookProbeHook.State != HookState.Pulling) return;
            PlayerMotor motor = hookProbeHook.GetComponent<PlayerMotor>();
            if (motor != null) RecordHookProbeSample(hookProbeHook, motor, hookProbeDriver);
            if (hookProbeStage == 2 && progress >= 0.4f) CaptureHookProbeFrame(2);
        }

        static void OnHookProbeVisualPoseUpdated()
        {
            if (hookProbeHook == null || hookProbeDriver == null) return;
            PlayerMotor motor = hookProbeHook.GetComponent<PlayerMotor>();
            if (motor != null) RecordHookProbeSample(hookProbeHook, motor, hookProbeDriver);
        }

        static void CaptureHookProbeFrame(int stage)
        {
            if (stage != hookProbeStage || hookProbeComplete) return;
            try
            {
                PlayerMotor motor = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include);
                GrappleHook hook = motor != null ? motor.GetComponent<GrappleHook>() : null;
                PlayerAnimDriver driver = motor != null ? motor.GetComponentInChildren<PlayerAnimDriver>(true) : null;
                if (hook == null || driver == null) throw new InvalidOperationException("Kanca probe anında oyuncu veya animasyon sürücüsü kayboldu.");
                RecordHookProbeSample(hook, motor, driver);

                Camera camera = Camera.main;
                if (camera == null) camera = UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
                if (camera == null || !camera.isActiveAndEnabled)
                    throw new InvalidOperationException("Kanca probe'u sırasında etkin kamera bulunamadı.");

                GrappleChainVisual chain = motor.GetComponent<GrappleChainVisual>();
                if (chain != null) chain.RefreshNow();
                HookFeedback feedback = motor.GetComponentInChildren<HookFeedback>(true);
                if (feedback != null) feedback.RefreshNow();
                string[] stages = { "01_throw", "02_stuck", "03_pull_mid", "04_release" };
                string outputDirectory = SessionState.GetString(SessionOutputKey, string.Empty);
                string stem = Path.Combine(outputDirectory, "john_pull_" + stages[stage]);
                float previousScale = Time.timeScale;
                Time.timeScale = 0f;
                try { RenderPngPair(camera, stem); }
                finally { Time.timeScale = previousScale; }

                Debug.Log("[QaCaptureRunner] Kanca çekiş anı kaydedildi: " + stages[stage] +
                    " | state=" + hook.State + " | clip=" + driver.ActiveClipName + ".");
                hookProbeStage++;
            }
            catch (Exception exception)
            {
                FailPlayModeSession(exception);
            }
        }

        /// <summary>Kanca elden çıktıktan sonra her kareyi kaydeder; tek kare çekimin göremediği hareket kusurları için.</summary>
        static void CaptureHookSequenceFrame(QaShot shot, GrappleHook hook, PlayerMotor motor)
        {
            if (shot.sequenceFrames <= 0 || hookSequenceCount >= shot.sequenceFrames) return;
            if (hook.State == HookState.InHand && hookSequenceCount == 0) return;
            if (Time.frameCount == hookSequenceLastFrame) return;
            hookSequenceLastFrame = Time.frameCount;
            Camera camera = Camera.main;
            if (camera == null) camera = UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera == null || !camera.isActiveAndEnabled) return;
            GrappleChainVisual chain = motor.GetComponent<GrappleChainVisual>();
            if (chain != null) chain.RefreshNow();
            string outputDirectory = SessionState.GetString(SessionOutputKey, string.Empty);
            string prefix = string.IsNullOrEmpty(shot.sequencePrefix) ? shot.id : shot.sequencePrefix;
            string stem = Path.Combine(outputDirectory, prefix + "_" + hookSequenceCount.ToString("00", CultureInfo.InvariantCulture));
            RenderPngPair(camera, stem);
            Debug.Log("[QaCaptureRunner] Kanca kare dizisi " + hookSequenceCount + " | state=" + hook.State +
                " | progress=" + hook.PullProgress.ToString("0.00", CultureInfo.InvariantCulture) + ".");
            hookSequenceCount++;
        }

        static void UnsubscribeHookProbeEvents()
        {
            if (hookProbeHook == null) return;
            hookProbeHook.StateChanged -= OnHookProbeStateChanged;
            hookProbeHook.PullProgressChanged -= OnHookProbePullProgressChanged;
            if (hookProbeDriver != null) hookProbeDriver.VisualPoseUpdated -= OnHookProbeVisualPoseUpdated;
            hookProbeHook = null;
            hookProbeDriver = null;
        }

        static void RecordHookProbeSample(GrappleHook hook, PlayerMotor motor, PlayerAnimDriver driver)
        {
            if (hookProbeCsv == null || Time.frameCount == lastHookProbeFrame) return;
            lastHookProbeFrame = Time.frameCount;
            SpriteAnimPlayer animPlayer = motor.GetComponentInChildren<SpriteAnimPlayer>(true);
            PlayerArmRig armRig = motor.GetComponent<PlayerArmRig>();
            Camera camera = Camera.main;
            Vector2 playerPosition = motor.Position;
            Vector2 velocity = motor.Velocity;
            Vector2 cameraPosition = camera != null ? (Vector2)camera.transform.position : Vector2.zero;
            Vector2 handPosition = armRig != null && armRig.HookHandTip != null
                ? (Vector2)armRig.HookHandTip.position
                : playerPosition;
            Vector2 hookPosition = hook.HookVisual != null ? (Vector2)hook.HookVisual.position : playerPosition;
            Vector3 visualScale = driver.transform.localScale;

            hookProbeCsv.Append(F(Time.time)).Append(',')
                .Append(Time.frameCount).Append(',')
                .Append(hook.State).Append(',')
                .Append(F(playerPosition.x)).Append(',').Append(F(playerPosition.y)).Append(',')
                .Append(F(velocity.x)).Append(',').Append(F(velocity.y)).Append(',')
                .Append(motor.IsGrounded ? 1 : 0).Append(',')
                .Append(motor.ExternalControl ? 1 : 0).Append(',')
                .Append(driver.ActiveClipName ?? string.Empty).Append(',')
                .Append(animPlayer != null ? animPlayer.CurrentSpriteName ?? string.Empty : string.Empty).Append(',')
                .Append(F(driver.transform.localEulerAngles.z)).Append(',')
                .Append(F(visualScale.x)).Append(',').Append(F(visualScale.y)).Append(',')
                .Append(F(hook.PullElapsed)).Append(',').Append(F(hook.PullProgress)).Append(',')
                .Append(F(cameraPosition.x)).Append(',').Append(F(cameraPosition.y)).Append(',')
                .Append(F(handPosition.x)).Append(',').Append(F(handPosition.y)).Append(',')
                .Append(F(hookPosition.x)).Append(',').Append(F(hookPosition.y)).Append(',')
                .Append(F(hookPosition.x)).Append(',').Append(F(hookPosition.y)).Append(',')
                .Append("0\n");
        }

        static void SaveHookProbeCsv()
        {
            if (hookProbeCsv == null || string.IsNullOrEmpty(hookProbeCsvPath)) return;
            string directory = Path.GetDirectoryName(hookProbeCsvPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(hookProbeCsvPath, hookProbeCsv.ToString());
            hookProbeCsv = null;
            hookProbeCsvPath = null;
        }

        static string F(float value) => value.ToString("0.0000000", CultureInfo.InvariantCulture);

        static void FailPlayModeSession(Exception exception)
        {
            Debug.LogException(exception);
            SessionState.SetString(SessionFailureKey, exception.ToString());
            UnsubscribeHookProbeEvents();
            Time.timeScale = 1f;
            SaveHookProbeCsv();
            EditorApplication.update -= CaptureAfterPlaySteps;
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            else FinishPlayModeSession(1);
        }

        static void FinishPlayModeSession(int exitCode)
        {
            Time.captureFramerate = 0;
            EditorApplication.update -= CaptureAfterPlaySteps;
            SessionState.SetBool(SessionActiveKey, false);
            SessionState.EraseString(SessionShotsKey);
            SessionState.EraseString(SessionOutputKey);
            SessionState.EraseString(SessionFailureKey);
            UnsubscribeHookProbeEvents();
            Time.timeScale = 1f;
            hookProbeCsv = null;
            hookProbeCsvPath = null;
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
                if (shot.hookPullSequence && (shot.hookAimPoint == null || shot.hookAimPoint.Length != 2))
                    throw new FormatException("hookAimPoint iki değer içermeli: " + shot.id + ".");
                ValidateAction(shot);
            }

            return manifest.shots;
        }

        static void ValidateAction(QaShot shot)
        {
            QaAction action = shot.action;
            if (!HasAction(action)) return;
            if (action.framesAfter < 0) throw new FormatException("action.framesAfter negatif olamaz: " + shot.id + ".");
            if (action.type == "swordAttack")
            {
                if (action.direction != "left" && action.direction != "right" && action.direction != "upLeft")
                    throw new FormatException("swordAttack direction left, right veya upLeft olmalı: " + shot.id + ".");
                if (action.comboIndex < 1 || action.comboIndex > 3)
                    throw new FormatException("swordAttack comboIndex 1-3 aralığında olmalı: " + shot.id + ".");
                return;
            }
            if (action.type == "hookThrow")
            {
                if (action.target == null || action.target.Length != 2)
                    throw new FormatException("hookThrow target iki değer içermeli: " + shot.id + ".");
                return;
            }
            if (action.type == "hookAim")
            {
                if (action.target == null || action.target.Length != 2)
                    throw new FormatException("hookAim target iki değer içermeli: " + shot.id + ".");
                if (!string.IsNullOrEmpty(action.motion) && action.motion != "idle" && action.motion != "runLeft" &&
                    action.motion != "runRight" && action.motion != "jumpLeft" && action.motion != "jumpRight")
                    throw new FormatException("hookAim motion idle, runLeft, runRight, jumpLeft veya jumpRight olmalı: " + shot.id + ".");
                return;
            }
            if (action.type == "move")
            {
                if (action.direction != "left" && action.direction != "right")
                    throw new FormatException("move direction left veya right olmalı: " + shot.id + ".");
                return;
            }
            if (action.type == "jump") return;
            if (action.type == "wallSlide")
            {
                if (action.direction != "left" && action.direction != "right")
                    throw new FormatException("wallSlide direction left veya right olmalı: " + shot.id + ".");
                return;
            }
            if (action.type == "deathEvent") return;
            if (action.type == "lethalHit") return;
            if (action.type == "damageHit") return;
            if (action.type == "bossFightStart") return;
            if (action.type == "dialogueCue")
            {
                if (!Enum.TryParse(action.cue, true, out SwordCue _))
                    throw new FormatException("dialogueCue cue geçerli SwordCue adı olmalı: " + shot.id + ".");
                return;
            }
            if (action.type == "subtitleText")
            {
                if (string.IsNullOrWhiteSpace(action.text))
                    throw new FormatException("subtitleText metni boş olamaz: " + shot.id + ".");
                return;
            }
            if (action.type == "movementProfile")
            {
                if (action.profileIndex < 0 || action.profileIndex > 3)
                    throw new FormatException("movementProfile profileIndex 0-3 aralığında olmalı: " + shot.id + ".");
                return;
            }
            throw new FormatException("Bilinmeyen action.type: " + action.type + ".");
        }

        static bool HasAction(QaAction action) => action != null && !string.IsNullOrWhiteSpace(action.type);

        static void StartAction(QaShot shot, PlayerMotor motor)
        {
            QaAction action = shot.action;
            PlayerInputReader input = motor.GetComponent<PlayerInputReader>();
            if (input == null) throw new InvalidOperationException("Çekim eylemi için PlayerInputReader gerekli: " + shot.id + ".");
            actionInput = input;
            actionCaptureFrame = int.MaxValue;
            if (action.type == "hookThrow")
            {
                input.SetPointerWorldOverride(new Vector2(action.target[0], action.target[1]));
                input.TriggerThrowForTest();
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "hookAim")
            {
                input.SetPointerWorldOverride(new Vector2(action.target[0], action.target[1]));
                HookFeedback feedback = motor.GetComponentInChildren<HookFeedback>(true);
                if (feedback != null) { feedback.SetAimAlways(true); feedback.MarkPointerActivity(); feedback.RefreshNow(); }
                if (action.motion == "runLeft" || action.motion == "runRight" ||
                    action.motion == "jumpLeft" || action.motion == "jumpRight")
                {
                    motor.ExternalControl = false;
                    input.SetMoveXOverride(action.motion.EndsWith("Left", StringComparison.Ordinal) ? -1f : 1f);
                    if (action.motion.StartsWith("jump", StringComparison.Ordinal)) input.TriggerJumpForTest();
                }
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "move")
            {
                motor.ExternalControl = false;
                input.SetMoveXOverride(action.direction == "left" ? -1f : 1f);
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "jump")
            {
                motor.ExternalControl = false;
                input.TriggerJumpForTest();
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "wallSlide")
            {
                motor.ExternalControl = false;
                input.SetMoveXOverride(action.direction == "left" ? -1f : 1f);
                input.TriggerJumpForTest();
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "deathEvent")
            {
                var deathEvent = AssetDatabase.LoadAssetAtPath<GameEvent>("Assets/_Project/Data/Events/Event_PlayerDeath.asset");
                if (deathEvent == null) throw new InvalidOperationException("Player death GameEvent bulunamadı.");
                deathEvent.Raise();
                if (!string.IsNullOrEmpty(action.text)) ShowCaptureSubtitle(action.text, shot.id);
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "lethalHit")
            {
                PlayerHealth health = motor.GetComponent<PlayerHealth>();
                if (health == null) throw new InvalidOperationException("Sahnede PlayerHealth bulunamadı: " + shot.id + ".");
                health.TakeHit(new HitInfo(health.MaxHealth, Vector2.zero, 0f, motor.gameObject));
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "damageHit")
            {
                PlayerHealth health = motor.GetComponent<PlayerHealth>();
                if (health == null) throw new InvalidOperationException("Sahnede PlayerHealth bulunamadı: " + shot.id + ".");
                health.TakeHit(new HitInfo(1f, Vector2.left, 0f, motor.gameObject));
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "bossFightStart")
            {
                BossArena arena = UnityEngine.Object.FindFirstObjectByType<BossArena>(FindObjectsInactive.Include);
                if (arena == null) throw new InvalidOperationException("Sahnede BossArena bulunamadı: " + shot.id + ".");
                arena.StartFight();
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "dialogueCue")
            {
                if (!Enum.TryParse(action.cue, true, out SwordCue cue))
                    throw new FormatException("dialogueCue cue geçerli SwordCue adı olmalı: " + shot.id + ".");
                SwordVoice voice = motor.GetComponent<SwordVoice>();
                if (voice == null) throw new InvalidOperationException("Player prefabında SwordVoice bulunamadı.");
                voice.TriggerCue(cue);
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "subtitleText")
            {
                ShowCaptureSubtitle(action.text, shot.id);
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }
            if (action.type == "movementProfile")
            {
                MovementProfileSwitcher switcher = motor.GetComponent<MovementProfileSwitcher>();
                if (switcher == null) throw new InvalidOperationException("Player prefabında MovementProfileSwitcher bulunamadı.");
                switcher.SelectProfile(action.profileIndex);
                actionCaptureFrame = Time.frameCount + Mathf.Max(1, action.framesAfter);
                return;
            }

            Vector2 aim = action.direction == "left" ? Vector2.left
                : action.direction == "upLeft" ? new Vector2(-1f, 1f).normalized
                : Vector2.right;
            input.SetPointerWorldOverride(motor.Position + aim * 3f);
            actionComboCount = action.comboIndex;
            actionComboIndex = 1;
            actionExpectedStep = action.comboIndex - 1;
            actionNextPressTime = Time.time + 0.4f;
            // Saldırı çekiminde kare süresi sabit 1/60 sn: framesAfter batchmode hızından bağımsız aynı yay karesini verir.
            Time.captureFramerate = 60;
            input.TriggerAttackForTest();
        }

        static void ShowCaptureSubtitle(string text, string shotId)
        {
            var presenters = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < presenters.Length; i++)
            {
                if (!(presenters[i] is DialogueLinePresenter presenter)) continue;
                if (!presenter.ShowLine(text, int.MaxValue))
                    throw new InvalidOperationException("Altyazı sunucusu test metnini gösteremedi: " + shotId + ".");
                return;
            }
            throw new InvalidOperationException("Sahnede DialogueLinePresenter bulunamadı: " + shotId + ".");
        }

        static void AdvanceAction(QaShot shot)
        {
            if (HasAction(shot.action) && !actionStarted && actionMotor != null && Time.frameCount >= actionStartFrame)
            {
                StartAction(shot, actionMotor);
                actionStarted = true;
            }
            if (!HasAction(shot.action) || shot.action.type != "swordAttack" || actionInput == null) return;
            if (actionComboIndex < actionComboCount && Time.time >= actionNextPressTime)
            {
                actionInput.TriggerAttackForTest();
                actionComboIndex++;
                actionNextPressTime += 0.36f;
            }

            if (actionComboIndex == actionComboCount)
            {
                SwordAttack sword = actionInput.GetComponent<SwordAttack>();
                // Yay, hazırlık (windup) bitince başlar; çekim yayın ilk karesi ekrandayken alınır.
                SwordVisual slash = sword != null ? sword.GetComponentInChildren<SwordVisual>(true) : null;
                bool arcVisible = slash == null || slash.CurrentSpriteFrame >= 0 || !slash.UsesSpriteStep(actionExpectedStep);
                if (sword != null && sword.IsSwinging && sword.CurrentStep == actionExpectedStep &&
                    (shot.useSwordPoseFrame || arcVisible) && actionCaptureFrame == int.MaxValue)
                    actionCaptureFrame = Time.frameCount + (shot.useSwordPoseFrame
                        ? Mathf.Max(0, shot.swordPoseFrame) * 5
                        : Mathf.Max(0, shot.action.framesAfter));
            }
        }

        static void CaptureShot(QaShot shot, string outputDirectory)
        {
            Time.captureFramerate = 0;
            if (!string.IsNullOrEmpty(shot.menuState))
            {
                CaptureMenuShot(shot, outputDirectory);
                return;
            }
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
            }
            else
            {
                Vector3 focus = shot.cameraFollowsPlayer ? player.transform.position : new Vector3(shot.playerPos[0], shot.playerPos[1], 0f);
                camera.transform.position = new Vector3(focus.x, focus.y, camera.transform.position.z);
                float cameraSize = GetCameraSize(shot.notes);
                if (cameraSize > 0f) camera.orthographicSize = cameraSize;
            }

            ApplyParallaxLateUpdate();

            Physics2D.SyncTransforms();
            RenderPngPair(camera, Path.Combine(outputDirectory, shot.id), shot.includeOverlayCanvases);
            DisableParallaxCallbacks();
            if (staticAnchor != null) UnityEngine.Object.DestroyImmediate(staticAnchor);
            Debug.Log("[QaCaptureRunner] Tamamlandı: " + shot.id + ". Oyuncu davranışı editör önizlemesinde çalıştırılmadı.");
        }

        static void CaptureMenuShot(QaShot shot, string outputDirectory)
        {
            EditorSceneManager.OpenScene(ResolveScenePath(shot.scene), OpenSceneMode.Single);
            Camera camera = Camera.main ?? UnityEngine.Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera == null || !camera.isActiveAndEnabled)
                throw new InvalidOperationException("Menü çekiminde etkin kamera bulunamadı: " + shot.scene);
            if (shot.menuState != "title")
            {
                var pause = UnityEngine.Object.FindFirstObjectByType<Game.UI.PauseMenu>(FindObjectsInactive.Include);
                if (pause == null)
                {
                    var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/GameHud.prefab");
                    var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, SceneManager.GetActiveScene());
                    pause = hud.GetComponentInChildren<Game.UI.PauseMenu>(true);
                }
                if (pause == null) throw new InvalidOperationException("GameHud içinde PauseMenu bulunamadı.");
                var pauseRoot = pause.gameObject;
                var canvas = pause.GetComponentInParent<Canvas>();
                if (canvas != null)
                    foreach (string hidden in new[] { "PlayerHealth", "BossHealth", "NeroSubtitleBar" })
                    {
                        var element = canvas.transform.Find(hidden);
                        if (element != null) element.gameObject.SetActive(false);
                    }
                pauseRoot.SetActive(true);
                var pauseGroup = pauseRoot.GetComponent<CanvasGroup>();
                if (pauseGroup != null) pauseGroup.alpha = 1f;
                var dim = pauseRoot.transform.Find("DimOverlay"); if (dim != null) dim.gameObject.SetActive(true);
                var panel = pauseRoot.transform.Find("Panel"); if (panel != null) panel.gameObject.SetActive(true);
                if (shot.menuState == "settings")
                {
                    var settings = pauseRoot.GetComponentInChildren<Game.UI.SettingsMenu>(true);
                    if (settings == null) throw new InvalidOperationException("PauseMenu içinde SettingsMenu bulunamadı.");
                    settings.gameObject.SetActive(true);
                    var settingsPanel = settings.transform.Find("Panel"); if (settingsPanel != null) settingsPanel.gameObject.SetActive(true);
                    if (panel != null) panel.gameObject.SetActive(false);
                }
                else if (shot.menuState != "pause") throw new FormatException("Bilinmeyen menuState: " + shot.menuState);
            }
            Physics2D.SyncTransforms();
            RenderPngPair(camera, Path.Combine(outputDirectory, shot.id), true);
            Debug.Log("[QaCaptureRunner] Menü çekimi tamamlandı: " + shot.id + " (" + shot.menuState + ").");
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
            if (bosses.Length > 0) return;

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
            AtmosphereRegionBlend[] regions = UnityEngine.Object.FindObjectsByType<AtmosphereRegionBlend>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < regions.Length; i++) regions[i].RefreshForEditorCapture();
            AmbientVfxField[] ambient = UnityEngine.Object.FindObjectsByType<AmbientVfxField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < ambient.Length; i++) ambient[i].SimulateForEditorCapture(3f);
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

        sealed class OverlayCanvasState
        {
            public Canvas canvas;
            public RenderMode renderMode;
            public Camera worldCamera;
            public float planeDistance;
            public CanvasScaler.ScaleMode scaleMode;
            public float scaleFactor;
            public Vector2 rootSize;
            public Vector2 rootAnchorMin;
            public Vector2 rootAnchorMax;
            public Vector2 rootPivot;
            public Vector2 rootPosition;
        }

        static GameObject CreateSwordHitboxGizmo(Vector2 start, Vector2 tip, float radius, out Material material)
        {
            const int arcSegments = 10;
            var points = new Vector3[(arcSegments + 1) * 2];
            Vector2 direction = (tip - start).sqrMagnitude > 0.000001f ? (tip - start).normalized : Vector2.right;
            Vector2 perpendicular = new Vector2(-direction.y, direction.x);
            for (int i = 0; i <= arcSegments; i++)
            {
                float angle = (-90f + 180f * i / arcSegments) * Mathf.Deg2Rad;
                points[i] = tip + (direction * Mathf.Cos(angle) + perpendicular * Mathf.Sin(angle)) * radius;
                angle = (90f + 180f * i / arcSegments) * Mathf.Deg2Rad;
                points[arcSegments + 1 + i] = start + (direction * Mathf.Cos(angle) + perpendicular * Mathf.Sin(angle)) * radius;
            }

            GameObject go = new GameObject("QA Sword Hitbox Gizmo");
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.startWidth = line.endWidth = 0.06f;
            line.startColor = line.endColor = new Color(0.25f, 1f, 0.75f, 1f);
            line.sortingOrder = 100;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = shader != null ? new Material(shader) { name = "QA Sword Hitbox Gizmo" } : null;
            line.sharedMaterial = material;
            return go;
        }

        static void RenderPngPair(Camera camera, string fileStem, bool includeOverlayCanvases = false, bool cameraSrgbComparison = false)
        {
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            Rect previousRect = camera.rect;
            RenderTexture reference = CreateCaptureRenderTexture(ReferenceWidth, ReferenceHeight, "QA_Reference_480x270");
            reference.filterMode = FilterMode.Point;
            RenderTexture enlarged = CreateCaptureRenderTexture(ReferenceWidth * ScaleFactor, ReferenceHeight * ScaleFactor, "QA_Upscale_4x");
            enlarged.filterMode = FilterMode.Point;
            Texture2D referencePixels = null;
            Texture2D enlargedPixels = null;
            var overlayStates = new List<OverlayCanvasState>();
            try
            {
                reference.Create();
                enlarged.Create();
                camera.targetTexture = reference;
                Debug.Log($"[QaCaptureRunner] Kamera görüntü alanı: rect={camera.rect} pixelRect={camera.pixelRect} ekran={Screen.width}x{Screen.height}");
                // PixelPerfectCamera'nın Windowbox kırpması, batchmode ekranına (ör. 640x480) göre camera.rect'i daraltır.
                // Overlay kanvasları ScreenSpaceCamera'ya çevrilince bu daralmış alana oturup büyüyordu; çekim karesi tam alanı kullanır.
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                if (includeOverlayCanvases)
                {
                    var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                    float planeDistance = Mathf.Min(Mathf.Max(camera.nearClipPlane + 0.1f, 1f), camera.farClipPlane - 0.1f);
                    for (int i = 0; i < canvases.Length; i++)
                    {
                        Canvas canvas = canvases[i];
                        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                        overlayStates.Add(new OverlayCanvasState
                        {
                            canvas = canvas,
                            renderMode = canvas.renderMode,
                            worldCamera = canvas.worldCamera,
                            planeDistance = canvas.planeDistance
                        });
                        var canvasRect = canvas.transform as RectTransform;
                        if (canvasRect != null)
                        {
                            overlayStates[overlayStates.Count - 1].rootSize = canvasRect.sizeDelta;
                            overlayStates[overlayStates.Count - 1].rootAnchorMin = canvasRect.anchorMin;
                            overlayStates[overlayStates.Count - 1].rootAnchorMax = canvasRect.anchorMax;
                            overlayStates[overlayStates.Count - 1].rootPivot = canvasRect.pivot;
                            overlayStates[overlayStates.Count - 1].rootPosition = canvasRect.anchoredPosition;
                            canvasRect.anchorMin = canvasRect.anchorMax = canvasRect.pivot = new Vector2(0.5f, 0.5f);
                            canvasRect.sizeDelta = new Vector2(480f, 270f);
                            canvasRect.anchoredPosition = Vector2.zero;
                        }
                        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                        if (scaler != null)
                        {
                            overlayStates[overlayStates.Count - 1].scaleMode = scaler.uiScaleMode;
                            overlayStates[overlayStates.Count - 1].scaleFactor = scaler.scaleFactor;
                            // Overlay'i 480x270 sanal karede çiz, sonra kamera ile aynı nokta filtresinde büyüt.
                            scaler.referenceResolution = new Vector2(480f, 270f);
                            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                            scaler.scaleFactor = 1f;
                        }
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = camera;
                        canvas.planeDistance = planeDistance;
                    }
                    Canvas.ForceUpdateCanvases();
                    // Kanvas 480x270'e çekildikten sonra metin ağları yeniden üretilir (TextPixelSnap yeni ızgaraya oturur).
                    foreach (var label in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        label.ForceMeshUpdate();
                }
                camera.Render();

                if (cameraSrgbComparison)
                {
                    RenderTexture nativeSrgb = CreateCaptureRenderTexture(ReferenceWidth * ScaleFactor, ReferenceHeight * ScaleFactor,
                        "QA_Camera_sRGB_1920x1080");
                    nativeSrgb.filterMode = FilterMode.Point;
                    Texture2D nativePixels = null;
                    try
                    {
                        nativeSrgb.Create();
                        camera.targetTexture = nativeSrgb;
                        camera.Render();
                        nativePixels = ReadSrgbTexture(nativeSrgb, ReferenceWidth * ScaleFactor, ReferenceHeight * ScaleFactor);
                        File.WriteAllBytes(fileStem + "_camera-srgb.png", nativePixels.EncodeToPNG());
                    }
                    finally
                    {
                        camera.targetTexture = reference;
                        if (nativePixels != null) UnityEngine.Object.DestroyImmediate(nativePixels);
                        nativeSrgb.Release();
                        UnityEngine.Object.DestroyImmediate(nativeSrgb);
                    }
                    camera.Render();
                }

                if (includeOverlayCanvases)
                {
                    referencePixels = ReadTexture(reference, ReferenceWidth, ReferenceHeight);
                    File.WriteAllBytes(fileStem + ".png", referencePixels.EncodeToPNG());
                    Graphics.Blit(reference, enlarged);
                    enlargedPixels = ReadTexture(enlarged, ReferenceWidth * ScaleFactor, ReferenceHeight * ScaleFactor);
                    File.WriteAllBytes(fileStem + "_4x.png", enlargedPixels.EncodeToPNG());
                }
                else
                {
                    referencePixels = ReadTexture(reference, ReferenceWidth, ReferenceHeight);
                    File.WriteAllBytes(fileStem + ".png", referencePixels.EncodeToPNG());
                    Graphics.Blit(reference, enlarged);
                    enlargedPixels = ReadTexture(enlarged, ReferenceWidth * ScaleFactor, ReferenceHeight * ScaleFactor);
                    File.WriteAllBytes(fileStem + "_4x.png", enlargedPixels.EncodeToPNG());
                }
            }
            finally
            {
                for (int i = 0; i < overlayStates.Count; i++)
                {
                    var state = overlayStates[i];
                    if (state.canvas == null) continue;
                    state.canvas.renderMode = state.renderMode;
                    state.canvas.worldCamera = state.worldCamera;
                    state.canvas.planeDistance = state.planeDistance;
                    var canvasRect = state.canvas.transform as RectTransform;
                    if (canvasRect != null)
                    {
                        canvasRect.anchorMin = state.rootAnchorMin;
                        canvasRect.anchorMax = state.rootAnchorMax;
                        canvasRect.pivot = state.rootPivot;
                        canvasRect.anchoredPosition = state.rootPosition;
                        canvasRect.sizeDelta = state.rootSize;
                    }
                    CanvasScaler scaler = state.canvas.GetComponent<CanvasScaler>();
                    if (scaler != null)
                    {
                        scaler.uiScaleMode = state.scaleMode;
                        scaler.scaleFactor = state.scaleFactor;
                    }
                }
                if (overlayStates.Count > 0) Canvas.ForceUpdateCanvases();
                camera.targetTexture = previousTarget;
                camera.rect = previousRect;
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
            return ReadSrgbTexture(source, width, height);
        }

        static Texture2D ReadSrgbTexture(RenderTexture source, int width, int height)
        {
            RenderTexture.active = source;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
            texture.Apply(false, false);
            return texture;
        }


        public static RenderTexture CreateCaptureRenderTexture(int width, int height, string textureName)
        {
            return new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = textureName
            };
        }
    }
}
