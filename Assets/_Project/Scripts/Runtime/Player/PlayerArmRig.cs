using Game.Input;
using Game.Hook;
using Game.Visual;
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
        [SerializeField] GrappleHook hook;
        [SerializeField] Camera aimCamera;
        [SerializeField] SpriteSocketSet socketSet;
        [SerializeField] Transform shoulderAimSocket;
        [SerializeField, Tooltip("Animasyonlu gövde seti atanmışsa kanca el ucuna tuning ofsetini uygula.")] bool useHookHandOffset;
        PlayerMotor motor;

        float? swordOverride;
        float hookAngle;
        float swordAngle;
        bool initialized;
        bool attackFacingLocked;
        int attackFacing;

        public int Facing { get; private set; } = 1;
        public PlayerRigTuning Tuning => tuning;
        public Transform SwordArmPivot => swordArmPivot;
        public Transform HookHandTip => hookArmPivot != null ? hookArmPivot.Find("HandTip") : null;
        public Transform SwordHandTip => swordArmPivot != null ? swordArmPivot.Find("HandTip") : null;
        public Transform ShoulderAimSocket => shoulderAimSocket;
        public SpriteSocketSet SocketSet => socketSet;

        public bool TryGetCurrentSwordAngle(out float angle)
        {
            angle = 0f;
            SpriteRenderer renderer = bodySprite != null ? bodySprite.GetComponent<SpriteRenderer>() : null;
            if (renderer == null || renderer.sprite == null || socketSet == null ||
                !PlayerAnimDriver.TrySourceFrameIndex(renderer.sprite.name, out int frame) ||
                !socketSet.TryGetSwordAngleDegrees(frame, out float localAngle, out _)) return false;
            angle = SpriteSocketSet.MirrorSwordAngle(localAngle, Facing);
            return true;
        }

        void Update()
        {
            if (motor == null) motor = GetComponentInParent<PlayerMotor>();
            ApplyCurrentSpriteSockets();
            if (tuning == null || input == null || aimCamera == null || hookArmPivot == null || swordArmPivot == null) return;
            if (hook == null) hook = GetComponentInParent<GrappleHook>();
            Vector2 cursor = hook != null ? hook.AimPoint : input.PointerWorld(aimCamera);
            Vector2 center = aimCenter != null ? (Vector2)aimCenter.position :
                bodySprite != null ? (Vector2)bodySprite.position : (Vector2)transform.position;
            int aimFacing = ArmAimMath.Facing(center, cursor, tuning.facingDeadZone, Facing);
            Facing = attackFacingLocked ? attackFacing : ResolveFacing(aimFacing, motor != null && motor.IsWallSliding,
                motor != null ? motor.WallSlideDirection : 0);
            SpriteRenderer bodyRenderer = bodySprite != null ? bodySprite.GetComponent<SpriteRenderer>() : null;
            int sourceFrame = bodyRenderer != null && bodyRenderer.sprite != null &&
                PlayerAnimDriver.TrySourceFrameIndex(bodyRenderer.sprite.name, out int parsedFrame) ? parsedFrame : -1;
            Vector3 socketShoulder = default;
            bool hasShoulder = socketSet != null && bodyRenderer != null &&
                socketSet.TryGetWorldPosition(sourceFrame, "shoulder", bodyRenderer.sprite, bodyRenderer.transform,
                    bodyRenderer.flipX, out socketShoulder);
            Vector2 shoulder = hasShoulder ? (Vector2)socketShoulder : Shoulder(center, tuning.backShoulderOffset);
            if (shoulderAimSocket != null) shoulderAimSocket.position = shoulder;
            hookArmPivot.position = shoulder;
            swordArmPivot.position = hasShoulder ? shoulder : Shoulder(center, tuning.frontShoulderOffset);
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
            PlaceSocketHand(bodyRenderer, sourceFrame, "hook_hand", HookHandTip);
            Transform swordHand = SwordHandTip;
            if (swordResting)
            {
                // Dinlenme: kabza John'un çizili ön elinde, bıçak aşağı-ileri; imleç kılıcı başın üstüne kaldırmaz,
                // bıçak ucu zemine gömülmez.
                Vector2 shoulderOrigin = swordArmPivot.position;
                Vector2 hand = center + new Vector2(tuning.swordRestHand.x * Facing, tuning.swordRestHand.y);
                float armWorld = ArmAimMath.Angle(shoulderOrigin, hand);
                swordArmPivot.rotation = Quaternion.Euler(0f, 0f, armWorld);
                if (swordHand != null)
                {
                    swordHand.localPosition = Vector3.right * Vector2.Distance(shoulderOrigin, hand);
                    float bladeWorld = Facing > 0 ? tuning.swordRestBladeAngle : ArmAimMath.MirrorAngle(tuning.swordRestBladeAngle);
                    swordHand.localRotation = Quaternion.Euler(0f, 0f, RestBladeLocalAngle(armWorld, bladeWorld, Facing));
                }
            }
            else
            {
                swordArmPivot.rotation = Quaternion.Euler(0f, 0f, swordAngle);
                ResetSwordHand();
                PlaceSocketHand(bodyRenderer, sourceFrame, "sword_grip", swordHand);
            }
            initialized = true;
            SetSorting();
            SortBlade(swordResting ? (float?)null : swordWorld);
        }

        public static int ResolveFacing(int aimFacing, bool isWallSliding, int wallDirection) =>
            isWallSliding && wallDirection != 0 ? (wallDirection < 0 ? -1 : 1) : (aimFacing < 0 ? -1 : 1);

        public void SetFacingForAttack(int facing)
        {
            attackFacing = facing < 0 ? -1 : 1;
            attackFacingLocked = true;
            Facing = attackFacing;
        }

        public void ReleaseAttackFacing() => attackFacingLocked = false;

        void LateUpdate()
        {
            ApplyCurrentSpriteSockets();
        }

        public void ApplyCurrentSpriteSockets()
        {
            if (socketSet == null || bodySprite == null) return;
            SpriteRenderer bodyRenderer = bodySprite.GetComponent<SpriteRenderer>();
            if (bodyRenderer == null || bodyRenderer.sprite == null ||
                !PlayerAnimDriver.TrySourceFrameIndex(bodyRenderer.sprite.name, out int frame)) return;
            bool flip = bodyRenderer.flipX;
            if (shoulderAimSocket != null && socketSet.TryGetWorldPosition(frame, "shoulder", bodyRenderer.sprite,
                    bodyRenderer.transform, flip, out Vector3 shoulder)) shoulderAimSocket.position = shoulder;
            PlaceSocketHand(bodyRenderer, frame, "hook_hand", HookHandTip);
            PlaceSocketHand(bodyRenderer, frame, "sword_grip", SwordHandTip);
        }

        void PlaceSocketHand(SpriteRenderer bodyRenderer, int frame, string socketName, Transform hand)
        {
            if (hand == null || socketSet == null || bodyRenderer == null || bodyRenderer.sprite == null) return;
            if (socketSet.TryGetWorldPosition(frame, socketName, bodyRenderer.sprite, bodyRenderer.transform,
                    bodyRenderer.flipX, out Vector3 world)) hand.position = world;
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
            hand.position = worldHand;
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
