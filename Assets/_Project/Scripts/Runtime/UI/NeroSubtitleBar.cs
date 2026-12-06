using System.Collections;
using Game.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class NeroSubtitleBar : MonoBehaviour, DialogueLinePresenter
    {
        [SerializeField] SwordLineSet lineSet;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image background;
        [SerializeField] TMP_Text label;
        int priority = int.MinValue;
        float remaining;
        float fadeElapsed;
        float fadeFrom;
        float fadeTo;

        public TMP_Text Label => label;
        public RectTransform BarRect => (RectTransform)transform;
        public int Priority => priority;
        public bool IsVisible => gameObject.activeSelf;
        public bool IsPresenting => IsVisible;

        public bool ShowLine(string line, int newPriority)
        {
            if (string.IsNullOrEmpty(line) || lineSet == null || group == null || label == null) return false;
            if (group.alpha > 0f && newPriority < priority) return false;
            var settings = lineSet.Subtitles;
            if (settings == null || settings.font == null) return false;
            priority = newPriority;
            label.font = settings.font;
            label.fontSize = settings.fontSizeReferencePixels;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.text = "<color=#E8B04A>Nero:</color> " + Escape(line);
            const float canvasWidth = 480f;
            var maxWidth = Mathf.Max(1f, canvasWidth * settings.maximumWidthScreenFraction);
            var contentWidth = Mathf.Max(1f, maxWidth - settings.horizontalPaddingReferencePixels * 2f);
            var preferred = label.GetPreferredValues(label.text, contentWidth, 0f);
            var twoLines = preferred.y > settings.fontSizeReferencePixels * 1.5f;
            int height = twoLines ? settings.twoLineHeightReferencePixels : settings.singleLineHeightReferencePixels;
            var rect = BarRect;
            // Ortadan çapalı plaka: çift genişlik kenarları tam piksele oturtur.
            var plateWidth = Mathf.Min(maxWidth, Mathf.Max(preferred.x, settings.fontSizeReferencePixels * 4f) + settings.horizontalPaddingReferencePixels * 2f);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Ceil(plateWidth / 2f) * 2f);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.anchoredPosition = new Vector2(SnapToVirtualPixel(rect.anchoredPosition.x), SnapToVirtualPixel(rect.anchoredPosition.y));
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(settings.horizontalPaddingReferencePixels, 0f);
            label.rectTransform.offsetMax = new Vector2(-settings.horizontalPaddingReferencePixels, 0f);
            label.rectTransform.offsetMin = new Vector2(SnapToVirtualPixel(label.rectTransform.offsetMin.x), SnapToVirtualPixel(label.rectTransform.offsetMin.y));
            label.rectTransform.offsetMax = new Vector2(SnapToVirtualPixel(label.rectTransform.offsetMax.x), SnapToVirtualPixel(label.rectTransform.offsetMax.y));
            label.overflowMode = TextOverflowModes.Truncate;
            label.alignment = TextAlignmentOptions.Center;
            remaining = GetDuration(settings, line.Length);
            gameObject.SetActive(true);
            group.interactable = false;
            group.blocksRaycasts = false;
            BeginFade(1f);
            return true;
        }

        void Update()
        {
            if (lineSet == null || group == null || group.alpha <= 0f && fadeTo <= 0f) return;
            var dt = Time.deltaTime;
            if (remaining > 0f)
            {
                remaining -= dt;
                if (remaining <= 0f) BeginFade(0f);
            }
            var duration = lineSet.Subtitles != null ? lineSet.Subtitles.fadeSeconds : 0f;
            fadeElapsed += dt;
            group.alpha = Mathf.Lerp(fadeFrom, fadeTo, duration <= 0f ? 1f : Mathf.Clamp01(fadeElapsed / duration));
            if (fadeElapsed >= duration && fadeTo <= 0f)
            {
                group.alpha = 0f;
                priority = int.MinValue;
                gameObject.SetActive(false);
            }
        }

        void BeginFade(float target)
        {
            fadeFrom = group.alpha;
            fadeTo = target;
            fadeElapsed = 0f;
        }

        static string Escape(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

        public static float SnapToVirtualPixel(float referenceValue) => Mathf.Round(referenceValue);

        public static float GetDuration(SwordLineSet.SubtitleSettings settings, int characterCount) => Mathf.Clamp(
            settings.durationBaseSeconds + settings.durationPerCharacterSeconds * characterCount,
            settings.durationMinimumSeconds, settings.durationMaximumSeconds);
    }
}
