using TMPro;
using Game.Player;
using UnityEngine;

namespace Game.Level
{
    /// <summary>Yakındaki oyuncuya dünya uzayında ipucu gösteren tabela.</summary>
    public sealed class TutorialSign : MonoBehaviour
    {
        [SerializeField] string message = "Sag tik: kanca";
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

        void Awake()
        {
            if (fadeRenderer != null) fadeRendererColor = fadeRenderer.color;
            if (label == null) label = GetComponentInChildren<TextMeshPro>();
            if (label != null)
            {
                label.text = message;
                label.fontSize = FitMessageFontSize(label);
                labelColor = label.color;
            }
            if (labelShadow != null)
            {
                labelShadow.text = message;
                if (label != null) labelShadow.fontSize = label.fontSize;
                shadowColor = labelShadow.color;
            }
            ApplyAlpha();
        }

        static float FitMessageFontSize(TextMeshPro text)
        {
            float size = text.fontSize;
            for (int scale = 0; scale < 3; scale++)
            {
                text.fontSize = size;
                text.ForceMeshUpdate();
                if (text.textInfo.lineCount <= 2) return size;
                size *= 0.5f;
            }
            text.fontSize = size;
            return size;
        }

        void Update()
        {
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
