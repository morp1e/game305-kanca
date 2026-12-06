using UnityEngine;
using Game.Visual;
namespace Game.Enemies
{
    /// <summary>Düşman davranışı ve başlangıç ayarları.</summary>
    [CreateAssetMenu(menuName = "Kanca/Dusman/Enemy Definition", fileName = "EnemyDef_")]
    public class EnemyDefinition : ScriptableObject
    {
        [Tooltip("Bu düşmanın animasyon seti. Boşsa gri kutu görünümü kullanılır.")] public SpriteAnimSet visualSet;
        [Tooltip("Set varken Telegraph sırasında uygulanacak renk etkisi. Sıfır kapatır.")] [Range(0f, 1f)] public float telegraphTintStrength;
        [Tooltip("Ölüm klibi yoksa veya bitmezse görselin açık kalacağı süre, s.")] [Min(0f)] public float deathHoldSeconds = .6f;
        [Tooltip("Maksimum can. Ö: oynayarak ayarlanacak.")] public float maxHealth = 2f;
        [Tooltip("Devriye hızı, u/s. Ö: oynayarak ayarlanacak.")] public float moveSpeed = 2f;
        [Tooltip("Takip veya saldırı hızı, u/s. Ö: oynayarak ayarlanacak.")] public float chaseSpeed = 5f;
        [Tooltip("Devriye merkezinden uzaklık, u. Ö: oynayarak ayarlanacak.")] public float patrolRange = 2f;
        [Tooltip("Devriye yönü değiştikten sonra beklenecek süre, s.")] [Min(0f)] public float turnPause = .35f;
        [Tooltip("En kısa hareketli devriye segmenti, u.")] [Min(0.01f)] public float minPatrolSegment = 1f;
        [Tooltip("Segment ucunda yön değiştirince beklenecek en kısa süre, s.")] [Min(0f)] public float patrolEndDwell = .6f;
        [Tooltip("Devriye yön değişimleri arasındaki en kısa süre, s.")] [Min(0.01f)] public float minTurnInterval = 1f;
        [Tooltip("Sıfır ve çok kısa devriye menzillerini nöbetçi sayma eşiği, u.")] [Min(0f)] public float stationaryPatrolRangeThreshold = .05f;
        [Tooltip("Zemin ve duvar ölçüm adımı, u.")] [Min(0.01f)] public float patrolProbeStep = .2f;
        [Tooltip("Devriye uç noktasına varış payı, u.")] [Min(0.001f)] public float patrolArrivalEpsilon = .06f;
        [Tooltip("Sonda zeminin düşey mesafesi, u.")] [Min(0.01f)] public float patrolGroundProbeDistance = .5f;
        [Tooltip("Sonda duvar mesafesi, u.")] [Min(0.01f)] public float patrolWallProbeDistance = .2f;
        [Tooltip("Yatay sonda başlangıç payı, u.")] [Min(0f)] public float patrolWallInset = .03f;
        [Tooltip("Zemin sondası kenar payı, u.")] [Min(0f)] public float patrolGroundInset = .05f;
        [Tooltip("Zemin sonda kutusunun en düşük genişliği, u.")] [Min(0f)] public float probeMinWidth = .08f;
        [Tooltip("Gövde genişliğine oranlı sonda genişliği.")] [Min(0f)] public float probeWidthRatio = .1f;
        [Tooltip("Sonda kutusunun yüksekliği, u.")] [Min(0.001f)] public float probeHeight = .02f;
        [Tooltip("Nöbetçi uçlarını yeniden ölçme aralığı, s.")] [Min(0.01f)] public float reprobeInterval = .4f;
        [Tooltip("Algılama yönü için ön yarıçap, u.")] [Min(0f)] public float detectionRadius = 6f;
        [Tooltip("Arkadan algılama yarıçapı, u.")] [Min(0f)] public float rearDetectionRadius = 2f;
        [Tooltip("Algılamadan önceki tepki gecikmesi, s.")] [Min(0f)] public float reactionDelay = .08f;
        [Tooltip("Görüş kaybı toleransı, s.")] [Min(0f)] public float loseGrace = .5f;
        [Tooltip("Son görülen konum hafızası, s.")] [Min(0f)] public float memoryDuration = 3f;
        [Tooltip("Devriye evinden izin verilen takip uzaklığı, u.")] [Min(0f)] public float leashDistance = 10f;
        [Tooltip("Return sırasında tekrar kovalama öncesi bekleme, s.")] [Min(0f)] public float reengageCooldown = .75f;
        [Tooltip("Chase ilerleme gözcüsünün bakış süresi, s.")] [Min(0f)] public float stuckTime = 1f;
        [Tooltip("StuckTime içinde gereken en küçük yatay ilerleme, u.")] [Min(0f)] public float stuckMinProgress = .1f;
        [Tooltip("Saldırı havuzundan kullanılacak jeton ağırlığı.")] [Min(1)] public int attackTokenCost = 1;
        [Tooltip("Brute oyuncu arkasına geçtiğinde dönüş gecikmesi, s.")] [Min(0f)] public float turnAroundDelay = .35f;
        [Tooltip("Flyer collider cast temas payı, u.")] [Min(0f)] public float flyerCastSkin = .02f;
        [Tooltip("Flyer Return hareketi bu süre ilerleyemezse home'a ulaşıldı sayılır, s.")] [Min(0f)] public float flyerReturnBlockedTimeout = .75f;
        [Tooltip("Algı ve zemin sorgularında kullanılacak katmanlar.")] public LayerMask groundLayers;
        [Tooltip("Hedefi bırakma uzaklığı, u. Ö: oynayarak ayarlanacak.")] public float loseTargetRadius = 9f;
        [Tooltip("Son görülen konuma varınca etrafa bakınma süresi, s. Ö: oynayarak ayarlanacak.")] [Min(0f)] public float searchDuration = 2f;
        [Tooltip("Arama hedefinde varılmış sayılacak uzaklık, u. Ö: oynayarak ayarlanacak.")] [Min(0f)] public float searchArrivalTolerance = .1f;
        [Tooltip("Arama sırasında bakış yönünü değiştirme aralığı, s. Ö: oynayarak ayarlanacak.")] [Min(0.01f)] public float lookInterval = .5f;
        [Tooltip("Saldırı sırası beklerken hedefle korunacak uzaklık, u. Ö: oynayarak ayarlanacak.")] [Min(0f)] public float preferredSpacing = 3.5f;
        [Tooltip("Saldırı sırası beklerken tercih edilen uzaklık çevresindeki pay, u. Ö: oynayarak ayarlanacak.")] [Min(0f)] public float spacingTolerance = .25f;
        [Tooltip("Saldırı sırası beklerken yaklaşma ve uzaklaşma hızı, u/s. Ö: oynayarak ayarlanacak.")] [Min(0f)] public float waitMoveSpeed = .75f;
        [Tooltip("Saldırı sırası için yeniden deneme aralığı, s. Ö: oynayarak ayarlanacak.")] [Min(0.01f)] public float attackTokenRetryInterval = .25f;
        [Tooltip("Saldırı telegraph süresi, s. Ö: oynayarak ayarlanacak.")] public float telegraphDuration = .4f;
        [Tooltip("Saldırı süresi, s. Ö: oynayarak ayarlanacak.")] public float attackDuration = .8f;
        [Tooltip("Toparlanma süresi, s. Ö: oynayarak ayarlanacak.")] public float recoverDuration = 1f;
        [Tooltip("Saldırılar arası bekleme, s. Ö: oynayarak ayarlanacak.")] public float attackCooldown = 1f;
        [Tooltip("Temas hasarı. Ö: oynayarak ayarlanacak.")] public float contactDamage = 1f;
        [Tooltip("Özel saldırı hasarı. Ö: oynayarak ayarlanacak.")] public float attackDamage = 1f;
        [Tooltip("Hasar sersemletmesi, s. Hollow Knight Tiktik 0,5 s. Ö: oynayarak ayarlanacak.")] public float hurtStunDuration = .5f;
        [Tooltip("Sersemken geri itme hızının sönme ivmesi, u/s². Ö: oynayarak ayarlanacak.")] public float hurtDeceleration = 40f;
        [Range(0f, 1f), Tooltip("Geri itme direnci. Ö: oynayarak ayarlanacak.")] public float knockbackResistance;
        [Tooltip("Yerçekimi ölçeği. Ö: oynayarak ayarlanacak.")] public float gravityScale = 3f;
        [Tooltip("Kalkan yay açısı. Sıfır kalkanı kapatır. Ö: oynayarak ayarlanacak.")] public float shieldArcDegrees;
        [Tooltip("Mermi tanımı. Ö: oynayarak ayarlanacak.")] public ProjectileDefinition projectile;
        [Tooltip("Hasar parlaması. Ö: oynayarak ayarlanacak.")] public Color hitFlashColor = Color.white;
        [Tooltip("Hasar parlaması süresi, s. Ö: oynayarak ayarlanacak.")] public float hitFlashDuration = .12f;
        [Tooltip("Telegraph rengi. Ö: oynayarak ayarlanacak.")] public Color telegraphColor = Color.yellow;
        [Tooltip("Oyuncu yeniden doğunca bu düşmanı sıfırla. Ö: oynayarak ayarlanacak.")] public bool resetOnPlayerRespawn = true;
        [Tooltip("Walker saldırı menzili, u.")] [Min(0f)] public float attackRange = 4f;
        [Tooltip("Walker çok yakınken geri adım eşiği, u.")] [Min(0f)] public float tooCloseDistance = 1.2f;
        [Tooltip("Walker takip hızı çarpanı.")] [Min(0f)] public float chaseSpeedMultiplier = 1.3f;
        [Tooltip("Walker geri adım süresi, s.")] [Min(0f)] public float backstepDuration = .25f;
        [Tooltip("Walker geri adım hızı, u/s.")] [Min(0f)] public float backstepSpeed = 2f;
        [Tooltip("Walker saldırı öncesi bekleme süresi, s.")] [Min(0f)] public float noticeWaitDuration = .15f;
        [Tooltip("Walker zaman sapması oranı.")] [Range(0f, 1f)] public float timingVariation = .2f;
        [Tooltip("Walker saldırıda hedefi geçme payı, u.")] [Min(0f)] public float attackOvershoot = .25f;
        [Tooltip("Spitter oyuncu bu uzaklığın içinde kaçmaya başlar, u.")] [Min(0f)] public float fleeRadius = 3f;
        [Tooltip("Spitter kaçış hızı, u/s.")] [Min(0f)] public float retreatSpeed = 2f;
        [Tooltip("Spitter blink uzaklığı, u.")] [Min(0f)] public float blinkDistance = 5f;
        [Tooltip("Spitter blink bekleme süresi, s.")] [Min(0f)] public float blinkCooldown = 4f;
        [Tooltip("Spitter blink hazırlık süresi, s.")] [Min(0f)] public float blinkPreparationDuration = .25f;
        [Tooltip("Spitter blink zemin aramasının başlangıç yüksekliği, u.")] [Min(0f)] public float blinkGroundSearchHeight = 6f;
        [Tooltip("Spitter blink zemin arama derinliği, u.")] [Min(0f)] public float blinkGroundSearchDepth = 12f;
        [Tooltip("Spitter blink başarısız olduğunda itme gücü.")] [Min(0f)] public float pushKnockback = 8f;
        [Tooltip("Spitter blink hazırlık rengi.")] public Color blinkPreparationColor = new Color(1f, .85f, .25f);
        [Tooltip("Uçan düşmanın süzülme genliği, u. Ö: oynayarak ayarlanacak.")] public float hoverAmplitude = .35f;
        [Tooltip("Uçan düşmanın süzülme frekansı, Hz. Ö: oynayarak ayarlanacak.")] public float hoverFrequency = 1.5f;
        [Tooltip("Saldırı kutusu boyutu, u. Ö: oynayarak ayarlanacak.")] public Vector2 attackBoxSize = new Vector2(2f, 1.5f);
        [Tooltip("Saldırı kutusunun düşman merkezinden ileri uzaklığı, u. Ö: oynayarak ayarlanacak.")] public float attackBoxForward = 1f;

