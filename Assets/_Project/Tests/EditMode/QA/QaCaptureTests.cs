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

        [Test]
        public void CaptureRenderTexture_UsesSrgbOutput()
        {
            RenderTexture texture = QaCaptureRunner.CreateCaptureRenderTexture(16, 16, "QA_Test_sRGB");
            try
            {
                Assert.That(texture.sRGB, Is.True);
                Assert.That(texture.format, Is.EqualTo(RenderTextureFormat.ARGB32));
            }
            finally
            {
                texture.Release();
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ParseShotsJson_OverlayCaptureOptionDefaultsOffForOlderManifests()
        {
            const string json = "{\"shots\":[{\"id\":\"legacy\",\"scene\":\"A.unity\",\"playerPos\":[0,0]}]}";

            Assert.That(QaCaptureRunner.ParseShotsJson(json)[0].includeOverlayCanvases, Is.False);
        }

        [TestCase("{\"type\":\"swordAttack\",\"direction\":\"left\",\"comboIndex\":1,\"framesAfter\":4}")]
        [TestCase("{\"type\":\"hookThrow\",\"target\":[2,3],\"framesAfter\":4}")]
        [TestCase("{\"type\":\"hookAim\",\"target\":[2,3],\"motion\":\"runRight\",\"framesAfter\":8}")]
        [TestCase("{\"type\":\"deathEvent\",\"framesAfter\":8}")]
        [TestCase("{\"type\":\"deathEvent\",\"text\":\"Ben iyiyim. Sen biraz dağılmışsın.\",\"framesAfter\":8}")]
        [TestCase("{\"type\":\"dialogueCue\",\"cue\":\"BlockedHitHint\",\"framesAfter\":8}")]
        [TestCase("{\"type\":\"subtitleText\",\"text\":\"Ağır çığlık, şüpheli öğün; İzmir ÇĞÖŞÜ.\",\"framesAfter\":8}")]
        public void ParseShotsJson_AcceptsSupportedActions(string action)
        {
            string json = "{\"shots\":[{\"id\":\"action\",\"scene\":\"A.unity\",\"playerPos\":[0,0],\"action\":" + action + "}]}";

            Assert.That(QaCaptureRunner.ParseShotsJson(json)[0].action, Is.Not.Null);
        }

        [TestCase("{\"type\":\"swordAttack\",\"direction\":\"down\",\"comboIndex\":1}")]
        [TestCase("{\"type\":\"swordAttack\",\"direction\":\"right\",\"comboIndex\":4}")]
        [TestCase("{\"type\":\"hookThrow\",\"target\":[1]}")]
        [TestCase("{\"type\":\"hookAim\",\"target\":[2,3],\"motion\":\"flight\"}")]
        public void ParseShotsJson_RejectsInvalidActions(string action)
        {
            string json = "{\"shots\":[{\"id\":\"action\",\"scene\":\"A.unity\",\"playerPos\":[0,0],\"action\":" + action + "}]}";

            Assert.Throws<FormatException>(() => QaCaptureRunner.ParseShotsJson(json));
        }
    }
}
