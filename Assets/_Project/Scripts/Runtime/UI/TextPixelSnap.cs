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
            var canvas = text.canvas;
            if (canvas == null || info == null) return;
            var root = canvas.rootCanvas.transform as RectTransform;
            if (root == null) return;
            // Her glif ayrı oturtulur: bazı gliflerin yatay konumu 1/3 piksele düşer (atlas 3x örneklenmiş).
            Vector2 corner = new Vector2(root.rect.width * root.pivot.x, root.rect.height * root.pivot.y);
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                var vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
                Vector3 bottomLeft = root.InverseTransformPoint(text.transform.TransformPoint(vertices[ch.vertexIndex]));
                float x = bottomLeft.x + corner.x, y = bottomLeft.y + corner.y;
                var canvasDelta = new Vector3(Mathf.Round(x) - x, Mathf.Round(y) - y, 0f);
                if (canvasDelta.sqrMagnitude < 1e-8f) continue;
                Vector3 delta = text.transform.InverseTransformVector(root.TransformVector(canvasDelta));
                for (int v = 0; v < 4; v++) vertices[ch.vertexIndex + v] += delta;
            }
        }
    }
}
