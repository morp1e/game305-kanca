using System;

namespace Game.UI
{
    /// <summary>
    /// Metin rolünün tek kaynağı: başlık fontu (Jacquard 24) yalnız oyun adı ve boss adıdır, gerisi gövde (Jersey 10).
    /// Ad tam eşleşir; "Subtitle" gibi "title" içeren adlar gövde rolündedir. Fabrika, sahne geçişi ve testler bunu kullanır.
    /// </summary>
    public static class TextRoles
    {
        /// <summary>
        /// Dünya uzayı (TextMeshPro) metin ölçeği. TMP 3B metinde 1 font birimi 0,1 dünya birimidir; Jersey 10 @18⅔ ile
        /// büyük harf 1 dünya birimi (16 oyun px) çıkar. 0,625 ile büyük harf 10 oyun px, satır 20 oyun px = 1,25 birim olur:
        /// UI metniyle aynı piksel boyu (1 oyun pikseli = 1/16 dünya birimi).
        /// </summary>
        public const float WorldTextScale = 0.625f;

        static readonly string[] HeadingObjectNames = { "Title", "BossName" };

        public static bool IsHeading(string objectName, string content)
        {
            if (!string.IsNullOrEmpty(objectName))
                foreach (var name in HeadingObjectNames)
                    if (string.Equals(objectName, name, StringComparison.OrdinalIgnoreCase)) return true;
            return content != null && content.IndexOf("NECROSWORD", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
