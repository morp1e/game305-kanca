namespace Game.Level
{
    public enum CrumbleState
    {
        Stable,
        Shaking,
        Hidden
    }

    /// <summary>Ufalanan blok zamanlaması; sahne ve fizik bağımlılığı yoktur.</summary>
    public sealed class CrumbleLogic
    {
        readonly float shakeDuration;
        readonly float respawnDelay;
        float elapsed;

        public CrumbleState State { get; private set; } = CrumbleState.Stable;
        public bool IsVisible => State != CrumbleState.Hidden;

        public CrumbleLogic(float shakeDuration, float respawnDelay)
        {
            this.shakeDuration = shakeDuration < 0f ? 0f : shakeDuration;
            this.respawnDelay = respawnDelay < 0f ? 0f : respawnDelay;
        }

        public void Trigger()
        {
            if (State != CrumbleState.Stable) return;
            elapsed = 0f;
            State = CrumbleState.Shaking;
        }

        public void Tick(float deltaTime, bool playerInside)
        {
            if (State == CrumbleState.Stable) return;
            elapsed += deltaTime < 0f ? 0f : deltaTime;

            if (State == CrumbleState.Shaking && elapsed >= shakeDuration)
            {
                elapsed = 0f;
                State = CrumbleState.Hidden;
            }
            else if (State == CrumbleState.Hidden && elapsed >= respawnDelay && !playerInside)
            {
                elapsed = 0f;
                State = CrumbleState.Stable;
            }
        }
    }
}
