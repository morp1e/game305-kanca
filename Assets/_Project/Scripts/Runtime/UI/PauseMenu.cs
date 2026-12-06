using System.Collections;
using Game.Flow;
using Game.Combat;
using Game.Input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Esc ile açılan duraklatma menüsü. Açıkken zaman ölçeği 0'dır; kapanınca, yok edilince veya sahne değişince geri gelir.
    /// Menüdeki tıklamalar oyuncunun saldırısı ya da kancası olarak tamponlanmaz.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] CanvasGroup transitionGroup;
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button settingsButton;
        [SerializeField] SettingsMenu settingsMenu;
        [SerializeField] Button titleButton;
        [SerializeField] Button quitButton;
        [SerializeField] TMP_Text headingLabel;
        [SerializeField] TMP_Text resumeLabel;
        [SerializeField] TMP_Text restartLabel;
        [SerializeField] TMP_Text settingsLabel;
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text quitLabel;
        [SerializeField] string headingText = "DURAKLATILDI";
        [SerializeField] string resumeText = "Devam";
        [SerializeField] string restartText = "Bölümü yeniden başlat";
        [SerializeField] string settingsText = "Ayarlar";
        [SerializeField] string titleText = "Ana menü";
        [SerializeField] string quitText = "Çıkış";

        float previousTimeScale = 1f;
        Coroutine transitionRoutine;
        const float TransitionDuration = 0.16f;

        public bool IsPaused { get; private set; }

        void Awake()
        {
            Cursor.visible = false;
            if (panel != null) panel.SetActive(false);
            SetLabel(headingLabel, headingText);
            SetLabel(resumeLabel, resumeText);
            SetLabel(restartLabel, restartText);
            SetLabel(settingsLabel, settingsText);
            SetLabel(titleLabel, titleText);
            SetLabel(quitLabel, quitText);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (restartButton != null) restartButton.onClick.AddListener(() => SceneFlow.Ensure().ReloadCurrent());
            if (settingsButton != null) settingsButton.onClick.AddListener(() => settingsMenu?.Open());
            if (titleButton != null) titleButton.onClick.AddListener(GoToTitle);
            if (quitButton != null) quitButton.onClick.AddListener(Application.Quit);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            bool pressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            var gamepad = Gamepad.current;
            pressed |= gamepad != null && gamepad.startButton.wasPressedThisFrame;
            if (!pressed) return;
            if (SceneFlow.Instance != null && SceneFlow.Instance.IsLoading) return;
            if (IsPaused && settingsMenu != null && settingsMenu.IsOpen)
            {
                settingsMenu.Close();
                if (settingsButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
            }
            else if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            Cursor.visible = true;
            previousTimeScale = HitstopService.Instance != null ? HitstopService.Instance.ScaleForPauseResume : Time.timeScale;
            Time.timeScale = 0f;
            if (panel != null) panel.SetActive(true);
            FadePanel(1f, false);
            if (resumeButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Cursor.visible = false;
            Time.timeScale = previousTimeScale;
            if (transitionGroup != null && panel != null && panel.activeSelf) FadePanel(0f, true);
            else if (panel != null) panel.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            ClearPlayerBuffers();
        }

        void GoToTitle()
        {
            Resume();
            SceneFlow.Ensure().LoadTitle();
        }

        static void ClearPlayerBuffers()
        {
            foreach (var reader in FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None)) reader.ClearBuffers();
        }

        static void SetLabel(TMP_Text label, string text)
        {
            if (label != null) label.text = text;
        }

        void OnDisable()
        {
            Cursor.visible = true;
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = HitstopService.Instance != null
                ? HitstopService.Instance.ScaleForPauseResume : previousTimeScale;
        }

        void FadePanel(float target, bool hideOnComplete)
        {
            if (transitionGroup == null)
            {
                if (hideOnComplete && panel != null) panel.SetActive(false);
                return;
            }
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(Fade(target, hideOnComplete));
        }

        IEnumerator Fade(float target, bool hideOnComplete)
        {
            float start = transitionGroup.alpha;
            float elapsed = 0f;
            while (elapsed < TransitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                transitionGroup.alpha = Mathf.Lerp(start, target, elapsed / TransitionDuration);
                yield return null;
            }
            transitionGroup.alpha = target;
            if (hideOnComplete && panel != null) panel.SetActive(false);
            transitionRoutine = null;
        }
    }
}
