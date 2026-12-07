using UnityEngine;

namespace Game.Combat
{
    [System.Serializable]
    public class ComboStep
    {
        [Tooltip("Yer klibindeki HIT öncesi kare sayısı.")] public int startupFrames = 0;
        [Tooltip("Yer klibindeki hasar kareleri. Genellikle bir HIT karesi.")] public int activeFrames = 1;
        [Tooltip("Yer klibindeki HIT sonrası toparlanma kareleri.")] public int recoveryFrames = 0;
        [Tooltip("Yer saldırı klibinin kare hızı.")] [Min(1f)] public float clipFps = 12f;
        [Tooltip("Yer klibinin kare hızı çarpanı.")] [Min(0.1f)] public float playbackSpeed = 1f;
        [Tooltip("Yerde sıradaki saldırıya geçişin başlayacağı toparlanma karesi; -1 cancel kapalı, 0 toparlanma başlangıcıdır.")] public int cancelFrame = -1;
        [Tooltip("Hazırlık süresi, saniye. Ö: oynayarak ayarlanacak.")] public float windup = 0.04f;
        [Tooltip("Aktif hasar penceresi, saniye. Ö: oynayarak ayarlanacak.")] public float active = 0.12f;
        [Tooltip("Toparlanma süresi, saniye. Ö: oynayarak ayarlanacak.")] public float recovery = 0.14f;
        [Tooltip("Savuruş yayı, derece. Ö: oynayarak ayarlanacak.")] public float arcDegrees = 105f;
        [Tooltip("Vuruş hasarı. Ö: oynayarak ayarlanacak.")] public float damage = 1f;
        [Tooltip("Geri itme dürtüsü. Ö: oynayarak ayarlanacak.")] public float knockback = 7f;
        [Tooltip("Geri itme yönüne eklenecek yukarı bileşen. Ö: oynayarak ayarlanacak.")] public float knockbackUpBias = 0.15f;
        [Tooltip("Vuruştaki ortak donma süresi, saniye. Ö: oynayarak ayarlanacak.")] public float hitstop = 0.055f;
        [Tooltip("Kurbanın sersemletme süresi, saniye. Ö: oynayarak ayarlanacak.")] public float stun = 0.18f;
    }
}
