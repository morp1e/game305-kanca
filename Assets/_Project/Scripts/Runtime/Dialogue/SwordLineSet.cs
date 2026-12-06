using System;
using UnityEngine;
using TMPro;

namespace Game.Dialogue
{
    /// <summary>Kılıcın yazılabilir olay replikleri.</summary>
    [CreateAssetMenu(menuName = "Kanca/Dialogue/Sword Line Set", fileName = "SwordLines")]
    public class SwordLineSet : ScriptableObject
    {
        [Serializable]
        public class CueLines
        {
            [Tooltip("Repliklerin ait olduğu olay.")]
            public SwordCue cue;
            [Tooltip("Bu olayda seçilebilecek replikler.")]
            public string[] lines = Array.Empty<string>();
            [Tooltip("Seçilme olasılığı, 0-1. Kaynak: Ö.")]
            [Range(0f, 1f)] public float chance = 1f;
            [Tooltip("Aynı olayın yeniden konuşması için bekleme süresi (s). Kaynak: Ö.")]
            [Min(0f)] public float cooldown = 0f;
            [Tooltip("Eşzamanlı tetiklerde öncelik değeri.")]
            public int priority;
            [Tooltip("Bu repliğin bölüm boyunca en fazla kaç kez söyleneceği. Sıfır sınırsızdır.")]
            [Min(0)] public int maxRepeats;
            [Tooltip("Aynı gruptaki olaylar için ortak bekleme süresi.")]
            public SwordCueGroup group;
        }

        [Serializable]
        public class SubtitleSettings
        {
            public TMP_FontAsset font;
            [Min(1)] public float fontSizeReferencePixels = 56f / 3f;
            [Min(1)] public int singleLineHeightReferencePixels = 64;
            [Min(1)] public int twoLineHeightReferencePixels = 112;
            [Min(0)] public int bottomOffsetReferencePixels = 32;
            [Range(0.1f, 1f)] public float maximumWidthScreenFraction = 0.62f;
            [Min(0)] public int horizontalPaddingReferencePixels = 24;
            [Range(0f, 1f)] public float backgroundAlpha = 0.55f;
            [Min(0f)] public float fadeSeconds = 0.12f;
            [Min(0f)] public float durationBaseSeconds = 1.2f;
            [Min(0f)] public float durationPerCharacterSeconds = 0.055f;
            [Min(0f)] public float durationMinimumSeconds = 2f;
            [Min(0f)] public float durationMaximumSeconds = 4.5f;
            [Min(0f)] public float combatGroupCooldown = 20f;
            [Min(0f)] public float hookGroupCooldown = 30f;
        }

        [Tooltip("Olaylar ve replikleri.")]
        [SerializeField] CueLines[] cues = CreateDefaults();
        [Tooltip("İki replik arasındaki en kısa süre (s). Kaynak: Ö.")]
        [Min(0f)] public float globalCooldown = 6f;
        [Tooltip("Oyuncu bu süre hareketsiz kalınca Idle bir kez söylenir (s). Kaynak: Ö.")]
        [Min(0f)] public float idleSeconds = 45f;
        [Tooltip("Kalkan ipucu tekrarından önce beklenecek süre (s).")]
        [Min(0f)] public float shieldHintCooldown = 20f;
        [Tooltip("Bölüm boyunca söylenebilecek kalkan ipucu sayısı.")]
        [Min(0)] public int shieldHintLimit = 3;
        [Tooltip("Son fırlamadan sonra bu sürede saplanırsa zincir sayılır (s). Kaynak: Ö.")]
        [Min(0f)] public float chainWindow = 1.2f;
        [Tooltip("Oyuncu hareket sayılma eşiği (u). Kaynak: Ö.")]
        [Min(0f)] public float movementThreshold = 0.01f;
        [SerializeField] SubtitleSettings subtitles = new SubtitleSettings();
        public SubtitleSettings Subtitles => subtitles;

        public CueLines[] Cues => cues;

        public CueLines GetCue(SwordCue cue)
        {
            if (cues == null) return null;
            for (var i = 0; i < cues.Length; i++)
                if (cues[i] != null && cues[i].cue == cue) return cues[i];
            return null;
        }

