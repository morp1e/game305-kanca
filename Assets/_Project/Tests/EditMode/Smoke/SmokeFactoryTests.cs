#if UNITY_EDITOR
using NUnit.Framework;

namespace Game.Tests.Smoke
{
    [Category("Smoke")]
    public sealed class SmokeFactoryTests
    {
        [Test]
        public void RequiredRealScenesAndBuildSettingsAreReady()
        {
            Game.Editor.Tests.Smoke.SmokeFactory.ValidateInputs();
        }
    }
}
#endif
