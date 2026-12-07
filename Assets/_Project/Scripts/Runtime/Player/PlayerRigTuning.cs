using UnityEngine;

namespace Game.Player
{
    /// <summary>Oyuncu gövde ve kol görsellerinin ayarları.</summary>
    [CreateAssetMenu(menuName = "Kanca/Tuning/Player Rig", fileName = "PlayerRigTuning")]
    public class PlayerRigTuning : ScriptableObject
    {
        [Tooltip("Ö: Gövde merkezine göre ön omuz ofseti, sağa bakarken.")] public Vector2 frontShoulderOffset = new Vector2(0.0933333f, 0.28f);
        [Tooltip("Ö: Gövde merkezine göre arka omuz ofseti, sağa bakarken.")] public Vector2 backShoulderOffset = new Vector2(-0.0933333f, 0.16f);
        [Tooltip("Ö: Omuzdan el ucuna kol uzunluğu, unit.")] [Min(0f)] public float armLength = 0.5833333f;
        [Tooltip("Ö: Kol açısının yumuşama hızı, 1/s. Sıfır anlık döner.")] [Min(0f)] public float armRotationSmoothing = 0f;
        [Tooltip("Ö: Kol açısı adımı. Sıfır serbest dönüş, 22.5 = 16 yön, 45 = 8 yön.")] [Range(0f, 360f)] public float angleSnapDegrees = 0f;
        [Tooltip("Ö: Gövde merkezi çevresinde bakış yönünün değişmediği yarıçap, unit.")] [Min(0f)] public float facingDeadZone = 0.15f;
        [Tooltip("Ö: Bu açı içinde kılıç kolunun dinlenme açısı, derece.")] public float swordRestAngle = 0f;
        [Tooltip("Ö: Animasyonlu oyuncu gövdesine göre kanca el ucunun konum farkı, unit.")] public Vector2 hookHandOffset = new Vector2(0f, -0.4f);

        [Header("Kılıç dinlenme pozu (animasyonlu gövde)")]
        [Tooltip("Ö: Saldırı yokken kılıç imleci izlemez, John'un ön elinde aşağı-ileri tutulur.")] public bool swordRestPose = true;
        [Tooltip("Ö: Dinlenmede kılıç kabzasının gövde merkezine göre yeri, sağa bakarken, unit. John'un çizili ön eli.")] public Vector2 swordRestHand = new Vector2(0.28f, 0.528f);
        [Tooltip("Ö: Dinlenmede bıçağın dünya açısı, sağa bakarken, derece. Eksi aşağı-ileri.")] [Range(-90f, 90f)] public float swordRestBladeAngle = -55f;
        [Tooltip("Ö: Savuruşta bıçak bakış yönüne göre bu açıdan yukarıdaysa gövdenin arkasında çizilir (baş üstü hazırlık), derece.")] [Range(0f, 180f)] public float swordBehindBodyAboveDegrees = 40f;

        [Header("Kanca çekişi görsel pozu")]
        [Tooltip("John'un çekiş sprite'larının sağa doğru çizilmiş iç açısı, derece.")] [Range(0f, 60f)] public float pullSpriteLeanDegrees = 40f;
        [Tooltip("İp yönüne hizalanmak için izin verilen en yüksek ek yatış, derece.")] [Range(0f, 90f)] public float maxPullLeanDegrees = 90f;
        [Tooltip("Tam çekiş hızındaki en yüksek dikey esneme oranı.")] [Range(0f, 0.25f)] public float maxPullStretch = 0f;
        [Tooltip("Esnerken genişliğin azalacağı oran.")] [Range(0f, 0.2f)] public float maxPullHorizontalSquash = 0f;
        [Tooltip("Çekiş pozu ve toparlanmanın yumuşama süresi, saniye.")] [Min(0.01f)] public float pullPoseSmoothTime = 0.08f;
        [Tooltip("En yüksek esnemenin karşılık geldiği hız, unit/s.")] [Min(0.01f)] public float pullPoseMaxSpeed = 30f;
        [Tooltip("Kancadan bırakırken bırakış karesinin süresi, saniye.")] [Min(0f)] public float pullReleaseDuration = 0.12f;
    }
}