        static CueLines[] CreateDefaults() => new[]
        {
            Make(SwordCue.FirstThrow, "Hadi bakalım, kolunu savur.", "İlk atış bedava. Sanırım.", "Beni fırlat, kendini değil."),
            Make(SwordCue.Stick, "Tam isabet. Benden beklendiği gibi.", "Tuttum! Şimdi sıra sende.", "Duvara değil, tam yerine."),
            Make(SwordCue.Miss, "Iskaladık. Daha çok ben ıskaladım.", "Geri geliyorum, suratını asma.", "Bir daha deneriz. Ben hazırım."),
            Make(SwordCue.Launch, "Uç bakalım, ben tutarım.", "İşte şimdi havalısın.", "Güzel kalkış. İnişi konuşuruz."),
            Make(SwordCue.ChainLaunch, "Bir daha mı? Kanat takalım bari.", "Seri gidiyorsun. Ben de buradayım.", "Arka arkaya! Bunu sevdim."),
            Make(SwordCue.Death, "Ben iyiyim. Sen biraz dağılmışsın.", "Düşmek de bir tür ilerleme.", "Bir dahakine daha az ölüm, olur mu?"),
            Make(SwordCue.Respawn, "Yeniden buradayız. Bu kez dikkat.", "Döndün. Özlemiş gibi yapayım.", "Tamam, planı bu kez uygula."),
            Make(SwordCue.Idle, "Mola mı? Benim de keskinliğim dinlensin.", "Hareketsizliğin etkileyici.", "Bir yere mi gidiyorduk?", "Biraz uzun mola oldu. Düşündüğün mü?", "Dinlendik. Şimdi şu kapıya."),
            Make(SwordCue.HitLanded, "İşte böyle. Tam kıvamında.", "Bir çizik de benden.", "Güzel vuruş. Devam et."),
            Make(SwordCue.SwingMissed, "Havayı kestik. Hava teşekkür etti.", "Biraz daha sola mı?", "Iskaladık. Tekrar dene."),
            Make(SwordCue.BlockedHitHint, "Kalkanın önüne vurma. Arkasına geç, sonra indir.", "Bu kalkan önden kapanıyor. Arka tarafını dene."),
            Make(SwordCue.FirstBrute, "Ağır adım. Hızlı davran, John."),
            Make(SwordCue.FirstBanshee, "Bu ses yaşayan birine ait değil."),
            Make(SwordCue.FirstBloodAcolyte, "Lazzaro'nun müritleri. Ne hoş."),
            Make(SwordCue.FirstBreakableWall, "Taş bile senden çekiniyor."),
            Make(SwordCue.BossEntrance, "Kalkanı büyük. Egodan mı acaba?"),
            Make(SwordCue.BossSecondPhase, "Öfkesi arttı. Ne kadar nazik."),
            Make(SwordCue.BossDefeated, "Düştü. Şimdi çıkışa, rahip."),
            Make(SwordCue.FirstLaunchSuccess, "Uçuşun fena değil, John.")
        };

        public void EnsureCombatCues()
        {
            if (GetCue(SwordCue.HitLanded) != null && GetCue(SwordCue.SwingMissed) != null) return;
            var expanded = new System.Collections.Generic.List<CueLines>(cues ?? Array.Empty<CueLines>());
            if (GetCue(SwordCue.HitLanded) == null) expanded.Add(Make(SwordCue.HitLanded, "İşte böyle. Tam kıvamında.", "Bir çizik de benden.", "Güzel vuruş. Devam et."));
            if (GetCue(SwordCue.SwingMissed) == null) expanded.Add(Make(SwordCue.SwingMissed, "Havayı kestik. Hava teşekkür etti.", "Biraz daha sola mı?", "Iskaladık. Tekrar dene."));
            if (GetCue(SwordCue.BlockedHitHint) == null) expanded.Add(Make(SwordCue.BlockedHitHint, "Kalkanın önüne vurma. Arkasına geç, sonra indir.", "Bu kalkan önden kapanıyor. Arka tarafını dene."));
            cues = expanded.ToArray();
        }

