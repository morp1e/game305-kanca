using TMPro;
using Game.Player;
using Game.Input;
using Game.UI;
using UnityEngine;

namespace Game.Level
{
    /// <summary>Yakındaki oyuncuya dünya uzayında ipucu gösteren tabela.</summary>
    public sealed class TutorialSign : MonoBehaviour
    {
        [SerializeField] string message = "Kanca: {ThrowHook}";
        [SerializeField] float radius = 3f;
        [SerializeField] float fadeSpeed = 3f;
        [SerializeField] TextMeshPro label;
        [SerializeField] TextMeshPro labelShadow;
        [SerializeField] SpriteRenderer fadeRenderer;

        PlayerMotor player;
        Color labelColor;
        Color shadowColor;
        Color fadeRendererColor;
        float searchRemaining;
        float alpha;
        PlayerInputReader.AimDevice shownDevice;

        void Awake()
        {
            if (fadeRenderer != null) fadeRendererColor = fadeRenderer.color;
            if (label == null) label = GetComponentInChildren<TextMeshPro>();
            if (label != null)
            {
                shownDevice = PlayerInputReader.LastUsedControlDevice;
                RefreshMessage();
                label.fontSize = FitMessageFontSize(label);
                labelColor = label.color;
            }
            if (labelShadow != null)
            {
                labelShadow.text = label != null ? label.text : message;
                if (label != null) labelShadow.fontSize = label.fontSize;
                shadowColor = labelShadow.color;
            }
            ApplyAlpha();
        }

        static float FitMessageFontSize(TextMeshPro text)
        {
            // Tabela tahtası en uzun ipucu satırına göre boyutlanır; Jersey 10 doğal
            // örnekleme yüksekliğinde tam tasarım pikselleri kullanır.
            return text.fontSize;
        }

        void Update()
        {
            if (shownDevice != PlayerInputReader.LastUsedControlDevice)
            {
                shownDevice = PlayerInputReader.LastUsedControlDevice;
                RefreshMessage();
            }
            if (player == null)
            {
                searchRemaining -= Time.deltaTime;
                if (searchRemaining <= 0f)
                {
                    player = FindFirstObjectByType<PlayerMotor>();
                    searchRemaining = 1f;
                }
            }

            bool inRange = player != null && TutorialSignVisibility.IsInRange(transform.position, player.Position, radius);
            alpha = TutorialSignVisibility.StepAlpha(alpha, inRange, fadeSpeed, Time.deltaTime);
            ApplyAlpha();
        }

        void RefreshMessage()
        {
            if (label != null) label.text = ControlPrompt.ReplaceKnownBindings(message, shownDevice);
            if (labelShadow != null) labelShadow.text = label != null ? label.text : message;
        }

        void ApplyAlpha()
        {
            if (fadeRenderer != null)
            {
                Color color = fadeRendererColor;
                color.a *= alpha;
                fadeRenderer.color = color;
            }
            if (label != null)
            {
                Color color = labelColor;
                color.a *= alpha;
                label.color = color;
            }
            if (labelShadow != null)
            {
                Color color = shadowColor;
                color.a *= alpha;
                labelShadow.color = color;
            }
        }
    }
}
