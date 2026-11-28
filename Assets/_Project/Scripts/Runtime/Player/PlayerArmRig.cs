using Game.Input;
using UnityEngine;

namespace Game.Player
{
    /// <summary>Gövdeye göre iki kolu fareye yöneltir. Kol sprite'ları +X yönünde çizilir.</summary>
    public class PlayerArmRig : MonoBehaviour
    {
        [SerializeField] PlayerRigTuning tuning;
        [SerializeField] Transform bodySprite;
        [SerializeField] Transform aimCenter;
        [SerializeField] Transform hookArmPivot;
        [SerializeField] Transform swordArmPivot;
        [SerializeField] PlayerInputReader input;
        [SerializeField] Camera aimCamera;
        [SerializeField, Tooltip("Animasyonlu gövde seti atanmışsa kanca el ucuna tuning ofsetini uygula.")] bool useHookHandOffset;

        float? swordOverride;
        float hookAngle;
        float swordAngle;
        bool initialized;

        public int Facing { get; private set; } = 1;
        public PlayerRigTuning Tuning => tuning;
        public Transform SwordArmPivot => swordArmPivot;
        public Transform HookHandTip => hookArmPivot != null ? hookArmPivot.Find("HandTip") : null;
        public Transform SwordHandTip => swordArmPivot != null ? swordArmPivot.Find("HandTip") : null;

        void Update()
        {
            if (tuning == null || input == null || aimCamera == null || hookArmPivot == null || swordArmPivot == null) return;
            Vector2 cursor = input.PointerWorld(aimCamera);
            Vector2 center = aimCenter != null ? (Vector2)aimCenter.position :
                bodySprite != null ? (Vector2)bodySprite.position : (Vector2)transform.position;
            Facing = ArmAimMath.Facing(center, cursor, tuning.facingDeadZone, Facing);
            hookArmPivot.position = Shoulder(center, tuning.backShoulderOffset);
            swordArmPivot.position = Shoulder(center, tuning.frontShoulderOffset);
            if (useHookHandOffset)
            {
                Transform hookHandTip = HookHandTip;
                if (hookHandTip != null)
                    hookHandTip.localPosition = Vector3.right * tuning.armLength + (Vector3)tuning.hookHandOffset;
            }
            // Sola bakarken Y aynalanır: dönüş dünya açısıyla kalır, sprite baş aşağı görünmez.
            hookArmPivot.localScale = new Vector3(1f, Facing, 1f);
            swordArmPivot.localScale = new Vector3(1f, Facing, 1f);

            bool swordResting = useHookHandOffset && tuning.swordRestPose && !swordOverride.HasValue;
            float hookWorld = ArmAimMath.SnapAngle(ArmAimMath.Angle(hookArmPivot.position, cursor), tuning.angleSnapDegrees);
            float swordWorld = swordOverride ?? ArmAimMath.Angle(swordArmPivot.position, cursor);
            if (!swordOverride.HasValue && Mathf.Abs(cursor.x - center.x) <= tuning.facingDeadZone)
                swordWorld = Facing > 0 ? tuning.swordRestAngle : ArmAimMath.MirrorAngle(tuning.swordRestAngle);
            swordWorld = ArmAimMath.SnapAngle(swordWorld, tuning.angleSnapDegrees);
            hookAngle = LocalAngle(hookWorld);
            swordAngle = LocalAngle(swordWorld);
            if (initialized)
            {
                float alpha = tuning.armRotationSmoothing <= 0f ? 1f : 1f - Mathf.Exp(-tuning.armRotationSmoothing * Time.deltaTime);
                hookAngle = Mathf.LerpAngle(hookArmPivot.eulerAngles.z, hookAngle, alpha);
                if (!swordOverride.HasValue) swordAngle = Mathf.LerpAngle(swordArmPivot.eulerAngles.z, swordAngle, alpha);
            }
            hookArmPivot.rotation = Quaternion.Euler(0f, 0f, hookAngle);
            Transform swordHand = SwordHandTip;
            if (swordResting)
            {
                // Dinlenme: kabza John'un çizili ön elinde, bıçak aşağı-ileri; imleç kılıcı başın üstüne kaldırmaz,
                // bıçak ucu zemine gömülmez.
                Vector2 shoulder = swordArmPivot.position;
                Vector2 hand = center + new Vector2(tuning.swordRestHand.x * Facing, tuning.swordRestHand.y);
                float armWorld = ArmAimMath.Angle(shoulder, hand);
                swordArmPivot.rotation = Quaternion.Euler(0f, 0f, armWorld);
                if (swordHand != null)
                {
                    swordHand.localPosition = Vector3.right * Vector2.Distance(shoulder, hand);
                    float bladeWorld = Facing > 0 ? tuning.swordRestBladeAngle : ArmAimMath.MirrorAngle(tuning.swordRestBladeAngle);
                    swordHand.localRotation = Quaternion.Euler(0f, 0f, RestBladeLocalAngle(armWorld, bladeWorld, Facing));
                }
            }
            else
            {
                swordArmPivot.rotation = Quaternion.Euler(0f, 0f, swordAngle);
                ResetSwordHand();
            }
            initialized = true;
            SetSorting();
            SortBlade(swordResting ? (float?)null : swordWorld);
        }

