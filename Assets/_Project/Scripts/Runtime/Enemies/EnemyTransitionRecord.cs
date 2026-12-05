namespace Game.Enemies
{
    public readonly struct EnemyTransitionRecord
    {
        public readonly EnemyState From;
        public readonly EnemyState To;
        public readonly string Reason;
        public readonly float Time;

        public EnemyTransitionRecord(EnemyState from, EnemyState to, string reason, float time)
        {
            From = from;
            To = to;
            Reason = reason;
            Time = time;
        }
    }
}
