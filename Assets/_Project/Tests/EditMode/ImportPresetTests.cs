using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    // Klasör preset'lerinin gerçekten uygulandığını, yeni içe aktarılan bir dokuda kontrol eder.
    public class ImportPresetTests
    {
        [TestCase("Assets/ThirdParty/GothicVania/characters/player.png", true)]
        [TestCase("Assets/ThirdParty/GothicVania/characters/player/idle.png", true)]
        [TestCase("Assets/ThirdParty/GothicVania/church/environment/tileset.png", false)]
        [TestCase("Assets/ThirdParty/GothicVania/church/environment/derived/tileset-iron.png", false)]
        [TestCase("Assets/_Project/Art/Pixel/prop_crate.png", true)]
        [TestCase("Assets/_Project/Art/Props/Hook/hook_head.png", true)]
        [TestCase("Assets/_Project/Art/Props/Sword/slash_arc.png", true)]
        [TestCase("Assets/Other/texture.png", false)]
        public void PixelImporterPathFilter_PreservesCharactersAndSkipsThemeEnvironment(string path, bool expected)
        {
            Assert.AreEqual(expected, Game.Editor.Import.PixelSpriteImporter.ShouldProcessPixelTexture(path));
        }

        static TextureImporter ImportTemp(string folder)
        {
            string path = $"{folder}/_test_import.png";
            var tex = new Texture2D(8, 8);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return (TextureImporter)AssetImporter.GetAtPath(path);
        }

        [TearDown]
        public void Cleanup()
        {
            AssetDatabase.DeleteAsset("Assets/_Project/Art/Pixel/_test_import.png");
            AssetDatabase.DeleteAsset("Assets/_Project/Art/Painted/_test_import.png");
            AssetDatabase.DeleteAsset("Assets/_Project/Art/Tiles/_test_import.png");
            AssetDatabase.DeleteAsset("Assets/_Project/Art/Props/Hook/_test_import.png");
        }

        [Test]
        public void PixelFolder_GetsPixelSettings()
        {
            var ti = ImportTemp("Assets/_Project/Art/Pixel");
            Assert.AreEqual(TextureImporterType.Sprite, ti.textureType);
            Assert.AreEqual(16f, ti.spritePixelsPerUnit);
            Assert.AreEqual(FilterMode.Point, ti.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression);
        }

        [Test]
        public void PaintedFolder_GetsPaintedSettings()
        {
            var ti = ImportTemp("Assets/_Project/Art/Painted");
            Assert.AreEqual(TextureImporterType.Sprite, ti.textureType);
            Assert.AreEqual(64f, ti.spritePixelsPerUnit);
            Assert.AreEqual(FilterMode.Bilinear, ti.filterMode);
            Assert.AreEqual(4096, ti.maxTextureSize);
        }

        [Test]
        public void TilesFolder_GetsTileSettings()
        {
            var ti = ImportTemp("Assets/_Project/Art/Tiles");
            Assert.AreEqual(TextureImporterType.Sprite, ti.textureType);
            Assert.AreEqual(128f, ti.spritePixelsPerUnit);
            Assert.AreEqual(FilterMode.Bilinear, ti.filterMode);
            Assert.AreEqual(2048, ti.maxTextureSize);
            Assert.IsFalse(ti.mipmapEnabled);
        }

        [Test]
        public void PropsFolder_GetsPixelSettingsAndChainRepeats()
        {
            var ti = ImportTemp("Assets/_Project/Art/Props/Hook");
            Assert.AreEqual(TextureImporterType.Sprite, ti.textureType);
            Assert.AreEqual(16f, ti.spritePixelsPerUnit);
            Assert.AreEqual(FilterMode.Point, ti.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression);
            Assert.AreEqual(TextureWrapMode.Clamp, ti.wrapMode);

            const string chainPath = "Assets/_Project/Art/Props/Hook/chain_link.png";
            AssetDatabase.ImportAsset(chainPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var chain = (TextureImporter)AssetImporter.GetAtPath(chainPath);
            Assert.AreEqual(16f, chain.spritePixelsPerUnit);
            Assert.AreEqual(FilterMode.Point, chain.filterMode);
            Assert.AreEqual(TextureWrapMode.Repeat, chain.wrapMode);
        }
    }
}
