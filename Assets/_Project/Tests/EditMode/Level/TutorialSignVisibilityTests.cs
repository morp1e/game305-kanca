using Game.Level;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Level
{
    public class TutorialSignVisibilityTests
    {
        [Test]
        public void Range_UsesRadiusAndFadeMovesTowardTarget()
        {
            Assert.That(TutorialSignVisibility.IsInRange(Vector2.zero, new Vector2(3f, 0f), 3f), Is.True);
            Assert.That(TutorialSignVisibility.IsInRange(Vector2.zero, new Vector2(3.1f, 0f), 3f), Is.False);
            Assert.That(TutorialSignVisibility.StepAlpha(0f, true, 2f, 0.25f), Is.EqualTo(0.5f));
            Assert.That(TutorialSignVisibility.StepAlpha(1f, false, 2f, 0.25f), Is.EqualTo(0.5f));
        }
    }
}
