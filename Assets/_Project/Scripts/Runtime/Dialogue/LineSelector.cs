using System;
using System.Collections.Generic;

namespace Game.Dialogue
{
    /// <summary>Cooldown ve tekrar bilgisini bir konuşan kılıç için tutar.</summary>
    public class LineSelector
    {
        readonly Dictionary<SwordCue, float> cueReadyAt = new Dictionary<SwordCue, float>();
        readonly Dictionary<SwordCue, int> cueCounts = new Dictionary<SwordCue, int>();
        readonly Dictionary<SwordCueGroup, float> groupReadyAt = new Dictionary<SwordCueGroup, float>();
        readonly Func<float> randomValue;
        float globalReadyAt;
        string previousLine;
        public SwordCue LastSelectedCue { get; private set; }

        public LineSelector(Func<float> randomValue = null)
        {
            this.randomValue = randomValue ?? (() => (float)UnityEngine.Random.value);
        }

        public string Select(SwordLineSet set, SwordCue cue, float time) => Select(set, cue, time, false);

        public string Select(SwordLineSet set, SwordCue cue, float time, bool bypassGlobalCooldown)
        {
            if (!CanSelect(set, cue, time, bypassGlobalCooldown, out var entry)) return null;
            if (entry.group != SwordCueGroup.None)
            {
                groupReadyAt[entry.group] = time + GroupCooldown(set, entry.group);
            }
            if (randomValue() >= UnityEngine.Mathf.Clamp01(entry.chance)) return null;

            var available = new List<string>(entry.lines.Length);
            for (var i = 0; i < entry.lines.Length; i++)
            {
                var line = entry.lines[i];
                if (string.IsNullOrWhiteSpace(line) || (entry.lines.Length > 1 && line == previousLine)) continue;
                available.Add(line);
            }
            if (available.Count == 0) return null;

            var index = (int)(UnityEngine.Mathf.Clamp01(randomValue()) * available.Count);
            if (index >= available.Count) index = available.Count - 1;
            var selected = available[index];
            previousLine = selected;
            LastSelectedCue = cue;
            globalReadyAt = time + Math.Max(0f, set.globalCooldown);
            cueReadyAt[cue] = time + Math.Max(0f, entry.cooldown);
            cueCounts[cue] = cueCounts.TryGetValue(cue, out var count) ? count + 1 : 1;
            return selected;
        }

        public string SelectHighest(SwordLineSet set, SwordCue[] cues, float time)
        {
            if (cues == null || cues.Length == 0) return null;
            SwordCue best = cues[0];
            var bestPriority = int.MinValue;
            for (var i = 0; i < cues.Length; i++)
            {
                if (!CanSelect(set, cues[i], time, IsCritical(cues[i]), out var entry)) continue;
                if (entry.priority <= bestPriority) continue;
                best = cues[i];
                bestPriority = entry.priority;
            }
            return bestPriority == int.MinValue ? null : Select(set, best, time, IsCritical(best));
        }

        static bool IsCritical(SwordCue cue) => cue == SwordCue.FirstThrow || cue == SwordCue.FirstBrute ||
            cue == SwordCue.FirstBanshee || cue == SwordCue.FirstBloodAcolyte || cue == SwordCue.FirstBreakableWall ||
            cue == SwordCue.FirstLaunchSuccess || cue == SwordCue.BossEntrance || cue == SwordCue.BossSecondPhase ||
            cue == SwordCue.BossDefeated;

        bool CanSelect(SwordLineSet set, SwordCue cue, float time, bool bypassGlobalCooldown, out SwordLineSet.CueLines entry)
        {
            entry = null;
            if (set == null || (!bypassGlobalCooldown && time < globalReadyAt)) return false;
            entry = set.GetCue(cue);
            if (entry == null || entry.lines == null || entry.lines.Length == 0) return false;
            if (entry.maxRepeats > 0 && cueCounts.TryGetValue(cue, out var count) && count >= entry.maxRepeats) return false;
            if (cueReadyAt.TryGetValue(cue, out var readyAt) && time < readyAt) return false;
            return entry.group == SwordCueGroup.None || !groupReadyAt.TryGetValue(entry.group, out var groupReady) || time >= groupReady;
        }

        static float GroupCooldown(SwordLineSet set, SwordCueGroup group) => group switch
        {
            SwordCueGroup.Combat => set.Subtitles != null ? set.Subtitles.combatGroupCooldown : 0f,
            SwordCueGroup.Hook => set.Subtitles != null ? set.Subtitles.hookGroupCooldown : 0f,
            _ => 0f
        };
    }
}
