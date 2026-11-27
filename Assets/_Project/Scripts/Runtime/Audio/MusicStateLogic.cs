using UnityEngine;

namespace Game.Audio
{
    public enum MusicTrack
    {
        Church,
        Boss
    }

    public static class MusicStateLogic
    {
        public static MusicTrack OnBossStarted() => MusicTrack.Boss;
        public static MusicTrack OnBossDefeated() => MusicTrack.Church;
        public static MusicTrack OnPlayerRespawned() => MusicTrack.Church;

        public static float IncomingWeight(float progress)
        {
            return Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI * 0.5f);
        }

        public static float OutgoingWeight(float progress)
        {
            return Mathf.Cos(Mathf.Clamp01(progress) * Mathf.PI * 0.5f);
        }
    }
}