        public void SetSwordArmOverride(float? angle)
        {
            swordOverride = angle;
            // Savuruş başlarken el ucu hemen kol boyuna döner: vuruş izi ve yay aynı yarıçapı kullanır.
            if (angle.HasValue) ResetSwordHand();
        }

        /// <summary>Places Nero's hilt at the hand painted into John's current attack frame.</summary>
        public void SetSwordHandWorldPose(Vector2 worldHand, float bladeWorldAngle, int facing)
        {
            Transform hand = SwordHandTip;
            if (hand == null || swordArmPivot == null) return;
            hand.localPosition = swordArmPivot.InverseTransformPoint(worldHand);
            float mirroredDelta = Mathf.DeltaAngle(swordArmPivot.eulerAngles.z, bladeWorldAngle) * (facing < 0 ? -1f : 1f);
            hand.localRotation = Quaternion.Euler(0f, 0f, mirroredDelta);
        }

        public void ClearSwordHandWorldPose() => ResetSwordHand();

        void ResetSwordHand()
        {
            Transform swordHand = SwordHandTip;
            if (swordHand == null || tuning == null) return;
            swordHand.localPosition = Vector3.right * tuning.armLength;
            swordHand.localRotation = Quaternion.identity;
        }

        /// <summary>Kol pivotu Y'de Facing ile aynalanır; çocuğun yerel dönüşü bu aynada ters işler.</summary>
        public static float RestBladeLocalAngle(float armWorld, float bladeWorld, int facing) =>
            Mathf.DeltaAngle(armWorld, bladeWorld) * (facing < 0 ? -1f : 1f);

        /// <summary>Bıçak çizim sırası: dinlenmede elde (gövde önü, 2); savuruşta baş üstündeyse gövde arkası (0).</summary>
        public static int BladeSortingOrder(float? swingWorldAngle, int facing, float behindAboveDegrees)
        {
            if (!swingWorldAngle.HasValue) return 2;
            float relative = facing < 0 ? ArmAimMath.MirrorAngle(swingWorldAngle.Value) : swingWorldAngle.Value;
            return Mathf.DeltaAngle(0f, relative) > behindAboveDegrees ? 0 : 2;
        }

        void SortBlade(float? swingWorld)
        {
            Transform swordHand = SwordHandTip;
            if (swordHand == null) return;
            var blade = swordHand.GetComponent<SpriteRenderer>();
            if (blade != null) blade.sortingOrder = BladeSortingOrder(swingWorld, Facing, tuning.swordBehindBodyAboveDegrees);
        }

        Vector2 Shoulder(Vector2 center, Vector2 offset) => center + new Vector2(offset.x * Facing, offset.y);
        static float LocalAngle(float worldAngle) => worldAngle;

        void SetSorting()
        {
            var hookRenderer = hookArmPivot.GetComponentInChildren<SpriteRenderer>();
            var swordRenderer = swordArmPivot.GetComponentInChildren<SpriteRenderer>();
            var bodyRenderer = bodySprite != null ? bodySprite.GetComponent<SpriteRenderer>() : null;
            if (Facing > 0) { Sort(hookRenderer, 0); Sort(bodyRenderer, 1); Sort(swordRenderer, 2); }
            else { Sort(swordRenderer, 0); Sort(bodyRenderer, 1); Sort(hookRenderer, 2); }
        }

        static void Sort(SpriteRenderer renderer, int order) { if (renderer != null) renderer.sortingOrder = order; }
    }
}
