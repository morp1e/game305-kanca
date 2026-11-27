using System.Collections;
using Game.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode.Story
{
    public class StoryCardFlowTests
    {
        [UnityTest]
        public IEnumerator StoryCardCanBeSkippedAndReleasesPause()
        {
            var originalScale = Time.timeScale;
            var sequence = ScriptableObject.CreateInstance<StorySequence>();
            sequence.openingCards = new[]
            {
                new StoryCard { heading = "Kart", body = "Giriş metni." }
            };
            var directorObject = new GameObject("StoryDirectorTest");
            directorObject.SetActive(false);
            var director = directorObject.AddComponent<StoryDirector>();
            typeof(StoryDirector).GetField("sequence", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(director, sequence);
            directorObject.SetActive(true);
            var show = typeof(StoryDirector).GetMethod("ShowCards", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            show.Invoke(director, new object[] { sequence.openingCards });
            yield return null;

            Assert.That(Time.timeScale, Is.Zero);
            director.SkipCards();

            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Object.Destroy(directorObject);
            Object.Destroy(sequence);
            Time.timeScale = originalScale;
        }
    }
}