        public void EnsureStoryCues()
        {
            var expanded = new System.Collections.Generic.List<CueLines>(cues ?? Array.Empty<CueLines>());
            EnsureStoryCue(expanded, SwordCue.FirstBrute, 30, "Ağır adım. Hızlı davran, John.");
            EnsureStoryCue(expanded, SwordCue.FirstBanshee, 30, "Bu ses yaşayan birine ait değil.");
            EnsureStoryCue(expanded, SwordCue.FirstBloodAcolyte, 30, "Lazzaro'nun müritleri. Ne hoş.");
            EnsureStoryCue(expanded, SwordCue.FirstBreakableWall, 20, "Taş bile senden çekiniyor.");
            EnsureStoryCue(expanded, SwordCue.FirstLaunchSuccess, 25, "Uçuşun fena değil, John.");
            EnsureStoryCue(expanded, SwordCue.BossEntrance, 80, "Kalkanı büyük. Egodan mı acaba?");
            EnsureStoryCue(expanded, SwordCue.BossSecondPhase, 90, "Öfkesi arttı. Ne kadar nazik.");
            EnsureStoryCue(expanded, SwordCue.BossDefeated, 100, "Düştü. Şimdi çıkışa, rahip.");
            EnsureStoryCue(expanded, SwordCue.BlockedHitHint, 60, "Kalkanın önüne vurma. Arkasına geç, sonra indir.");
            EnsureStoryCue(expanded, SwordCue.FirstThrow, 0, "Hadi bakalım, kolunu savur.");
            cues = expanded.ToArray();
            GetCue(SwordCue.BlockedHitHint).maxRepeats = Mathf.Max(1, shieldHintLimit);
            var idle = GetCue(SwordCue.Idle);
            globalCooldown = 6f;
            idleSeconds = 45f;
            ConfigureCue(SwordCue.Death, 1f, 45f, 0, SwordCueGroup.None);
            ConfigureCue(SwordCue.Respawn, 0.35f, 60f, 0, SwordCueGroup.None);
            ConfigureCue(SwordCue.Idle, 1f, 90f, 0, SwordCueGroup.None);
            ConfigureCue(SwordCue.HitLanded, 0.12f, 0f, 0, SwordCueGroup.Combat);
            ConfigureCue(SwordCue.SwingMissed, 0.12f, 0f, 0, SwordCueGroup.Combat);
            ConfigureCue(SwordCue.Launch, 1f, 0f, 0, SwordCueGroup.None);
            var launch = GetCue(SwordCue.Launch);
            if (launch != null) launch.priority = 0;
            ConfigureCue(SwordCue.Stick, 0.10f, 0f, 0, SwordCueGroup.Hook);
            ConfigureCue(SwordCue.ChainLaunch, 0.10f, 0f, 0, SwordCueGroup.Hook);
            ConfigureCue(SwordCue.Miss, 0.10f, 0f, 0, SwordCueGroup.Hook);
            ConfigureCue(SwordCue.BlockedHitHint, 1f, shieldHintCooldown, shieldHintLimit, SwordCueGroup.None);
            ConfigureCue(SwordCue.FirstThrow, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.FirstBrute, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.FirstBanshee, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.FirstBloodAcolyte, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.FirstBreakableWall, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.FirstLaunchSuccess, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.BossEntrance, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.BossSecondPhase, 1f, 0f, 1, SwordCueGroup.None);
            ConfigureCue(SwordCue.BossDefeated, 1f, 0f, 1, SwordCueGroup.None);
            if (idle != null && idle.lines != null && idle.lines.Length > 0)
                idle.lines = new[] { "Mola mı? Benim de keskinliğim dinlensin.", "Hareketsizliğin etkileyici.", "Bir yere mi gidiyorduk?", "Biraz uzun mola oldu. Düşündüğün mü?", "Dinlendik. Şimdi şu kapıya." };
        }

        void ConfigureCue(SwordCue cue, float chance, float cooldown, int maxRepeats, SwordCueGroup group)
        {
            var entry = GetCue(cue);
            if (entry == null) return;
            entry.chance = chance;
            entry.cooldown = cooldown;
            entry.maxRepeats = maxRepeats;
            entry.group = group;
        }

        void EnsureStoryCue(System.Collections.Generic.List<CueLines> entries, SwordCue cue, int priority, params string[] lines)
        {
            var entry = GetCue(cue);
            if (entry == null)
            {
                entry = Make(cue, lines);
                entries.Add(entry);
            }
            entry.priority = priority;
            entry.maxRepeats = 1;
            entry.cooldown = 0f;
        }

        static CueLines Make(SwordCue cue, params string[] lines) => new CueLines { cue = cue, lines = lines, chance = 1f, cooldown = 0f };
    }
}
