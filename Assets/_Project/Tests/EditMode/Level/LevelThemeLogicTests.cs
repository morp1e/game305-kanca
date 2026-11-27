using System.Collections.Generic;
using Game.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Level
{
    public sealed class LevelThemeLogicTests
    {
        [Test]
        public void GetMask_UsesNorthEastSouthWestBitsAndAllSolidCells()
        {
            var rows = new List<string> { " W ", "X#%", " # " };

            Assert.AreEqual(15, LevelThemeLogic.GetMask(rows, 3, 3, 1, 1, '#'));
        }

        [Test]
        public void GetMask_MarksSameSurfaceAndTreatsPercentAndWallAsSolid()
        {
            var rows = new List<string> { "...", ".#%", ".W." };

            Assert.AreEqual(6, LevelThemeLogic.GetMask(rows, 3, 3, 1, 1, '#'));
        }

        [Test]
        public void SelectVariant_IsStableAndUsesAbsoluteHashRemainder()
        {
            Assert.AreEqual(3, LevelThemeLogic.SelectVariant(-3, 7, 5));
            Assert.AreEqual(3, LevelThemeLogic.SelectVariant(-3, 7, 5));
        }

        [Test]
        public void SelectTile_UsesMaskRuleOrFillFallback()
        {
            var surface = new LevelThemeSurface();
            surface.Fill.Add(new LevelThemeTile(1, 2));
            surface.Rules.Add(4, new List<LevelThemeTile> { new LevelThemeTile(3, 1) });

            Assert.AreEqual(new LevelThemeTile(3, 1), LevelThemeLogic.SelectTile(surface, 4, 0, 0));
            Assert.AreEqual(new LevelThemeTile(1, 2), LevelThemeLogic.SelectTile(surface, 2, 0, 0));
        }
        [Test]
        public void Pattern_UsesWorldCoordinatesAndTopDownRows()
        {
            var pattern = new List<LevelThemeTile>
            {
                new LevelThemeTile(0, 0), new LevelThemeTile(1, 0),
                new LevelThemeTile(0, 1), new LevelThemeTile(1, 1)
            };

            Assert.AreEqual(new LevelThemeTile(1, 0), LevelThemeLogic.Pattern(pattern, 2, 2, 3, 0));
            Assert.AreEqual(new LevelThemeTile(0, 1), LevelThemeLogic.Pattern(pattern, 2, 2, 0, 1));
            Assert.AreEqual(new LevelThemeTile(1, 1), LevelThemeLogic.Pattern(pattern, 2, 2, -1, -1));
        }

        [Test]
        public void WeightedVariants_AreStableAndRespectWeights()
        {
            int first = LevelThemeLogic.SelectWeightedVariant(4, 8, new[] { 3, 1 });
            Assert.AreEqual(first, LevelThemeLogic.SelectWeightedVariant(4, 8, new[] { 3, 1 }));
            Assert.That(first, Is.InRange(0, 1));
        }

        [Test]
        public void SelectTile_UsesWeightedRuleAndMacroPattern()
        {
            var surface = new LevelThemeSurface();
            surface.Fill.Add(new LevelThemeTile(9, 9));
            surface.Rules.Add(1, new List<LevelThemeTile> { new LevelThemeTile(2, 0), new LevelThemeTile(3, 0) });
            surface.RuleWeights.Add(1, new List<int> { 1, 4 });
            Assert.That(LevelThemeLogic.SelectTile(surface, 1, 3, 7), Is.EqualTo(surface.Rules[1][LevelThemeLogic.SelectWeightedVariant(3, 7, surface.RuleWeights[1])]));

            surface.RulePatterns.Add(2, new List<LevelThemeTile> { new LevelThemeTile(0, 0), new LevelThemeTile(1, 0), new LevelThemeTile(0, 1), new LevelThemeTile(1, 1) });
            surface.RulePatternSizes.Add(2, (2, 2));
            Assert.AreEqual(new LevelThemeTile(1, 0), LevelThemeLogic.SelectTile(surface, 2, 3, 0));
        }

        [Test]
        public void GetMask_CombinesSameCellAndSolidNeighborFlags()
        {
            Assert.AreEqual(11, LevelThemeLogic.GetMask(true, true, false, true));
        }

        [Test]
        public void SelectTile_DoesNotUseFillWeightsForAnUnweightedMaskRule()
        {
            var surface = new LevelThemeSurface();
            surface.Fill.Add(new LevelThemeTile(90, 0));
            surface.Fill.Add(new LevelThemeTile(91, 0));
            surface.FillWeights.Add(1);
            surface.FillWeights.Add(99);
            surface.Rules.Add(1, new List<LevelThemeTile>
            {
                new LevelThemeTile(1, 0), new LevelThemeTile(2, 0)
            });

            LevelThemeTile selected = LevelThemeLogic.SelectTile(surface, 1, 13, 19);

            Assert.That(selected, Is.EqualTo(surface.Rules[1][LevelThemeLogic.SelectVariant(13, 19, 2)]));
        }

        [Test]
        public void SelectWeightedVariant_ApproximatesConfiguredRatioAcrossLargeMap()
        {
            const int sampleCount = 100000;
            int firstVariantCount = 0;
            var weights = new[] { 3, 1 };
            for (int y = 0; y < sampleCount / 100; y++)
            for (int x = 0; x < 100; x++)
                if (LevelThemeLogic.SelectWeightedVariant(x, y, weights) == 0) firstVariantCount++;

            float ratio = (float)firstVariantCount / sampleCount;
            Assert.That(ratio, Is.EqualTo(0.75f).Within(0.03f));
        }
    }
}
