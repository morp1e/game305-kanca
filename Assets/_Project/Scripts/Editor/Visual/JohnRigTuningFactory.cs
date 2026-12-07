using System;
using System.IO;
using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Visual
{
    /// <summary>John'un rig ofsetlerini taban ve doğal çözünürlük idle karelerinin ölçülen alfa sınırlarından yazar.</summary>
    public static class JohnRigTuningFactory
    {
        const string BaseSheetPath = "tools/art-source/john-sheet-base-25.png";
        const string JohnSheetPath = "Assets/_Project/Art/Characters/John/john-sheet.png";
        const string TuningPath = "Assets/_Project/Data/Tuning/PlayerRigTuning.asset";

        [MenuItem("Tools/Necrosword/Tuning/John Rig Ofsetlerini Ölç ve Kaydet")]
        public static void ApplyMeasuredOffsets()
        {
            Vector2 baseSize = IdleOpaqueSize(BaseSheetPath);
            Vector2 johnSize = IdleOpaqueSize(JohnSheetPath);
            float horizontalRatio = johnSize.x / baseSize.x;
            float verticalRatio = johnSize.y / baseSize.y;
            PlayerRigTuning tuning = AssetDatabase.LoadAssetAtPath<PlayerRigTuning>(TuningPath);
            if (tuning == null) throw new FileNotFoundException("PlayerRigTuning bulunamadı", TuningPath);

            tuning.frontShoulderOffset = Scale(new Vector2(0.12f, 0.35f), horizontalRatio, verticalRatio);
            tuning.backShoulderOffset = Scale(new Vector2(-0.12f, 0.2f), horizontalRatio, verticalRatio);
            tuning.armLength = 0.75f * horizontalRatio;
            tuning.hookHandOffset = new Vector2(0f, -0.5f * verticalRatio);
            tuning.swordRestHand = Scale(new Vector2(0.36f, 0.66f), horizontalRatio, verticalRatio);
            tuning.maxPullStretch = 0f;
            tuning.maxPullHorizontalSquash = 0f;
            EditorUtility.SetDirty(tuning);
            AssetDatabase.SaveAssets();
            Debug.Log($"JOHN_RIG_MEASURE base={baseSize.x:0}x{baseSize.y:0}px john={johnSize.x:0}x{johnSize.y:0}px " +
                      $"ratio=({horizontalRatio:0.0000},{verticalRatio:0.0000}) " +
                      $"front={tuning.frontShoulderOffset} back={tuning.backShoulderOffset} arm={tuning.armLength:0.0000} " +
                      $"hook={tuning.hookHandOffset} rest={tuning.swordRestHand}");
        }

        static Vector2 Scale(Vector2 value, float x, float y) => new Vector2(value.x * x, value.y * y);

        static Vector2 IdleOpaqueSize(string path)
        {
            byte[] png = File.ReadAllBytes(path);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(png)) throw new InvalidDataException("PNG okunamadı: " + path);
                int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        if (texture.GetPixel(x, y).a > 0f)
                        {
                            minX = Math.Min(minX, x); minY = Math.Min(minY, y);
                            maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
                        }
                if (maxX < minX || maxY < minY) throw new InvalidDataException("Idle karesi boş: " + path);
                return new Vector2(maxX - minX + 1, maxY - minY + 1);
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
