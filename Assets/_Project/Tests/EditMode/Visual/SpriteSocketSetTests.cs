using System;
using System.IO;
using Game.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.Visual
{
    public sealed class SpriteSocketSetTests
    {
        const string JsonPath = "Assets/_Project/Art/Characters/John/sockets.json";
        const string PngPath = "Assets/_Project/Art/Characters/John/john-sheet.png";
        const string AssetPath = "Assets/_Project/Data/Visual/JohnSpriteSockets.asset";

        [Serializable] sealed class SocketFile { public SocketFrame[] frames; }
        [Serializable] sealed class SocketFrame
        {
            public int frame;
            public Vector2 shoulder;
            public Vector2 hook_hand;
            public Vector2 sword_grip;
        }

        [Test]
        public void EverySocketHitsOpaqueHandPalettePixelsInIndependentSourcePng()
        {
            var file = JsonUtility.FromJson<SocketFile>(File.ReadAllText(JsonPath));
            Assert.That(file.frames, Has.Length.EqualTo(41));
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(texture.LoadImage(File.ReadAllBytes(PngPath)), Is.True);
                foreach (SocketFrame frame in file.frames)
                {
                    AssertPixel(texture, frame.frame, frame.shoulder, "shoulder");
                    AssertPixel(texture, frame.frame, frame.hook_hand, "hook_hand");
                    AssertPixel(texture, frame.frame, frame.sword_grip, "sword_grip");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        [Test]
        public void ImportedAssetSurvivesUnitySerializationAndReload()
        {
            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
            SpriteSocketSet loaded = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(AssetPath);
            Assert.That(loaded, Is.Not.Null, "Importer must write an actual ScriptableObject asset.");
            Assert.That(loaded.Frames, Has.Length.EqualTo(41));
            Vector2 expected;
            Assert.That(loaded.TryGetPixel(25, "sword_grip", out expected), Is.True);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
            SpriteSocketSet reloaded = AssetDatabase.LoadAssetAtPath<SpriteSocketSet>(AssetPath);
            Assert.That(reloaded, Is.Not.Null);
            Assert.That(reloaded.TryGetPixel(25, "sword_grip", out Vector2 actual), Is.True);
            Assert.That(actual, Is.EqualTo(expected));
        }

        static void AssertPixel(Texture2D texture, int frame, Vector2 pixel, string socket)
        {
            int x = frame * 64 + Mathf.RoundToInt(pixel.x);
            int y = Mathf.RoundToInt(pixel.y);
            Assert.That(x, Is.InRange(frame * 64, frame * 64 + 63), $"frame {frame} {socket} x");
            Assert.That(y, Is.InRange(0, 63), $"frame {frame} {socket} y");
            Color32 color = texture.GetPixel((int)x, texture.height - 1 - y);
            Assert.That(color.a, Is.GreaterThan(0), $"frame {frame} {socket} must be opaque");
            Assert.That(IsHandPalette(color), Is.True,
                $"frame {frame} {socket} ({pixel.x},{pixel.y}) must be within 1px of warm hand/arm color cluster, got {color}");
        }

        static bool IsHandPalette(Color32 color) => color.r >= 130 && color.g >= 65 &&
            color.r > color.g * 1.12f && color.b < 125;
    }
}
