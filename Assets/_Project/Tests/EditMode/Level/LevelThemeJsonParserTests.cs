using System.IO;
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
        [Test]
        public void Parse_ReadsMacroPatternsAndWeightedVariants()
        {
            const string json = "{\"id\":\"church\",\"pixelsPerUnit\":16,\"sheets\":{\"main\":{\"path\":\"Assets/a.png\",\"tileSize\":16}},\"surfaces\":{\"ground\":{\"sheet\":\"main\",\"fill\":{\"pattern\":[[[0,0],[1,0]],[[0,1],[1,1]]]},\"rules\":{\"3\":{\"variants\":[[2,0],[3,0]],\"weights\":[1,4]}}}}}";

            LevelThemeSurface surface = LevelThemeJsonParser.Parse(json).Surfaces["ground"];

            Assert.That(surface.FillPatternWidth, Is.EqualTo(2));
            Assert.That(surface.FillPatternHeight, Is.EqualTo(2));
            Assert.That(surface.FillPattern[3], Is.EqualTo(new LevelThemeTile(1, 1)));
            Assert.That(surface.Rules[3], Has.Count.EqualTo(2));
            Assert.That(surface.RuleWeights[3], Is.EqualTo(new[] { 1, 4 }));
        }

        [Test]
        public void Parse_RejectsWeightCountMismatchAndJaggedPattern()
        {
            const string badWeights = "{\"id\":\"x\",\"pixelsPerUnit\":16,\"sheets\":{\"s\":{\"path\":\"a.png\",\"tileSize\":16}},\"surfaces\":{\"g\":{\"sheet\":\"s\",\"fill\":{\"variants\":[[0,0]],\"weights\":[1,2]}}}}}";
            const string badPattern = "{\"id\":\"x\",\"pixelsPerUnit\":16,\"sheets\":{\"s\":{\"path\":\"a.png\",\"tileSize\":16}},\"surfaces\":{\"g\":{\"sheet\":\"s\",\"fill\":{\"pattern\":[[[0,0]],[[1,0],[2,0]]]}}}}}";

            Assert.Throws<System.FormatException>(() => LevelThemeJsonParser.Parse(badWeights));
            Assert.Throws<System.FormatException>(() => LevelThemeJsonParser.Parse(badPattern));
        }

        [Test]
        public void Parse_ArtDirectorChurchTheme_ParsesPatternMasksAndWeights()
        {
            string json = File.ReadAllText("Assets/_Project/Data/Levels/Themes/church.theme.json");

            LevelThemeData theme = LevelThemeJsonParser.Parse(json);

            Assert.That(theme.Id, Is.EqualTo("church"));
            LevelThemeSurface ground = theme.Surfaces["ground"];
            Assert.That(ground.FillPatternWidth, Is.EqualTo(16));
            Assert.That(ground.FillPatternHeight, Is.EqualTo(8));
            Assert.That(ground.RulePatterns[15], Has.Count.EqualTo(128));
            for (int mask = 0; mask < 15; mask++)
            {
                Assert.That(ground.Rules[mask], Has.Count.EqualTo(4));
                Assert.That(ground.RuleWeights[mask], Is.EqualTo(new[] { 6, 2, 1, 1 }));
            }

            LevelThemeSurface iron = theme.Surfaces["nonHookable"];
            Assert.That(iron.FillPatternWidth, Is.EqualTo(16));
            Assert.That(iron.FillPatternHeight, Is.EqualTo(8));
            for (int mask = 0; mask < 15; mask++)
            {
                Assert.That(iron.Rules[mask], Has.Count.EqualTo(4));
                Assert.That(iron.RuleWeights[mask], Is.EqualTo(new[] { 6, 2, 1, 1 }));
            }
        }
    }
}
