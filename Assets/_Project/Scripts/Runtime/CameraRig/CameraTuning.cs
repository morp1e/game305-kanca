using UnityEngine;

namespace Game.CameraRig
{
    /// <summary>Kamera ve sarsıntı ayarları. Alanlar Lane D (kamera) tarafından doldurulacak.</summary>
    [CreateAssetMenu(menuName = "Kanca/Tuning/Camera", fileName = "CameraTuning")]
    public class CameraTuning : ScriptableObject
    {
        [Tooltip("Travma saniyede ne kadar azalır. Kaynak: Ö.")]
        [SerializeField, Min(0f)] float traumaDecay = 1f;
        [Tooltip("Travma sarsıntı eğrisinin üssü. Kaynak: E.")]
        [SerializeField, Min(0.01f)] float shakeExponent = 2f;
        [Tooltip("En yüksek konum sarsıntısı, unit. Kaynak: Ö.")]
        [SerializeField, Min(0f)] float maxShakeOffset = 0.5f;
        [Tooltip("En yüksek açı sarsıntısı, derece. Kaynak: E/Ö.")]
        [SerializeField, Min(0f)] float maxShakeAngle = 3f;
        [Tooltip("Perlin gürültüsünün frekansı, Hz. Kaynak: Ö.")]
        [SerializeField, Min(0f)] float noiseFrequency = 25f;
        [Tooltip("Yönlü vuruşun süresi, saniye. Kaynak: C.")]
        [SerializeField, Min(0.001f)] float directionalKickDuration = 0.2f;
        [Tooltip("Yönlü vuruşun en yüksek konumu, unit. Kaynak: Ö.")]
        [SerializeField, Min(0f)] float directionalKickStrength = 0.15f;
        [Tooltip("Son kamera konumunu piksel ızgarasına oturtur. Kaynak: Ö.")]
        [SerializeField] bool snapShakeToPixels = true;
        [Header("Takip")]
        [Tooltip("Yönlü bakışın en yüksek mesafesi, unit.")]
        [SerializeField, Min(0f)] float lookAheadDistance = 1.25f;
        [Tooltip("Bu yatay hızda yönlü bakış tam mesafeye ulaşır, unit/s.")]
        [SerializeField, Min(0.01f)] float lookAheadFullSpeed = 8f;
        [Tooltip("Yönlü bakışın yumuşama hızı, 1/s.")]
        [SerializeField, Min(0f)] float lookAheadResponse = 5f;
        [Tooltip("Dikey ölü bölgenin yarı yüksekliği, unit.")]
        [SerializeField, Min(0f)] float verticalDeadZone = 1.25f;
        [Tooltip("Düşerken kameranın baktığı en düşük ek mesafe, unit.")]
        [SerializeField, Min(0f)] float fallLookDistance = 2f;
        [Tooltip("Düşüş bakışının tam mesafeye ulaştığı hız, unit/s.")]
        [SerializeField, Min(0.01f)] float fallLookFullSpeed = 12f;
        [Tooltip("Kanca çekişinde çekiş yönüne eklenen bakış mesafesi, unit.")]
        [SerializeField, Min(0f)] float hookLookAheadDistance = 0.5f;
        [Tooltip("Boss arena kamerasına geçiş süresi, saniye.")]
        [SerializeField, Min(0f)] float arenaBlendDuration = 0.65f;
        [Tooltip("Yatay kamera ölü bölgesinin ekran genişliğine oranı.")]
        [SerializeField, Range(0f, 1f)] float horizontalDeadZone = 0.15f;
        [Tooltip("Takip merkezi ve sarsıntı için piksel başına unit.")]
        [SerializeField, Min(1)] int pixelsPerUnit = 16;

        public float TraumaDecay => traumaDecay;
        public float ShakeExponent => shakeExponent;
        public float MaxShakeOffset => maxShakeOffset;
        public float MaxShakeAngle => maxShakeAngle;
        public float NoiseFrequency => noiseFrequency;
        public float DirectionalKickDuration => directionalKickDuration;
        public float DirectionalKickStrength => directionalKickStrength;
        public bool SnapShakeToPixels => snapShakeToPixels;
        public float LookAheadDistance => lookAheadDistance;
        public float LookAheadFullSpeed => lookAheadFullSpeed;
        public float LookAheadResponse => lookAheadResponse;
        public float VerticalDeadZone => verticalDeadZone;
        public float FallLookDistance => fallLookDistance;
        public float FallLookFullSpeed => fallLookFullSpeed;
        public float HookLookAheadDistance => hookLookAheadDistance;
        public float ArenaBlendDuration => arenaBlendDuration;
        public float HorizontalDeadZone => horizontalDeadZone;
        public int PixelsPerUnit => pixelsPerUnit;
    }
}
