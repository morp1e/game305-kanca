using Game.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI
{
    /// <summary>Son kullanılan cihaza göre güncel binding metnini gösterir.</summary>
    public sealed class ControlPrompt : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] string format = "Hareket: {0}   Zıpla: {1}   Kanca: {2}   Saldırı: {3}   Duraklat: {4}";
        PlayerInputReader.AimDevice shownDevice;

        void Awake()
        {
            if (label == null) label = GetComponent<TMP_Text>();
            var map = PlayerActions.PlayerMap;
            if (map != null)
            {
                map.FindAction("KeyboardActivity", false).performed += OnKeyboard;
                map.FindAction("GamepadActivity", false).performed += OnGamepad;
                map.FindAction("Move", false).performed += OnMovement;
                map.FindAction("MouseDelta", false).performed += OnMouse;
                map.Enable();
                PlayerActions.UiMap?.Enable();
            }
            Refresh(true);
        }

        void OnDestroy()
        {
            var map = PlayerActions.PlayerMap;
            if (map == null) return;
            map.FindAction("KeyboardActivity", false).performed -= OnKeyboard;
            map.FindAction("GamepadActivity", false).performed -= OnGamepad;
            map.FindAction("Move", false).performed -= OnMovement;
            map.FindAction("MouseDelta", false).performed -= OnMouse;
        }

        void Update() => Refresh(false);

        public string BuildText(PlayerInputReader.AimDevice device)
        {
            string group = device == PlayerInputReader.AimDevice.Gamepad ? "Gamepad" : "Keyboard&Mouse";
            return string.Format(format, Display("Move", group), Display("Jump", group),
                Display("ThrowHook", group), Display("Attack", group), Display("Pause", group));
        }

        void OnKeyboard(InputAction.CallbackContext _) => PlayerInputReader.SetLastUsedControlDevice(PlayerInputReader.AimDevice.Mouse);
        void OnGamepad(InputAction.CallbackContext _) => PlayerInputReader.SetLastUsedControlDevice(PlayerInputReader.AimDevice.Gamepad);
        void OnMovement(InputAction.CallbackContext context)
        {
            if (context.control.device is Gamepad) OnGamepad(context);
            else if (context.control.device is Keyboard) OnKeyboard(context);
        }
        void OnMouse(InputAction.CallbackContext context)
        {
            if (context.ReadValue<Vector2>().sqrMagnitude > 0.0001f)
                PlayerInputReader.SetLastUsedControlDevice(PlayerInputReader.AimDevice.Mouse);
        }

        public static string ReplaceKnownBindings(string text, PlayerInputReader.AimDevice device)
        {
            string group = device == PlayerInputReader.AimDevice.Gamepad ? "Gamepad" : "Keyboard&Mouse";
            return text.Replace("A/D", Display("Move", group)).Replace("WASD", Display("Move", group))
                .Replace("Space", Display("Jump", group)).Replace("Sol tık", Display("Attack", group))
                .Replace("Sağ tık", Display("ThrowHook", group)).Replace("Esc", Display("Pause", group))
                .Replace("{ThrowHook}", Display("ThrowHook", group));
        }

        void Refresh(bool force)
        {
            var device = PlayerInputReader.LastUsedControlDevice;
            if (!force && device == shownDevice) return;
            shownDevice = device;
            if (label != null) label.text = BuildText(device);
        }

        static string Display(string actionName, string group)
        {
            var action = PlayerActions.FindPlayerAction(actionName);
            if (action == null) return "Yok";
            if (actionName == "Move" && group == "Keyboard&Mouse")
                for (int i = 0; i < action.bindings.Count; i++)
                    if (action.bindings[i].isComposite) return action.GetBindingDisplayString(i);
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (!binding.isComposite && !binding.isPartOfComposite && binding.groups.Contains(group))
                    return action.GetBindingDisplayString(i);
            }
            return "Yok";
        }
    }
}
