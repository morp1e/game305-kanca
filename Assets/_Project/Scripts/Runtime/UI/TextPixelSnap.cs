using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Ortalanmış ya da sağa yaslı bitmap metinde satır başlangıcı yarım piksele düşebilir; nokta filtreli atlas
    /// o zaman sütun düşürür ve harfler ezik görünür. Her glifi kök kanvasın sanal piksel ızgarasına kaydırır.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class TextPixelSnap : MonoBehaviour
    {
        TMP_Text text;

        void OnEnable()
        {
            text = GetComponent<TMP_Text>();
            text.OnPreRenderText += Snap;
            text.SetVerticesDirty();
        }

        void OnDisable()
        {
            if (text != null) text.OnPreRenderText -= Snap;
        }

        void Snap(TMP_TextInfo info)
        {
            if (info == null) return;
            if (text is TextMeshPro) { SnapWorld(info); return; }
            var canvas = text.canvas;
            if (canvas == null) return;
            var root = canvas.rootCanvas.transform as RectTransform;
            if (root == null) return;
            Vector2 corner = new Vector2(root.rect.width * root.pivot.x, root.rect.height * root.pivot.y);
            if (IsCentered(text.alignment))
            {
                SnapCenteredRun(info, text, root, corner);
                return;
            }
            // Sol ve sağ hizalı satırlarda atlas kaynaklı kesirli glif başlangıçlarını tek tek koru.
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
                // Kalem konumu (origin, taban çizgisi) oturtulur; köşe değil: köşe atlas dolgusunu (2/3 px) içerir.
                Vector3 bottomLeft = root.InverseTransformPoint(text.transform.TransformPoint(new Vector3(ch.origin, ch.baseLine, 0f)));
                float x = bottomLeft.x + corner.x, y = bottomLeft.y + corner.y;
                var canvasDelta = new Vector3(Mathf.Round(x) - x, Mathf.Round(y) - y, 0f);
                if (canvasDelta.sqrMagnitude < 1e-8f) continue;
                Vector3 delta = text.transform.InverseTransformVector(root.TransformVector(canvasDelta));
                for (int v = 0; v < 4; v++) vertices[ch.vertexIndex + v] += delta;
            }
        }

        static bool IsCentered(TextAlignmentOptions alignment) => alignment == TextAlignmentOptions.Center ||
            alignment == TextAlignmentOptions.Top || alignment == TextAlignmentOptions.Bottom ||
            alignment == TextAlignmentOptions.Midline || alignment == TextAlignmentOptions.Capline;

        public static float SnapCanvasCoordinate(float position) => Mathf.Round(position);

        static void SnapCenteredRun(TMP_TextInfo info, TMP_Text text, RectTransform root, Vector2 corner)
        {
            Vector3 canvasPen = Vector3.zero;
            bool foundPen = false;
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                canvasPen = root.InverseTransformPoint(text.transform.TransformPoint(new Vector3(ch.origin, ch.baseLine, 0f)));
                foundPen = true;
                break;
            }
            if (!foundPen) return;
            float x = canvasPen.x + corner.x;
            float y = canvasPen.y + corner.y;
            Vector3 canvasDelta = new Vector3(SnapCanvasCoordinate(x) - x, SnapCanvasCoordinate(y) - y, 0f);
            if (canvasDelta.sqrMagnitude < 1e-8f) return;
            Vector3 delta = text.transform.InverseTransformVector(root.TransformVector(canvasDelta));
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
                for (int v = 0; v < 4; v++) vertices[ch.vertexIndex + v] += delta;
            }
        }

        /// <summary>Dünya uzayı metni: her glifin kalem konumu 1/16 dünya birimi (1 oyun pikseli) ızgarasına oturur.</summary>
        void SnapWorld(TMP_TextInfo info)
        {
            const float pixelsPerUnit = 16f;
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
                Vector3 world = text.transform.TransformPoint(new Vector3(ch.origin, ch.baseLine, 0f));
                var worldDelta = new Vector3(Mathf.Round(world.x * pixelsPerUnit) / pixelsPerUnit - world.x,
                    Mathf.Round(world.y * pixelsPerUnit) / pixelsPerUnit - world.y, 0f);
                if (worldDelta.sqrMagnitude < 1e-10f) continue;
                Vector3 delta = text.transform.InverseTransformVector(worldDelta);
                for (int v = 0; v < 4; v++) vertices[ch.vertexIndex + v] += delta;
            }
        }
    }
}
