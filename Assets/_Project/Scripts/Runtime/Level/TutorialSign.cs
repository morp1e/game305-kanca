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
        [Tooltip("Metne göre boyutlanan tahta (dünya birimi; 1 oyun pikseli = 1/16).")]
        [SerializeField] Transform board;
        [SerializeField] float minBoardWidth = 3.6f;
        [SerializeField] float maxBoardWidth = 14f;
        [SerializeField] float sidePadding = 0.5f;
        [Tooltip("Bundan geniş tek satır iki satıra bölünür; tahta dar mekânlarda duvara taşmaz (7 birim = 112 oyun px).")]
        [SerializeField] float singleLineMaxWidth = 7f;
        const float LineHeight = 1.25f;
        const float VerticalPadding = 0.375f;
        bool layoutCaptured;
        float singleLineBoardY;
        float labelOffsetY;
        float shadowOffsetY;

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
                labelColor = label.color;
            }
            if (labelShadow != null)
            {
                labelShadow.text = label != null ? label.text : message;
                shadowColor = labelShadow.color;
            }
            ApplyAlpha();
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

        /// <summary>Mesajı (kontrol adları yerleştirilmiş) uygular ve tahtayı metne göre boyutlar; testler ve araçlar için.</summary>
        public void ApplyMessage(string newMessage)
        {
            message = newMessage;
            if (label == null) label = GetComponentInChildren<TextMeshPro>();
            RefreshMessage();
        }

        void RefreshMessage()
        {
            if (label != null) label.text = ControlPrompt.ReplaceKnownBindings(message, shownDevice);
            if (labelShadow != null) labelShadow.text = label != null ? label.text : message;
            FitBoard();
        }

        int MeasureLines(float worldWidth, float scale)
        {
            label.rectTransform.sizeDelta = new Vector2((worldWidth + 1f / 16f) / scale, LineHeight * 4f / scale);
            label.ForceMeshUpdate();
            return Mathf.Max(1, label.textInfo.lineCount);
        }

        /// <summary>Metin tek satır, sığmazsa iki (dar yerde üç) satıra sarılır; tahta metnin genişliğine ve satır sayısına göre 1/16 birim adımla boyutlanır.</summary>
        void FitBoard()
        {
            if (label == null) return;
            float scale = Mathf.Max(0.0001f, label.transform.lossyScale.x);
            float maxText = Mathf.Max(1f, maxBoardWidth - sidePadding);
            Vector2 natural = label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity) * scale;
            float textWidth = Mathf.Min(maxText, natural.x);
            int lines = 1;
            if (natural.x > Mathf.Min(maxText, singleLineMaxWidth))
            {
                // Önce iki satır; iki satır bile dar tahta sınırını aşıyorsa üç satır. Her denemede sarma hedef satıra
                // inene dek 1 oyun pikseli (1/16) adımla genişletilir.
                for (int target = 2; target <= 3; target++)
                {
                    textWidth = Mathf.Ceil(natural.x / target * 16f) / 16f;
                    lines = MeasureLines(textWidth, scale);
                    while (lines > target && textWidth < maxText)
                    {
                        textWidth = Mathf.Min(maxText, textWidth + 1f / 16f);
                        lines = MeasureLines(textWidth, scale);
                    }
                    if (textWidth + sidePadding <= singleLineMaxWidth) break;
                }
            }
            Vector2 bounds = new Vector2(textWidth + 1f / 16f, LineHeight * lines) / scale;
            label.rectTransform.sizeDelta = bounds;
            if (labelShadow != null) labelShadow.rectTransform.sizeDelta = bounds;
            if (board == null) return;
            float width = Mathf.Clamp(textWidth + sidePadding, minBoardWidth, maxBoardWidth);
            float height = Mathf.Ceil((LineHeight * lines + VerticalPadding) * 8f) / 8f;
            float spriteWidth = fadeRenderer != null && fadeRenderer.sprite != null
                ? fadeRenderer.sprite.bounds.size.x
                : 1f;
            float boardScaleX = Mathf.Ceil(width * 8f) / 8f / Mathf.Max(0.0001f, spriteWidth);
            board.localScale = new Vector3(boardScaleX, height, 1f);
            // Üst kenar tek satırlık tahtanınkiyle aynı kalır, tahta aşağı (direğe doğru) uzar: tavana taşmaz.
            if (!layoutCaptured)
            {
                singleLineBoardY = board.localPosition.y;
                labelOffsetY = label.transform.localPosition.y - singleLineBoardY;
                if (labelShadow != null) shadowOffsetY = labelShadow.transform.localPosition.y - singleLineBoardY;
                layoutCaptured = true;
            }
            float singleHeight = Mathf.Ceil((LineHeight + VerticalPadding) * 8f) / 8f;
            float boardY = singleLineBoardY + (singleHeight - height) * 0.5f;
            board.localPosition = new Vector3(board.localPosition.x, boardY, board.localPosition.z);
            var labelPosition = label.transform.localPosition;
            label.transform.localPosition = new Vector3(labelPosition.x, boardY + labelOffsetY, labelPosition.z);
            if (labelShadow != null)
            {
                var shadowPosition = labelShadow.transform.localPosition;
                labelShadow.transform.localPosition = new Vector3(shadowPosition.x, boardY + shadowOffsetY, shadowPosition.z);
            }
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
