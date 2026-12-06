using TMPro;
using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Player
{
    /// <summary>Sol üstte kendi ekran alanını kurup profil adını kısa süre gösterir.</summary>
    public sealed class MovementProfileLabel : MonoBehaviour
    {
        CanvasGroup canvasGroup;
        TMP_Text label;
        bool debugVisible;

        void Awake()
        {
#if DEVELOPMENT_BUILD
            const bool isDevelopmentBuild = true;
#else
            const bool isDevelopmentBuild = false;
#endif
            if (!MovementProfileSwitcher.IsEnabledForBuild(Application.isEditor,
                Debug.isDebugBuild, isDevelopmentBuild))
            {
                enabled = false;
                return;
            }

            var canvasObject = new GameObject("MovementProfileCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasObject.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(480f, 270f);
            canvasGroup = canvasObject.GetComponent<CanvasGroup>();

            var textObject = new GameObject("MovementProfileText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(canvasObject.transform, false);
            var rect = (RectTransform)textObject.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(16f, -14f);
            rect.sizeDelta = new Vector2(360f, 40f);
            label = textObject.GetComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 56f / 3f;
            label.color = Color.white;
            label.outlineWidth = 0.18f;
            label.outlineColor = Color.black;
            label.text = "Hareket: Seçilen (F1-F5)";
            canvasGroup.alpha = 0f;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f12Key.wasPressedThisFrame) return;
            debugVisible = !debugVisible;
            canvasGroup.alpha = debugVisible ? 1f : 0f;
        }

        public void Show(string profileName)
        {
            if (label == null) return;
            label.text = "Hareket: " + profileName + " (F1-F5)";
            canvasGroup.alpha = debugVisible ? 1f : 0f;
        }
    }
}
