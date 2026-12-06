using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Game.Hook;

namespace Game.Input
{
    // Celeste Player.cs (MIT, (c) 2018 Noel Berry) uyarlaması; bkz. tools/reference/celeste/LICENSE
    /// <summary>
    /// Klavye + fare girdisi. Update'te okur, basışları zaman damgasıyla tamponlar;
    /// FixedUpdate'teki sistemler Consume* ile tüketir. Tuş atamaları bu dosyadadır.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        InputAction move, jump, down, throwHook, attack, point, look, mouseDelta, gamepadActivity;
        HookAimTuning aimTuning;

        double jumpPressedAt = double.NegativeInfinity;
        double jumpActionPressedAt = double.NegativeInfinity;
        double throwPressedAt = double.NegativeInfinity;
        double attackPressedAt = double.NegativeInfinity;
        bool throwTestTriggered;
        Vector2 lastAimDirection = Vector2.right;
        Vector2 gamepadLook;
        public enum AimDevice { Mouse, Gamepad }
        public AimDevice CurrentAimDevice { get; private set; } = AimDevice.Mouse;

        /// <summary>-1..1 yatay girdi.</summary>
        public float MoveX { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool DownHeld { get; private set; }
        /// <summary>İmlecin ekran konumu (piksel).</summary>
        public Vector2 PointerScreen { get; private set; }
        public Vector2 Look { get; private set; }
        Vector2? pointerWorldOverride;
        float? moveXOverride;
        bool? jumpHeldOverride;
        bool? downHeldOverride;

        /// <summary>Testlerde fare konumunu kamera girdisinden bağımsız belirler.</summary>
        public void SetPointerWorldOverride(Vector2? worldPoint) => pointerWorldOverride = worldPoint;
        /// <summary>Testlerde yatay hareket girdisini belirler.</summary>
        public void SetMoveXOverride(float? value) => moveXOverride = value;
        public void SetJumpHeldOverride(bool? value) => jumpHeldOverride = value;
        public void SetDownHeldOverride(bool? value) => downHeldOverride = value;
        public void TriggerJumpForTest() { jumpPressedAt = Now; jumpActionPressedAt = Now; }
        /// <summary>PlayMode probe'larında kanca atışını gerçek FixedUpdate akışından geçirir.</summary>
        public void TriggerThrowForTest() => throwTestTriggered = true;
        /// <summary>PlayMode testlerinde saldırı basışını tamponlar.</summary>
        public void TriggerAttackForTest() => attackPressedAt = Now;

        /// <summary>Menü kapanırken çağrılır: menüdeki tıklama ve tuşlar saldırı, kanca veya zıplama olarak kalmasın.</summary>
        public void ClearBuffers()
        {
            jumpPressedAt = double.NegativeInfinity;
            jumpActionPressedAt = double.NegativeInfinity;
            throwPressedAt = double.NegativeInfinity;
            attackPressedAt = double.NegativeInfinity;
            throwTestTriggered = false;
        }

        /// <summary>Basışlar ve tüketim aynı saatle ölçülür; Update ile FixedUpdate arasında kayma olmaz.</summary>
        static double Now => Time.realtimeSinceStartupAsDouble;

        void Awake()
        {
            aimTuning = Resources.Load<HookAimTuning>("HookAimTuning");
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");

            jump = new InputAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Keyboard>/w");

            down = new InputAction("Down", InputActionType.Button);
            down.AddBinding("<Keyboard>/s");
            down.AddBinding("<Keyboard>/downArrow");

            throwHook = new InputAction("ThrowHook", InputActionType.Button, "<Mouse>/rightButton");
            attack = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            point = new InputAction("Point", InputActionType.Value, "<Pointer>/position");
            look = new InputAction("Look", InputActionType.Value);
            look.AddBinding("<Gamepad>/rightStick");
            mouseDelta = new InputAction("MouseDelta", InputActionType.Value, "<Mouse>/delta");
            gamepadActivity = new InputAction("GamepadActivity", InputActionType.Button, "<Gamepad>/button*");
            look.performed += OnGamepadLook;
            look.canceled += OnGamepadLook;
            mouseDelta.performed += OnMouseDelta;
            gamepadActivity.performed += OnGamepadButton;
            attack.performed += OnMouseButton;
            throwHook.performed += OnMouseButton;
        }

        void OnEnable()
        {
            move.Enable(); jump.Enable(); down.Enable(); throwHook.Enable(); attack.Enable(); point.Enable();
            look.Enable(); mouseDelta.Enable(); gamepadActivity.Enable();
        }

        void OnDisable()
        {
            move.Disable(); jump.Disable(); down.Disable(); throwHook.Disable(); attack.Disable(); point.Disable();
            look.Disable(); mouseDelta.Disable(); gamepadActivity.Disable();
        }

        void OnDestroy()
        {
            move.Dispose(); jump.Dispose(); down.Dispose(); throwHook.Dispose(); attack.Dispose(); point.Dispose();
            look.Dispose(); mouseDelta.Dispose(); gamepadActivity.Dispose();
        }

        void Update()
        {
            MoveX = Mathf.Clamp(moveXOverride ?? move.ReadValue<float>(), -1f, 1f);
            JumpHeld = jumpHeldOverride ?? jump.IsPressed();
            DownHeld = downHeldOverride ?? down.IsPressed();
            PointerScreen = point.ReadValue<Vector2>();
            Look = CurrentAimDevice == AimDevice.Gamepad ? gamepadLook : Vector2.zero;

            if (jump.WasPressedThisFrame()) { jumpPressedAt = Now; jumpActionPressedAt = Now; }
            if (throwHook.WasPressedThisFrame()) throwPressedAt = Now;
            if (attack.WasPressedThisFrame()) attackPressedAt = Now;
        }

        void OnGamepadLook(InputAction.CallbackContext context)
        {
            if (!(context.control.device is Gamepad) || aimTuning == null) return;
            if (!(context.control is Vector2Control stick)) return;
            var value = stick.ReadUnprocessedValue();
            gamepadLook = value;
            if (value.magnitude <= aimTuning.stickDeadzoneInner) return;
            CurrentAimDevice = AimDevice.Gamepad;
            lastAimDirection = value.normalized;
        }

        void OnMouseDelta(InputAction.CallbackContext context)
        {
            if (!(context.control.device is Mouse) || aimTuning == null) return;
            if (context.ReadValue<Vector2>().sqrMagnitude <= aimTuning.mouseDeltaSwitchThresholdSqr) return;
            CurrentAimDevice = AimDevice.Mouse;
        }

        void OnGamepadButton(InputAction.CallbackContext context)
        {
            if (context.control.device is Gamepad) CurrentAimDevice = AimDevice.Gamepad;
        }

        void OnMouseButton(InputAction.CallbackContext context)
        {
            if (context.control.device is Mouse) CurrentAimDevice = AimDevice.Mouse;
        }

        /// <summary>Son bufferSeconds içinde zıplamaya basıldıysa true döner ve basışı harcar.</summary>
        public bool ConsumeJump(float bufferSeconds) => Consume(ref jumpPressedAt, bufferSeconds);
        public bool ConsumeJumpForAction(float bufferSeconds, double pressedAfter)
        {
            if (jumpActionPressedAt < pressedAfter || Now - jumpActionPressedAt > bufferSeconds) return false;
            jumpActionPressedAt = double.NegativeInfinity;
            return true;
        }
        public bool HasJumpActionAfter(double pressedAfter, float bufferSeconds) =>
            jumpActionPressedAt >= pressedAfter && Now - jumpActionPressedAt <= bufferSeconds;
        public void ConsumeJumpAction() => jumpActionPressedAt = double.NegativeInfinity;
        public bool ConsumeThrow(float bufferSeconds)
        {
            if (!throwTestTriggered) return Consume(ref throwPressedAt, bufferSeconds);
            throwTestTriggered = false;
            return true;
        }
        public bool ConsumeAttack(float bufferSeconds) => Consume(ref attackPressedAt, bufferSeconds);
        public bool HasBufferedAttack(float bufferSeconds) => Now - attackPressedAt <= bufferSeconds;

        /// <summary>Harcamadan bakar.</summary>
        public bool HasBufferedJump(float bufferSeconds) => Now - jumpPressedAt <= bufferSeconds;

        public Vector2 PointerWorld(Camera cam)
        {
            if (pointerWorldOverride.HasValue) return pointerWorldOverride.Value;
            if (cam == null) return Vector2.zero;
            var p = new Vector3(PointerScreen.x, PointerScreen.y, -cam.transform.position.z);
            return cam.ScreenToWorldPoint(p);
        }

        public Vector2 AimWorld(Camera cam, Vector2 shoulder, Game.Hook.HookAimTuning tuning)
        {
            if (pointerWorldOverride.HasValue) return pointerWorldOverride.Value;
            if (tuning == null) return PointerWorld(cam);
            if (CurrentAimDevice == AimDevice.Gamepad)
            {
                var stick = Game.Hook.HookAimMath.ScaleRadialDeadzone(Look,
                    tuning.stickDeadzoneInner, tuning.stickDeadzoneOuter);
                lastAimDirection = Game.Hook.HookAimMath.PreserveDirection(stick, lastAimDirection);
                return Game.Hook.HookAimMath.GamepadAimPoint(shoulder, lastAimDirection, tuning.aimRadius);
            }
            return PointerWorld(cam);
        }

        static bool Consume(ref double pressedAt, float bufferSeconds)
        {
            if (Now - pressedAt > bufferSeconds) return false;
            pressedAt = double.NegativeInfinity;
            return true;
        }
    }
}
