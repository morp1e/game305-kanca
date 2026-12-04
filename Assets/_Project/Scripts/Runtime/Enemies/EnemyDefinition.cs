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
        [Tooltip("Devriye yönü yeniden değişmeden önce kat edilmesi gereken yatay uzaklık, u.")] [Min(0f)] public float minTravelBetweenTurns = .25f;
        [Tooltip("Oyuncuyu fark etme uzaklığı, u. Ö: oynayarak ayarlanacak.")] public float detectionRadius = 6f;
        [Tooltip("Hedefi bırakma uzaklığı, u. Ö: oynayarak ayarlanacak.")] public float loseTargetRadius = 9f;
        [Tooltip("Görüş kesilince aramaya başlamadan önce beklenecek süre, s. Ö: oynayarak ayarlanacak.")] [Min(0f)] public float targetLostGraceDuration = .5f;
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
    }
}
