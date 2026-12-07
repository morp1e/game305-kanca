using Game.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Ses, erişilebilirlik ve ekran ayarları.</summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Slider master, music, sfx, shake;
        [SerializeField] Toggle reduced, fullscreen;
        [SerializeField] Toggle shakeEnabled;
        [SerializeField] Toggle reduceFlashing;
        [SerializeField] IntegerScaleDropdown integerScale;
        [SerializeField] ControlBindingSettings controlBindings;
        [SerializeField] TMP_Text masterValue, musicValue, sfxValue, shakeValue;
        [SerializeField] Button closeButton;

        public bool IsOpen => gameObject.activeSelf && panel != null && panel.activeSelf;

        void Awake()
        {
            if (master != null) { master.value = SettingsLogic.LoadFloat(SettingsLogic.MasterKey, 1f); master.onValueChanged.AddListener(v => SetVolume(SettingsLogic.MasterKey, masterValue, v)); }
            if (music != null) { music.value = SettingsLogic.LoadFloat(SettingsLogic.MusicKey, 0.8f); music.onValueChanged.AddListener(v => SetVolume(SettingsLogic.MusicKey, musicValue, v)); }
            if (sfx != null) { sfx.value = SettingsLogic.LoadFloat(SettingsLogic.SfxKey, 1f); sfx.onValueChanged.AddListener(v => SetVolume(SettingsLogic.SfxKey, sfxValue, v)); }
            if (shake != null) { shake.value = SettingsLogic.LoadFloat(SettingsLogic.ShakeKey, 0.5f); shake.onValueChanged.AddListener(v => SetVolume(SettingsLogic.ShakeKey, shakeValue, v)); }
            if (shakeEnabled != null)
            {
                shakeEnabled.isOn = SettingsLogic.LoadFloat(SettingsLogic.ShakeKey, 0.5f) > 0f;
                if (shake != null) shake.interactable = shakeEnabled.isOn;
                shakeEnabled.onValueChanged.AddListener(SetShakeEnabled);
            }
            if (reduced != null) { reduced.isOn = SettingsLogic.LoadBool(SettingsLogic.ReducedKey, false); reduced.onValueChanged.AddListener(v => { SettingsLogic.SaveBool(SettingsLogic.ReducedKey, v); PlayerPrefs.Save(); }); }
            if (reduceFlashing != null) { reduceFlashing.isOn = SettingsLogic.LoadBool(SettingsLogic.ReduceFlashingKey, false); reduceFlashing.onValueChanged.AddListener(v => { SettingsLogic.SaveBool(SettingsLogic.ReduceFlashingKey, v); PlayerPrefs.Save(); }); }
            if (fullscreen != null) { fullscreen.isOn = SettingsLogic.LoadBool(SettingsLogic.FullscreenKey, Screen.fullScreen); fullscreen.onValueChanged.AddListener(SetFullscreen); }
            if (fullscreen != null) Screen.fullScreen = fullscreen.isOn;
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            UpdateValue(masterValue, master != null ? master.value : 1f);
            UpdateValue(musicValue, music != null ? music.value : 0.8f);
            UpdateValue(sfxValue, sfx != null ? sfx.value : 1f);
            UpdateValue(shakeValue, shake != null ? shake.value : 0.5f);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            if (panel != null) panel.SetActive(true);
            if (closeButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }
        public void Close() { gameObject.SetActive(false); }

        void SetVolume(string key, TMP_Text label, float value)
        {
            SettingsLogic.SaveFloat(key, value);
            PlayerPrefs.Save();
            if (key == SettingsLogic.MasterKey || key == SettingsLogic.MusicKey || key == SettingsLogic.SfxKey)
                Game.Audio.SfxPlayer.ApplySavedVolumes();
            UpdateValue(label, value);
        }

        void SetFullscreen(bool enabled)
        {
            SettingsLogic.SaveBool(SettingsLogic.FullscreenKey, enabled);
            Screen.fullScreen = enabled;
            PlayerPrefs.Save();
        }

        void SetShakeEnabled(bool enabled)
        {
            if (enabled && shake != null && shake.value <= 0f) shake.value = 0.5f;
            if (!enabled && shake != null) shake.value = 0f;
            if (shake != null) shake.interactable = enabled;
            SettingsLogic.SaveFloat(SettingsLogic.ShakeKey, enabled && shake != null ? shake.value : 0f);
            PlayerPrefs.Save();
        }

        static void UpdateValue(TMP_Text label, float value)
        {
            if (label != null) label.text = Mathf.RoundToInt(value * 100f) + "%";
        }
    }
}
