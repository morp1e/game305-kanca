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
    }
}
