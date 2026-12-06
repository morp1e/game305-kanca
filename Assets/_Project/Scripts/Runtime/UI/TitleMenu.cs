using Game.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Başlık ekranı: oyunu başlat, çık. Klavyeyle de gezilebilsin diye ilk düğme seçili açılır.</summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        [SerializeField] Button startButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button settingsButton;
        [SerializeField] SettingsMenu settingsMenu;
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text subtitleLabel;
        [SerializeField] TMP_Text startLabel;
        [SerializeField] TMP_Text quitLabel;
        [SerializeField] TMP_Text controlsLabel;
        [SerializeField] string titleText = "NECROSWORD";
        [SerializeField] string subtitleText = "Konuşan bir kılıç, sol elde bir kanca, yolun sonunda bir bekçi.";
        [SerializeField] string startText = "Başla";
        [SerializeField] string quitText = "Çıkış";
        [SerializeField, TextArea] string controlsText = "";

        void Awake()
        {
            SetLabel(titleLabel, titleText);
            SetLabel(subtitleLabel, subtitleText);
            SetLabel(startLabel, startText);
            SetLabel(quitLabel, quitText);
            SetLabel(controlsLabel, controlsText);
            if (controlsLabel != null && controlsLabel.GetComponent<ControlPrompt>() == null)
                controlsLabel.gameObject.AddComponent<ControlPrompt>();
            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (quitButton != null) quitButton.onClick.AddListener(Application.Quit);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => settingsMenu?.Open());
        }

        void Start()
        {
            Time.timeScale = 1f;
            if (startButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        void Update()
        {
            if (settingsMenu == null || !settingsMenu.IsOpen) return;
            bool back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            back |= Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
            if (!back) return;
            settingsMenu.Close();
            if (settingsButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
        }

        void StartGame() => SceneFlow.Ensure().StartGame();

        static void SetLabel(TMP_Text label, string text)
        {
            if (label != null) label.text = text;
        }
    }
}
