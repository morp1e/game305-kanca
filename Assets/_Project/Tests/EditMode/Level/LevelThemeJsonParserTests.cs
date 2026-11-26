using Game.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Level
{
    public sealed class LevelThemeJsonParserTests
    {
        [Test]
        public void Parse_ReadsSheetsSurfaceFillAndRuleVariants()
        {
            const string json = "{\"id\":\"church\",\"pixelsPerUnit\":16,\"sheets\":{\"main\":{\"path\":\"Assets/a.png\",\"tileSize\":16}},\"surfaces\":{\"ground\":{\"sheet\":\"main\",\"fill\":[[0,1],[1,1]],\"rules\":{\"3\":[[2,0]]}}}}";

            var theme = LevelThemeJsonParser.Parse(json);

            Assert.AreEqual("church", theme.Id);
            Assert.AreEqual(16, theme.PixelsPerUnit);
            Assert.AreEqual("Assets/a.png", theme.Sheets["main"].Path);
            Assert.AreEqual(16, theme.Sheets["main"].TileSize);
            Assert.AreEqual(2, theme.Surfaces["ground"].Fill.Count);
            Assert.AreEqual(new LevelThemeTile(2, 0), theme.Surfaces["ground"].Rules[3][0]);
        }

        [Test]
        public void Parse_RejectsOutOfRangeMask()
        {
            const string json = "{\"id\":\"bad\",\"pixelsPerUnit\":16,\"sheets\":{\"main\":{\"path\":\"a.png\",\"tileSize\":16}},\"surfaces\":{\"ground\":{\"sheet\":\"main\",\"fill\":[[0,0]],\"rules\":{\"16\":[[1,1]]}}}}";

            Assert.Throws<System.FormatException>(() => LevelThemeJsonParser.Parse(json));
        }
    }
}
