using System.IO;
using System.Linq;
using Game.Editor.Import;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class ShieldedHeavyVisualSetTests
    {
        const string AnimSetsPath = "Assets/ThirdParty/GothicVania/anim-sets.json";
        const string SheetPath = "Assets/_Project/Art/Bosses/ShieldedHeavy/ShieldedHeavySheet.png";
        const string SetPath = "Assets/_Project/Data/Visual/ShieldedHeavy.asset";

        [Test]
        public void VisualSetHasRuntimeAndPoseClipsWithUniformBottomCenter16PpuFrames()
        {
            string json = File.ReadAllText(AnimSetsPath);
            Assert.IsTrue(AnimSetJsonParser.TryParse(json, out AnimSetRow[] rows));
            AnimSetRow row = rows.Single(candidate => candidate.set == SetPath);
            Assert.IsTrue(SpriteSheetSidecar.TryParse(File.ReadAllText(SheetPath + ".slice.json"), out SpriteSheetSidecar sidecar));

            string[] expectedClips =
            {
                "idle", "walk", "move", "windup", "attack", "recover", "stagger", "hurt", "death",
                "bash_windup", "bash_hit", "slam_windup", "slam_impact", "charge"
            };
            foreach (string name in expectedClips)
                Assert.IsNotNull(row.clips.SingleOrDefault(clip => clip.name == name), "Eksik klip: " + name);

            Assert.AreEqual(SheetPath, row.clips[0].source);
            Assert.IsTrue(row.clips.All(clip => clip.source == SheetPath));
            Assert.AreEqual(16, sidecar.ppu);
            Assert.AreEqual(128, sidecar.frameWidth);
            Assert.AreEqual(112, sidecar.frameHeight);
            Assert.AreEqual(14, sidecar.frames);
            Assert.AreEqual(sidecar.frames, sidecar.columns);
            Assert.AreEqual(0.5f, sidecar.pivot[0]);
            Assert.AreEqual(0f, sidecar.pivot[1]);

            byte[] png = File.ReadAllBytes(SheetPath);
            Assert.AreEqual(sidecar.frameWidth * sidecar.frames, ReadPngDimension(png, 16));
            Assert.AreEqual(sidecar.frameHeight, ReadPngDimension(png, 20));
            foreach (AnimClipRow clip in row.clips)
            {
                Assert.AreEqual(2, clip.frames.Length, "Klip kare aralığı eksik: " + clip.name);
                Assert.GreaterOrEqual(clip.frames[0], 0, "Klip başlangıcı negatif: " + clip.name);
                Assert.GreaterOrEqual(clip.frames[1], clip.frames[0], "Klip aralığı ters: " + clip.name);
                Assert.Less(clip.frames[1], sidecar.frames, "Klip sheet dışına taşıyor: " + clip.name);
            }

            AnimClipRow walk = row.clips.Single(clip => clip.name == "walk");
            Assert.AreEqual(2, walk.frames[0]);
            Assert.AreEqual(5, walk.frames[1]);
            Assert.IsFalse(row.clips.Any(clip => clip.source.Contains("walk_a")));
        }

        static int ReadPngDimension(byte[] bytes, int offset)
        {
            return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
        }
    }
}
