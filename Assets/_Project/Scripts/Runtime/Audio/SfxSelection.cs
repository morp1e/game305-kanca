using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Audio
{
    public static class SfxSelection
    {
        public static int PickVariant(int count, int previous, System.Random random)
        {
            if (count <= 0) return -1;
            if (count == 1) return 0;
            if (previous < 0 || previous >= count) return random.Next(count);
            int pick = random.Next(count - 1);
            return pick >= previous ? pick + 1 : pick;
        }

        public static bool CanPlay(float now, float previous, float interval) => now - previous + 0.0001f >= Mathf.Max(0f, interval);

        public static bool CanSpeakShieldHint(float now, float previous, int count, float cooldown, int limit)
        {
            return count < limit && (count == 0 || now - previous >= cooldown);
        }
    }
}
