using System;
using System.Collections.Generic;

namespace Game.Dialogue
{
    /// <summary>Cooldown ve tekrar bilgisini bir konuşan kılıç için tutar.</summary>
    public class LineSelector
    {
        readonly Dictionary<SwordCue, float> cueReadyAt = new Dictionary<SwordCue, float>();
        readonly Dictionary<SwordCue, int> cueCounts = new Dictionary<SwordCue, int>();
        readonly Func<float> randomValue;
        float globalReadyAt;
        string previousLine;

        public LineSelector(Func<float> randomValue = null)
        {
            this.randomValue = randomValue ?? (() => (float)UnityEngine.Random.value);
        }

        public string Select(SwordLineSet set, SwordCue cue, float time)
        {
            if (!CanSelect(set, cue, time, out var entry)) return null;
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
                if (!CanSelect(set, cues[i], time, out var entry)) continue;
                if (entry.priority <= bestPriority) continue;
                best = cues[i];
                bestPriority = entry.priority;
            }
            return bestPriority == int.MinValue ? null : Select(set, best, time);
        }

        bool CanSelect(SwordLineSet set, SwordCue cue, float time, out SwordLineSet.CueLines entry)
        {
            entry = null;
            if (set == null || time < globalReadyAt) return false;
            entry = set.GetCue(cue);
            if (entry == null || entry.lines == null || entry.lines.Length == 0) return false;
            if (entry.maxRepeats > 0 && cueCounts.TryGetValue(cue, out var count) && count >= entry.maxRepeats) return false;
            return !cueReadyAt.TryGetValue(cue, out var readyAt) || time >= readyAt;
        }
    }
}
