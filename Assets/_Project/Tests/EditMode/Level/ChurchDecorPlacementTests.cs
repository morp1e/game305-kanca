using Game.Level.Decor;
using NUnit.Framework;

namespace Game.Tests.EditMode.Level
{
    public sealed class ChurchDecorPlacementTests
    {
        [Test]
        public void Build_IsDeterministicAndPlacesOnlyVisualSafeAnchors()
        {
            const int width = 30;
            const int height = 20;
            var cells = new char[height][];
            for (int y = 0; y < height; y++)
            {
                cells[y] = new char[width];
                for (int x = 0; x < width; x++) cells[y][x] = ' ';
            }
            for (int x = 0; x < width; x++) cells[2][x] = '#';
            cells[5][9] = 'L';

            var first = ChurchDecorPlacementPlanner.Build(cells, width, height);
            var second = ChurchDecorPlacementPlanner.Build(cells, width, height);

            Assert.That(first.Count, Is.GreaterThan(0));
            Assert.That(second.Count, Is.EqualTo(first.Count));
            for (int i = 0; i < first.Count; i++)
            {
                Assert.That(second[i].Kind, Is.EqualTo(first[i].Kind));
                Assert.That(second[i].X, Is.EqualTo(first[i].X));
                Assert.That(second[i].Y, Is.EqualTo(first[i].Y));
                Assert.That(first[i].Kind, Is.Not.EqualTo(ChurchDecorKind.Chain), "fixture's low ceiling should not get a hanging chain");
                Assert.That(System.Math.Abs(first[i].X - 9.5f) > 2.5f || System.Math.Abs(first[i].Y - 5f) > 2f,
                    "existing light marker must keep its clearance");
            }
        }

        [Test]
        public void Build_UsesVerticalWallsAndOpenCeilingUndersides()
        {
            const int width = 40;
            const int height = 36;
            var cells = new char[height][];
            for (int y = 0; y < height; y++)
            {
                cells[y] = new char[width];
                for (int x = 0; x < width; x++) cells[y][x] = ' ';
            }
            for (int x = 0; x < width; x++) cells[2][x] = '#';
            for (int y = 14; y <= 22; y++) cells[y][20] = '#';
            for (int x = 5; x < 35; x++) cells[30][x] = '#';

            var placements = ChurchDecorPlacementPlanner.Build(cells, width, height);

            Assert.That(placements.Exists(item => item.Kind == ChurchDecorKind.Banner ||
                item.Kind == ChurchDecorKind.StatueRelief || item.Kind == ChurchDecorKind.CrossRelief), Is.True);
            Assert.That(placements.Exists(item => item.Kind == ChurchDecorKind.Chain), Is.True);
        }
    }
}
