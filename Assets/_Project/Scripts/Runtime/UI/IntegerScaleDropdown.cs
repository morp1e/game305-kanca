using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Ayar ekranındaki tam sayı piksel ölçeği seçimi.</summary>
    public sealed class IntegerScaleDropdown : MonoBehaviour
    {
        [SerializeField] Button previous, next;
        [SerializeField] TMP_Text label;
        List<int> scales;
        int index;

        void Awake()
        {
            scales = IntegerScaleSettings.GetOptions(Screen.currentResolution.width, Screen.currentResolution.height);
            int saved = PlayerPrefs.GetInt(IntegerScaleSettings.ScaleKey, 1);
            index = Mathf.Max(0, scales.IndexOf(saved));
            if (previous != null) previous.onClick.AddListener(() => Select(-1));
            if (next != null) next.onClick.AddListener(() => Select(1));
            Refresh();
        }

        public void Select(int delta)
        {
            if (scales == null || scales.Count == 0) return;
            index = (index + delta + scales.Count) % scales.Count;
            Refresh();
            IntegerScaleSettings.Apply(scales[index], Screen.fullScreen);
        }

        void Refresh()
        {
            if (scales == null || scales.Count == 0) { if (label != null) label.text = "Ekran küçük"; return; }
            int scale = scales[index];
            if (label != null) label.text = scale + "x  (" + IntegerScaleSettings.BaseWidth * scale + "x" + IntegerScaleSettings.BaseHeight * scale + ")";
        }
    }
}
