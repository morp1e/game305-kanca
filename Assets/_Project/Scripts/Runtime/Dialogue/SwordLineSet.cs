using System;
using UnityEngine;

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
        }

        [Tooltip("Olaylar ve replikleri.")]
        [SerializeField] CueLines[] cues = CreateDefaults();
        [Tooltip("İki replik arasındaki en kısa süre (s). Kaynak: Ö.")]
        [Min(0f)] public float globalCooldown = 1.5f;
        [Tooltip("Balonun sabit görünme süresi (s). Kaynak: Ö.")]
        [Min(0f)] public float displayBaseSeconds = 0.8f;
        [Tooltip("Her karakter için gösterim süresi (s). Kaynak: Ö.")]
        [Min(0f)] public float displaySecondsPerCharacter = 0.035f;
        [Tooltip("Daktilo efektinin hızı (karakter/s). Kaynak: Ö.")]
        [Min(1f)] public float charactersPerSecond = 28f;
        [Tooltip("Oyuncu bu süre hareketsiz kalınca Idle bir kez söylenir (s). Kaynak: Ö.")]
        [Min(0f)] public float idleSeconds = 8f;
        [Tooltip("Kalkan ipucu tekrarından önce beklenecek süre (s).")]
        [Min(0f)] public float shieldHintCooldown = 20f;
        [Tooltip("Bölüm boyunca söylenebilecek kalkan ipucu sayısı.")]
        [Min(0)] public int shieldHintLimit = 3;
        [Tooltip("Son fırlamadan sonra bu sürede saplanırsa zincir sayılır (s). Kaynak: Ö.")]
        [Min(0f)] public float chainWindow = 1.2f;
        [Tooltip("Oyuncu hareket sayılma eşiği (u). Kaynak: Ö.")]
        [Min(0f)] public float movementThreshold = 0.01f;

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
            cues = expanded.ToArray();
            GetCue(SwordCue.BlockedHitHint).maxRepeats = Mathf.Max(1, shieldHintLimit);
            var idle = GetCue(SwordCue.Idle);
            if (idle != null && idle.lines != null && idle.lines.Length > 0)
                idle.lines = new[] { "Mola mı? Benim de keskinliğim dinlensin.", "Hareketsizliğin etkileyici.", "Bir yere mi gidiyorduk?", "Biraz uzun mola oldu. Düşündüğün mü?", "Dinlendik. Şimdi şu kapıya." };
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
