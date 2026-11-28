using Game.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Rendering
{
    public sealed class PostFxPreferenceMathTests
    {
        PostFxTuning tuning;

        [SetUp]
        public void SetUp()
        {
            tuning = ScriptableObject.CreateInstance<PostFxTuning>();
            tuning.bloomIntensity = 0.3f;
            tuning.reducedBloomIntensity = 0.05f;
            tuning.filmGrainIntensity = 0.02f;
            tuning.reducedFilmGrainIntensity = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(tuning);
        }

        [Test]
        public void ReducedEffects_LowersBloomAndDisablesGrain()
        {
            Assert.That(PostFxPreferenceMath.BloomIntensity(tuning, true), Is.EqualTo(0.05f));
            Assert.That(PostFxPreferenceMath.FilmGrainIntensity(tuning, true), Is.Zero);
        }

        [Test]
        public void NormalEffects_UseConfiguredBloomAndGrain()
        {
            Assert.That(PostFxPreferenceMath.BloomIntensity(tuning, false), Is.EqualTo(0.3f));
            Assert.That(PostFxPreferenceMath.FilmGrainIntensity(tuning, false), Is.EqualTo(0.02f));
        }

        [Test]
        public void NullTuning_DisablesOptionalEffects()
        {
            Assert.That(PostFxPreferenceMath.BloomIntensity(null, false), Is.Zero);
            Assert.That(PostFxPreferenceMath.FilmGrainIntensity(null, false), Is.Zero);
        }
    }
}
