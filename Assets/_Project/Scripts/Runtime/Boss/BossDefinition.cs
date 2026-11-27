using UnityEngine;

namespace Game.Boss
{
    public enum BossBehaviorPolicy { IdleSelect, PatrolNoticeChase }
    public enum BossShieldPolicy { Breakable, AttachedGuard }

    [CreateAssetMenu(menuName = "Kanca/Boss/Definition", fileName = "BossDefinition")]
    public class BossDefinition : ScriptableObject
    {
        [Tooltip("Dövüş başlığında görünen ad.")] public string displayName = "Zincirli Bekçi";
        [Tooltip("Başlangıç canı. Ö: oynayarak ayarlanacak.")] public float maxHealth = 24f;
        [Tooltip("Dövüş başlangıç animasyonu süresi, s.")] public float introDuration = 1f;
        [Tooltip("Fazlar, artan sırayla.")] public BossPhase[] phases;
        [Tooltip("Boss hareket ve seçim örüntüsü.")] public BossBehaviorPolicy behaviorPolicy;
        [Tooltip("Kalkanın davranış politikası.")] public BossShieldPolicy shieldPolicy;
        [Tooltip("Devriye hızı, u/s.")] public float patrolSpeed = 1.5f;
        [Tooltip("Takip hızı, u/s.")] public float chaseSpeed = 2f;
        [Tooltip("Devriye merkezinden en fazla uzaklık, u.")] public float patrolHalfRange = 4f;
        [Tooltip("Oyuncunun fark edilme mesafesi, u.")] public float noticeRange = 8f;
        [Tooltip("Notice süresi, s.")] public float noticeDuration = 0.35f;
        [Tooltip("Saldırı seçimine geçiş mesafesi, u.")] public float attackSelectRange = 2.8f;
        [Tooltip("Darbe geldiğinde ön kalkanın açısı, derece.")] public float guardArcDegrees = 120f;
        [Tooltip("Arkadan kombo için gereken isabet sayısı.")] public int rearComboHits = 6;
        [Tooltip("Kombo isabetleri arasındaki en uzun süre, s.")] public float comboWindow = 2f;
        [Tooltip("Kombo sendelemesi, s.")] public float comboStagger = 1f;
        [Tooltip("Kalkan sökme sendelemesi, s.")] public float shieldStagger = 1.6f;
        [Tooltip("Kalkanın yuvaya dönme süresi, s.")] public float shieldRewind = 0.5f;
        [Tooltip("Gövde temas hasarı.")] public float contactDamage = 1f;
        [Tooltip("Yenilgi olayından oyun sonuna kadar geçen süre, s.")] public float victoryDelay = 2.5f;
        [Tooltip("Kirişin kancalanamaz kaldığı süre, s. Ö: oynayarak ayarlanacak.")] public float beamNonHookableDuration = 3f;
        [Tooltip("Boss gövdesi collider boyutu. Sprite boyutu fiziği değiştirmez.")] public Vector2 bodySize = new Vector2(3f, 3f);
        [Tooltip("Görselde isteğe bağlı kullanılacak renk tonu.")] public Color bossTint = Color.white;
        [Tooltip("Saldırı uyarısında kullanılan düşman telegraph tonu.")] public Color telegraphColor = Color.yellow;
        [Range(0f, 1f), Tooltip("Telegraph renk karışım gücü.")] public float telegraphTintStrength = 0.65f;
        [Tooltip("Açıksa bossTint görsel rengini belirler. Varsayılan kapalıdır.")] public bool useBossTint;
    }
}
