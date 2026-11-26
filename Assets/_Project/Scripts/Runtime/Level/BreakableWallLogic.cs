namespace Game.Level
{
    /// <summary>Kırılabilir duvarın saf can hesabı.</summary>
    public sealed class BreakableWallLogic
    {
        public int HitPoints { get; private set; }
        public bool IsBroken => HitPoints <= 0;

        public BreakableWallLogic(int hitPoints)
        {
            HitPoints = hitPoints < 1 ? 1 : hitPoints;
        }

        public bool ApplyHit()
        {
            if (IsBroken) return false;
            HitPoints--;
            return IsBroken;
        }
    }
}
