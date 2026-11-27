using System;
using System.IO;
using Game.Editor.QA;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.QA
{
    public sealed class QaCaptureTests
    {
        [Test]
        public void DefaultShotList_HasUniqueIdsAndValidPositions()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string jsonPath = Path.Combine(projectRoot, "tools", "qa-shots.json");
            QaCaptureRunner.QaShot[] shots = QaCaptureRunner.ParseShotsJson(File.ReadAllText(jsonPath));

            Assert.That(shots.Length, Is.GreaterThanOrEqualTo(8));
            Assert.That(Array.Exists(shots, shot => shot.id == "level01_start"), Is.True);
            Assert.That(Array.Exists(shots, shot => shot.id == "level01_boss_arena_kalkanli"), Is.True);
            Assert.That(Array.Exists(shots, shot => shot.id == "sandbox_qa_general"), Is.True);
        }

        [Test]
        public void ParseShotsJson_RejectsRepeatedIds()
        {
            const string json = "{\"shots\":["
                + "{\"id\":\"same\",\"scene\":\"A.unity\",\"playerPos\":[0,0]},"
                + "{\"id\":\"same\",\"scene\":\"B.unity\",\"playerPos\":[1,1]}]}";

            Assert.Throws<FormatException>(() => QaCaptureRunner.ParseShotsJson(json));
        }

        [Test]
        public void ParseShotsJson_RequiresTwoPositionValues()
        {
            const string json = "{\"shots\":[{\"id\":\"bad_position\","
                + "\"scene\":\"A.unity\",\"playerPos\":[1]}]}";

            Assert.Throws<FormatException>(() => QaCaptureRunner.ParseShotsJson(json));
        }
    }
}
