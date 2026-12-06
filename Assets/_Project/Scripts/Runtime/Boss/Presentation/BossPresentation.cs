using System;
using System.Collections;
using TMPro;
using Game.Audio;
using Game.CameraRig;
using Game.Core;
using Game.Level;
using Game.Player;
using Game.Visual;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Game.Boss.Presentation
{
    /// <summary>Kalkanlı Ağır'ın girişini, evre vurgusunu ve yenilgi kartını sunar.</summary>
    public sealed class BossPresentation : MonoBehaviour
    {
        [SerializeField] BossBrain boss;
        [SerializeField] BossDefinition definition;
        [SerializeField] Transform player;
        [SerializeField] CinemachineCamera arenaCamera;
        [SerializeField] StringEvent fightStarted;
        [SerializeField] HealthEvent bossHealth;
        [SerializeField] GameEvent bossDefeated;
        [SerializeField] GameEvent playerRespawn;
        [SerializeField] GameEvent phaseRoar;
        [SerializeField] FloatEvent trauma;
        [SerializeField] float introDuration = 1.7f;
        [SerializeField] float phaseFlashDuration = 0.22f;
        [SerializeField] float outroDuration = 1.5f;

        Canvas canvas;
        TextMeshProUGUI title;
        TextMeshProUGUI subtitle;
        Image flash;
        Camera mainCamera;
        PlayerMotor playerMotor;
        RespawnController respawn;
        Vector3 cameraPosition;
        float cameraZoom;
        float previousTimeScale = 1f;
        float previousHealth = float.PositiveInfinity;
        bool controlWasExternal;
        bool changedTimeScale;
        bool reducedEffects;
        bool presentationActive;
        bool outroActive;

        void Awake()
        {
            if (boss == null) boss = GetComponentInChildren<BossBrain>(true);
            if (definition == null && boss != null) definition = boss.Definition;
            if (arenaCamera == null) arenaCamera = GetComponentInChildren<CinemachineCamera>(true);
            mainCamera = Camera.main;
            if (player != null)
            {
                playerMotor = player.GetComponent<PlayerMotor>();
                respawn = player.GetComponent<RespawnController>();
            }
            if (arenaCamera != null)
            {
                cameraPosition = arenaCamera.transform.position;
                cameraZoom = arenaCamera.Lens.OrthographicSize;
            }
            reducedEffects = PlayerPrefs.GetInt("fx.reduced", 0) != 0;
            CreateOverlay();
        }

        void OnEnable()
        {
            fightStarted?.Register(OnFightStarted);
            bossHealth?.Register(OnBossHealth);
            bossDefeated?.Register(OnBossDefeated);
            playerRespawn?.Register(OnPlayerRespawn);
        }

        void OnDisable()
        {
            fightStarted?.Unregister(OnFightStarted);
            bossHealth?.Unregister(OnBossHealth);
            bossDefeated?.Unregister(OnBossDefeated);
            playerRespawn?.Unregister(OnPlayerRespawn);
            RestoreControl();
            RestoreTimeScale();
        }

        void OnFightStarted(string displayName)
        {
            if (BossPresentationMath.ShouldSkipForQualityAssurance(Application.isBatchMode,
                    PlayerPrefs.GetInt("story.introSeen", 0) != 0, Environment.GetCommandLineArgs())) return;
            if (presentationActive) return;
            if (player == null)
            {
                playerMotor = FindAnyObjectByType<PlayerMotor>();
                player = playerMotor != null ? playerMotor.transform : null;
                respawn = player != null ? player.GetComponent<RespawnController>() : null;
            }
            presentationActive = true;
            StartCoroutine(PlayIntro());
        }

        void OnBossHealth(float current, float maximum)
        {
            if (definition == null || definition.phases == null || definition.phases.Length < 2) return;
            float threshold = definition.phases[1].enterAtHealth;
            if (BossPresentationMath.CrossedPhaseThreshold(previousHealth, current, threshold))
                StartCoroutine(PlayPhaseTransition());
            previousHealth = current;
        }

        void OnBossDefeated()
        {
            if (outroActive) return;
            outroActive = true;
            StopAllCoroutines();
            RestoreControl();
            StartCoroutine(PlayOutro());
        }

        void OnPlayerRespawn()
        {
            StopAllCoroutines();
            presentationActive = false;
            outroActive = false;
            previousHealth = float.PositiveInfinity;
            RestoreControl();
            RestoreTimeScale();
            SetCard(false);
            SetFlash(Color.clear);
        }

        IEnumerator PlayIntro()
        {
            if (playerMotor != null)
            {
                controlWasExternal = playerMotor.ExternalControl;
                playerMotor.ExternalControl = true;
            }
            SetCard(true, "KALKANLI AĞIR", "Kilisenin Muhafızı");
            if (arenaCamera != null)
            {
                Vector3 bossPosition = boss != null ? boss.transform.position : transform.position;
                Vector3 target = new Vector3(bossPosition.x, bossPosition.y + 1.5f, cameraPosition.z);
                float zoom = cameraZoom * (reducedEffects ? 1f : 0.88f);
                yield return CameraMove(target, zoom, introDuration * 0.45f);
            }
            float remaining = introDuration * 0.3f;
            while (remaining > 0f)
            {
                if (WasSkipped()) break;
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }
            if (boss != null)
            {
                boss.GetComponentInChildren<BossAnimator>()?.PlayState(BossState.Active);
                boss.GetComponentInChildren<SpriteAnimPlayer>()?.Play("slam_impact");
            }
            SfxPlayer.Play("boss_slam");
            trauma?.Raise(reducedEffects ? 0f : 0.65f);
            float slamHold = introDuration * 0.15f;
            while (slamHold > 0f && !WasSkipped()) { slamHold -= Time.unscaledDeltaTime; yield return null; }
            SetCard(false);
            if (arenaCamera != null) yield return CameraMove(cameraPosition, cameraZoom, introDuration * 0.2f);
            RestoreControl();
            presentationActive = false;
        }

        IEnumerator PlayPhaseTransition()
        {
            if (!reducedEffects)
            {
                SetFlash(new Color(0.78f, 0.04f, 0.04f, 0.4f));
                phaseRoar?.Raise();
                yield return WaitRealtime(phaseFlashDuration);
                SetFlash(Color.clear);
            }
            else
            {
                phaseRoar?.Raise();
            }
        }

        IEnumerator PlayOutro()
        {
            SetCard(true, "MUHAFIZ DÜŞTÜ", string.Empty);
            if (!reducedEffects)
            {
                previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0.3f;
                changedTimeScale = true;
                SpawnDebris();
                SetFlash(Color.white);
                yield return WaitRealtime(0.12f);
                SetFlash(Color.clear);
            }
            yield return WaitRealtime(outroDuration);
            SetCard(false);
            RestoreTimeScale();
            outroActive = false;
        }

        IEnumerator CameraMove(Vector3 target, float zoom, float duration)
        {
            if (arenaCamera == null || reducedEffects || duration <= 0f) yield break;
            PixelPerfectCamera pixelPerfectCamera = mainCamera != null
                ? mainCamera.GetComponent<PixelPerfectCamera>()
                : null;
            CinemachinePixelPerfect cinemachinePixelPerfect = arenaCamera.GetComponent<CinemachinePixelPerfect>();
            bool restorePixelPerfectCamera = pixelPerfectCamera != null && pixelPerfectCamera.enabled;
            bool restoreCinemachinePixelPerfect = cinemachinePixelPerfect != null && cinemachinePixelPerfect.enabled;
            if (restorePixelPerfectCamera) pixelPerfectCamera.enabled = false;
            if (restoreCinemachinePixelPerfect) cinemachinePixelPerfect.enabled = false;
            Vector3 start = arenaCamera.transform.position;
            float startZoom = arenaCamera.Lens.OrthographicSize;
            float elapsed = 0f;
            try
            {
                while (elapsed < duration)
                {
                    if (WasSkipped()) break;
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                    arenaCamera.transform.position = Vector3.Lerp(start, target, t);
                    var lens = arenaCamera.Lens;
                    lens.OrthographicSize = Mathf.Lerp(startZoom, zoom, t);
                    arenaCamera.Lens = lens;
                    yield return null;
                }
                arenaCamera.transform.position = target;
                var finalLens = arenaCamera.Lens;
                finalLens.OrthographicSize = zoom;
                arenaCamera.Lens = finalLens;
            }
            finally
            {
                if (restoreCinemachinePixelPerfect && cinemachinePixelPerfect != null)
                    cinemachinePixelPerfect.enabled = true;
                if (restorePixelPerfectCamera && pixelPerfectCamera != null)
                    pixelPerfectCamera.enabled = true;
            }
        }

        IEnumerator WaitRealtime(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds) { elapsed += Time.unscaledDeltaTime; yield return null; }
        }

        bool WasSkipped() => Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;

        void CreateOverlay()
        {
            var root = new GameObject("BossPresentationCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(480f, 270f);
            flash = AddPanel(root.transform, "Flash", new Color(0f, 0f, 0f, 0f));
            title = AddText(root.transform, "Title", 43, new Vector2(0.5f, 0.56f), new Vector2(0.92f, 0.22f));
            title.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jacquard 24 Bitmap");
            subtitle = AddText(root.transform, "Subtitle", 56f / 3f, new Vector2(0.5f, 0.43f), new Vector2(0.85f, 0.1f));
            SetCard(false);
        }

        static TextMeshProUGUI AddText(Transform parent, string objectName, float size, Vector2 anchor, Vector2 dimensions)
        {
            var gameObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            var rect = (RectTransform)gameObject.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(480f * dimensions.x, 270f * dimensions.y);
            rect.anchoredPosition = Vector2.zero;
            var text = gameObject.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.outlineWidth = 0.2f;
            text.outlineColor = Color.black;
            gameObject.AddComponent<Game.UI.TextPixelSnap>();
            return text;
        }

        static Image AddPanel(Transform parent, string objectName, Color color)
        {
            var gameObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            var rect = (RectTransform)gameObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = gameObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        void SetCard(bool visible, string heading = "", string detail = "")
        {
            if (canvas == null) return;
            canvas.enabled = true;
            title.gameObject.SetActive(visible && !string.IsNullOrEmpty(heading));
            subtitle.gameObject.SetActive(visible && !string.IsNullOrEmpty(detail));
            title.text = heading;
            subtitle.text = detail;
            if (!visible && flash.color.a <= 0f) canvas.enabled = false;
        }

        void SetFlash(Color color)
        {
            if (flash == null) return;
            flash.color = color;
            if (color.a > 0f && canvas != null) canvas.enabled = true;
            else if (!outroActive && !presentationActive && title != null && !title.gameObject.activeSelf && canvas != null) canvas.enabled = false;
        }

        void SpawnDebris()
        {
            if (boss == null) return;
            var debris = new GameObject("BossDefeatFragments", typeof(ParticleSystem));
            debris.transform.position = boss.transform.position + Vector3.up;
            var system = debris.GetComponent<ParticleSystem>();
            var main = system.main;
            main.duration = 0.7f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.83f, 0.68f), new Color(0.35f, 0.12f, 0.08f));
            main.gravityModifier = 0.4f;
            var emission = system.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });
            system.Play();
            Destroy(debris, 2f);
        }

        void RestoreControl()
        {
            if (playerMotor != null && (respawn == null || !respawn.IsDead)) playerMotor.ExternalControl = controlWasExternal;
        }

        void RestoreTimeScale()
        {
            if (!changedTimeScale) return;
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            changedTimeScale = false;
        }
    }
}
