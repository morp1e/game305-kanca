using UnityEngine;

namespace Game.Combat
{
    [CreateAssetMenu(menuName = "Kanca/Tuning/Sword", fileName = "SwordTuning")]
    public class SwordTuning : ScriptableObject
    {
        [Tooltip("Hava saldırı yolunun korunmuş süre tabanlı adımları.")] public ComboStep[] comboSteps = { new ComboStep(), new ComboStep { arcDegrees = 110f }, new ComboStep { windup = 0.05f, active = 0.16f, recovery = 0.24f, arcDegrees = 145f, damage = 2f, knockback = 11f, knockbackUpBias = 0.2f, hitstop = 0.1f, stun = 0.32f } };
        [Tooltip("Saldırı başına sabit kare verisi ve bağımsız hitbox tanımları.")] public AttackDefinition[] groundAttacks;
        [Tooltip("Yukarı, aşağı pogo ve havada yan saldırı tanımları.")] public AttackDefinition[] directionalAttacks;
        [Tooltip("Toparlanma bittikten sonra sıradaki basışın kabul edildiği süre, saniye.")] [Min(0f)] public float lingerWindow = 0.3f;
        [Tooltip("Üçüncü saldırı sonrası yeni zincire izin verilmeden önceki kilit, saniye.")] [Min(0f)] public float finisherLockout = 0.2f;
        [Tooltip("Saldırı durumu geçişlerini hata ayıklama günlüğüne yazar.")] public bool logCombatState;
        [Tooltip("Yerdeki vuruşların klip karelerine bağlı saldırı verisi.")] public ComboStep[] groundComboSteps =
        {
            new ComboStep { startupFrames = 3, activeFrames = 1, recoveryFrames = 4, playbackSpeed = 1.7f, cancelFrame = 0 },
            new ComboStep { startupFrames = 0, activeFrames = 1, recoveryFrames = 3, playbackSpeed = 1f, cancelFrame = 0, arcDegrees = 110f },
            new ComboStep { startupFrames = 4, activeFrames = 1, recoveryFrames = 3, playbackSpeed = 2.3f, cancelFrame = -1, arcDegrees = 145f, damage = 2f, knockback = 11f, knockbackUpBias = 0.2f, hitstop = 0.1f, stun = 0.32f }
        };
        [Tooltip("Kılıç sprite'ının görsel ölçeği; kapsül uzunluğu opak piksellerden türetilir. Ö: oynayarak ayarlanacak.")] public float bladeVisualScale = 0.46666667f;
        [Tooltip("Opak bıçak ucuna eklenecek hasar payı oranı. Ö: oynayarak ayarlanacak.")] [Range(0f, 0.1f)] public float bladeHitboxMarginFraction = 0.05f;
        [Tooltip("Vuruş ölçüsü için kılıç sprite'ı; görsel fabrikası atar.")] public Sprite bladeSprite;
        [Tooltip("Hasar kapsülünün yarıçapı, birim. Ö: oynayarak ayarlanacak.")] public float bladeRadius = 0.12f;
        [Tooltip("Süpürme hitbox'ındaki en büyük açı adımı, derece. Ö: oynayarak ayarlanacak.")] public float maxSweepStepDegrees = 4f;
        [Tooltip("Savuruşun görünür hazırlık geri çekilmesi, derece. Ö: oynayarak ayarlanacak.")] public float windupPullbackDegrees = 8f;
        [Tooltip("Kurbanın beyaz flaş süresi, saniye. Ö: oynayarak ayarlanacak.")] public float hitFlashDuration = 0.12f;
        [Tooltip("Hitstop sarsıntısının sprite üzerindeki en yüksek mesafesi, birim. Ö: oynayarak ayarlanacak.")] public float hitShakeDistance = 0.035f;
        [Tooltip("Saldırı basışının saklanacağı süre, saniye.")] [Min(0f)] public float inputBuffer = 0.23f;
        [Tooltip("Nişan yardımının hedef arama menzili, birim. Ö: oynayarak ayarlanacak.")] public float aimAssistRange = 2.2f;
        [Tooltip("Nişan yardımı konisinin yarı açısı, derece; sıfır kapatır. Ö: oynayarak ayarlanacak.")] public float aimAssistDegrees = 12f;
        [Tooltip("Kılıç hitbox'ının taradığı katmanlar. Varsayılan Enemy ve Default. Ö: oynayarak ayarlanacak.")] public LayerMask hitLayers = (1 << 10) | 1;
        [Tooltip("Nişan yardımı görüş hattını kesen katmanlar. Varsayılan Ground, kancalanabilir katmanlar eklenebilir. Ö: oynayarak ayarlanacak.")] public LayerMask aimAssistBlockingLayers = 1 << 6;
        [Tooltip("Prosedürel hilalin rengi. Ö: oynayarak ayarlanacak.")] public Color smearColor = new Color(1f, 0.88f, 0.52f, 0.8f);
        [Tooltip("Prosedürel hilalin kalınlığı, birim. Ö: oynayarak ayarlanacak.")] public float smearThickness = 0.12f;
        [Tooltip("Hilalin aktif pencere sonundaki sönme süresi, saniye. Ö: oynayarak ayarlanacak.")] public float smearFadeSeconds = 0.05f;
        [Tooltip("Sprite savuruş animasyon karelerinin süresi, saniye. Ö: oynayarak ayarlanacak.")] public float spriteFrameSeconds = 0.035f;
        [Tooltip("Kılıç kıvılcığının ömrü, saniye. Ö: oynayarak ayarlanacak.")] public float sparkLifetime = 0.18f;
        [Tooltip("Kıvılcık parçacıklarının boyutu. Ö: oynayarak ayarlanacak.")] public float sparkSize = 0.08f;
        [Tooltip("Kıvılcık parçacıklarının başlangıç hızı. Ö: oynayarak ayarlanacak.")] public float sparkSpeed = 2f;
        [Tooltip("Kılıç isabet parçacıklarının URP 2D malzemesi. Ö: kurucu oluşturur.")] public Material sparkMaterial;
        [Tooltip("Normal isabetteki parçacık sayısı. Ö: oynayarak ayarlanacak.")] public int sparkCount = 7;
        [Tooltip("Bitiriş ve öldürme isabetindeki parçacık sayısı. Ö: oynayarak ayarlanacak.")] public int finisherSparkCount = 12;
        [Tooltip("Öldürücü vuruş sonrası yavaşlama süresi, saniye. Ö: oynayarak ayarlanacak.")] public float killSlowDuration = 0.25f;
        [Tooltip("Öldürücü vuruş sonrası zaman ölçeği. Ö: oynayarak ayarlanacak.")] [Range(0.05f, 1f)] public float killSlowScale = 0.35f;
        [Tooltip("Ortak hitstop sırasındaki zaman ölçeği. Ö: oynayarak ayarlanacak.")] [Range(0.01f, 0.2f)] public float hitstopScale = 0.05f;
        [Tooltip("Vuruştaki kamera travması, 0-1. Ö: oynayarak ayarlanacak.")] [Range(0f, 1f)] public float traumaOnHit = 0.2f;
        [Tooltip("Vuruş kamerası tepkisinin büyüklüğü, 0-1. Ö: oynayarak ayarlanacak.")] [Range(0f, 1f)] public float cameraKick = 0.15f;
        [Tooltip("Adım 1 savuruş sesi. Ö: oynayarak ayarlanacak.")] public AudioClip slash1Audio;
        [Tooltip("Adım 2 savuruş sesi. Ö: oynayarak ayarlanacak.")] public AudioClip slash2Audio;
        [Tooltip("Adım 3 savuruş sesi. Ö: oynayarak ayarlanacak.")] public AudioClip slash3Audio;
        [Tooltip("Normal isabet sesi. Ö: oynayarak ayarlanacak.")] public AudioClip hitAudio;
        [Tooltip("Bitiriş isabet sesi. Ö: oynayarak ayarlanacak.")] public AudioClip finisherHitAudio;
        [Tooltip("Kanca çekişi sonrası fırlama vuruşu fırsatı, saniye. Ö: oynayarak ayarlanacak.")] public float launchStrikeWindow = 0.45f;
        [Tooltip("Fırlama vuruşu hasar çarpanı. Ö: oynayarak ayarlanacak.")] public float launchStrikeDamageMultiplier = 1.5f;
        [Tooltip("Fırlama vuruşunun ek hitstop süresi, saniye. Ö: oynayarak ayarlanacak.")] public float launchStrikeHitstopBonus = 0.035f;
        [Tooltip("Fırlama vuruşunun ek sersemletme süresi, saniye. Ö: oynayarak ayarlanacak.")] public float launchStrikeStunBonus = 0.08f;
        [Tooltip("Fırlama vuruşu geri itme çarpanı. Ö: oynayarak ayarlanacak.")] public float launchStrikeKnockbackMultiplier = 1.5f;
        [Tooltip("Fırlama vuruşu kamera travması çarpanı. Ö: oynayarak ayarlanacak.")] public float launchStrikeTraumaMultiplier = 1.5f;
        [Tooltip("Fırlama vuruşu kamera itkisi çarpanı. Ö: oynayarak ayarlanacak.")] public float launchStrikeCameraKickMultiplier = 1.5f;
        [Tooltip("Fırlama vuruşu kıvılcık rengi. Ö: oynayarak ayarlanacak.")] public Color launchStrikeSparkColor = new Color(1f, 0.48f, 0.16f, 1f);
        [Tooltip("Öldürme sesi. Ö: oynayarak ayarlanacak.")] public AudioClip killAudio;

        public float BladeHitboxLength(float capsuleRadius)
        {
            // Prefab-less test/runtime tuning instances use the documented 3-unit reference blade scale.
            // Production assigns bladeSprite in PropsVisualFactory and always measures its opaque alpha edge.
            if (bladeSprite == null) return Mathf.Max(0f, bladeVisualScale) * 3f;
            return SwordBladeGeometry.HitboxLength(bladeSprite, bladeVisualScale, bladeHitboxMarginFraction, capsuleRadius);
        }
    }
}
