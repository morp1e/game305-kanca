using System.IO;
using System.Linq;
using Game.Editor.Level;
using NUnit.Framework;

namespace Game.Tests.EditMode.Level
{
    public sealed class LevelMapLintTests
    {
        const int MaxCheckpointDistance = 60;
        const string KnownCharacters = "#X~^SCzwftbkdBE.%W123456789L";

        [Test]
        public void Level01Map_HasRequiredStructuralMarkersAndCheckpointSpacing()
        {
            string path = Path.Combine("Assets", "_Project", "Data", "Levels", "Level_01.txt");
            var map = LevelMapParser.Parse(File.ReadAllText(path), KnownCharacters);

            Assert.That(map.PlayerCount, Is.EqualTo(1), "Haritada tam bir S olmalı.");
            Assert.That(map.Warnings, Is.Empty, "Bilinmeyen harita karakteri bulunmamalı.");

            int bossX = -1;
            int exitCount = 0;
            int startX = -1;
            var checkpoints = new System.Collections.Generic.List<int>();
            for (int rowIndex = 0; rowIndex < map.Rows.Count; rowIndex++)
            {
                string row = map.Rows[rowIndex];
                for (int x = 0; x < row.Length; x++)
                {
                    switch (row[x])
                    {
                        case 'S': startX = x; break;
                        case 'B':
                            if (bossX < 0 || x < bossX) bossX = x;
                            break;
                        case 'E': exitCount++; break;
                        case 'C': checkpoints.Add(x); break;
                    }
                }
            }

            Assert.That(bossX, Is.GreaterThanOrEqualTo(0), "Haritada B olmalı.");
            Assert.That(exitCount, Is.GreaterThan(0), "Haritada E olmalı.");
            Assert.That(startX, Is.GreaterThanOrEqualTo(0));

            var ordered = checkpoints
                .Where(x => x > startX && x < bossX)
                .OrderBy(x => x)
                .ToList();
            Assert.That(ordered, Is.Not.Empty, "S ile B arasında checkpoint olmalı.");

            int previousX = startX;
            foreach (int checkpointX in ordered)
            {
                Assert.That(checkpointX - previousX, Is.LessThanOrEqualTo(MaxCheckpointDistance),
                    "S ile ilk checkpoint ve checkpoint araları 60 sütunu aşmamalı.");
                previousX = checkpointX;
            }

            Assert.That(bossX - previousX, Is.LessThanOrEqualTo(MaxCheckpointDistance),
                "Son checkpoint ile B arası 60 sütunu aşmamalı.");
        }
    }
}
