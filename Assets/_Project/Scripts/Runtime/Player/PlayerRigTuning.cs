using UnityEngine;

namespace Game.Player
{
    /// <summary>Oyuncu gövde ve kol görsellerinin ayarları.</summary>
    [CreateAssetMenu(menuName = "Kanca/Tuning/Player Rig", fileName = "PlayerRigTuning")]
    public class PlayerRigTuning : ScriptableObject
    {
        [Tooltip("Ö: Gövde merkezine göre ön omuz ofseti, sağa bakarken.")] public Vector2 frontShoulderOffset = new Vector2(0.12f, 0.35f);
        [Tooltip("Ö: Gövde merkezine göre arka omuz ofseti, sağa bakarken.")] public Vector2 backShoulderOffset = new Vector2(-0.12f, 0.2f);
        [Tooltip("Ö: Omuzdan el ucuna kol uzunluğu, unit.")] [Min(0f)] public float armLength = 0.75f;
        [Tooltip("Ö: Kol açısının yumuşama hızı, 1/s. Sıfır anlık döner.")] [Min(0f)] public float armRotationSmoothing = 0f;
        [Tooltip("Ö: Kol açısı adımı. Sıfır serbest dönüş, 22.5 = 16 yön, 45 = 8 yön.")] [Range(0f, 360f)] public float angleSnapDegrees = 0f;
        [Tooltip("Ö: Gövde merkezi çevresinde bakış yönünün değişmediği yarıçap, unit.")] [Min(0f)] public float facingDeadZone = 0.15f;
        [Tooltip("Ö: Bu açı içinde kılıç kolunun dinlenme açısı, derece.")] public float swordRestAngle = 0f;
        [Tooltip("Ö: Animasyonlu oyuncu gövdesine göre kanca el ucunun konum farkı, unit.")] public Vector2 hookHandOffset = new Vector2(0f, -0.5f);

        [Header("Kanca çekişi görsel pozu")]
        [Tooltip("John'un çekiş sprite'larının sağa doğru çizilmiş iç açısı, derece.")] [Range(0f, 60f)] public float pullSpriteLeanDegrees = 40f;
        [Tooltip("Çizilmiş pozun üstüne eklenecek en yüksek yatış, derece.")] [Range(0f, 20f)] public float maxPullLeanDegrees = 12f;
        [Tooltip("Tam çekiş hızındaki en yüksek dikey esneme oranı.")] [Range(0f, 0.25f)] public float maxPullStretch = 0.1f;
        [Tooltip("Esnerken genişliğin azalacağı oran.")] [Range(0f, 0.2f)] public float maxPullHorizontalSquash = 0.04f;
        [Tooltip("Çekiş pozu ve toparlanmanın yumuşama süresi, saniye.")] [Min(0.01f)] public float pullPoseSmoothTime = 0.08f;
        [Tooltip("En yüksek esnemenin karşılık geldiği hız, unit/s.")] [Min(0.01f)] public float pullPoseMaxSpeed = 30f;
        [Tooltip("Kancadan bırakırken bırakış karesinin süresi, saniye.")] [Min(0f)] public float pullReleaseDuration = 0.12f;
    }
}
