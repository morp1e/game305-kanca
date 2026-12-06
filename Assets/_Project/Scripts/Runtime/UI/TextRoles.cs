using System;

namespace Game.UI
{
    /// <summary>
    /// Metin rolünün tek kaynağı: başlık fontu (Jacquard 24) yalnız oyun adı ve boss adıdır, gerisi gövde (Jersey 10).
    /// Ad tam eşleşir; "Subtitle" gibi "title" içeren adlar gövde rolündedir. Fabrika, sahne geçişi ve testler bunu kullanır.
    /// </summary>
    public static class TextRoles
    {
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