        void OnValidate()
        {
            detectionRadius = Mathf.Max(0f, detectionRadius);
            rearDetectionRadius = Mathf.Clamp(rearDetectionRadius, 0f, detectionRadius);
            loseTargetRadius = Mathf.Max(detectionRadius, loseTargetRadius);
            minPatrolSegment = Mathf.Max(.01f, minPatrolSegment);
            patrolEndDwell = Mathf.Max(0f, patrolEndDwell);
            minTurnInterval = Mathf.Max(.01f, minTurnInterval);
            stationaryPatrolRangeThreshold = Mathf.Max(0f, stationaryPatrolRangeThreshold);
            patrolProbeStep = Mathf.Max(.01f, patrolProbeStep);
            patrolArrivalEpsilon = Mathf.Max(.001f, patrolArrivalEpsilon);
            patrolGroundProbeDistance = Mathf.Max(.01f, patrolGroundProbeDistance);
            patrolWallProbeDistance = Mathf.Max(.01f, patrolWallProbeDistance);
            patrolWallInset = Mathf.Max(0f, patrolWallInset);
            patrolGroundInset = Mathf.Max(0f, patrolGroundInset);
            probeMinWidth = Mathf.Max(0f, probeMinWidth);
            probeWidthRatio = Mathf.Max(0f, probeWidthRatio);
            probeHeight = Mathf.Max(.001f, probeHeight);
            reprobeInterval = Mathf.Max(.01f, reprobeInterval);
            reactionDelay = Mathf.Max(0f, reactionDelay);
            loseGrace = Mathf.Max(0f, loseGrace);
            memoryDuration = Mathf.Max(0f, memoryDuration);
            leashDistance = Mathf.Max(0f, leashDistance);
            reengageCooldown = Mathf.Max(0f, reengageCooldown);
            stuckTime = Mathf.Max(0f, stuckTime);
            stuckMinProgress = Mathf.Max(0f, stuckMinProgress);
            attackTokenCost = Mathf.Max(1, attackTokenCost);
            turnAroundDelay = Mathf.Max(0f, turnAroundDelay);
            flyerCastSkin = Mathf.Max(0f, flyerCastSkin);
            flyerReturnBlockedTimeout = Mathf.Max(0f, flyerReturnBlockedTimeout);
        }
    }
}
