using Game.UI;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Game.Tests
{
    public class ControlPromptMoveDisplayTests
    {
        static InputAction CreateMove()
        {
            var action = new InputAction("Move", InputActionType.Value);
            action.AddBinding("<Gamepad>/leftStick").WithGroup("Gamepad");
            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w", "Keyboard&Mouse").With("Up", "<Keyboard>/upArrow", "Keyboard&Mouse")
                .With("Down", "<Keyboard>/s", "Keyboard&Mouse").With("Down", "<Keyboard>/downArrow", "Keyboard&Mouse")
                .With("Left", "<Keyboard>/a", "Keyboard&Mouse").With("Left", "<Keyboard>/leftArrow", "Keyboard&Mouse")
                .With("Right", "<Keyboard>/d", "Keyboard&Mouse").With("Right", "<Keyboard>/rightArrow", "Keyboard&Mouse");
            return action;
        }

        [Test]
        public void KeyboardComposite_ShowsHorizontalKeysOnly()
        {
            var action = CreateMove();
            try { Assert.That(ControlPrompt.MoveDisplay(action, "Keyboard&Mouse"), Is.EqualTo("A/D")); }
            finally { action.Dispose(); }
        }

        [Test]
        public void KeyboardComposite_FollowsRebinding()
        {
            var action = CreateMove();
            try
            {
                int left = action.bindings.IndexOf(b => b.isPartOfComposite && string.Equals(b.name, "left", System.StringComparison.OrdinalIgnoreCase));
                action.ApplyBindingOverride(left, "<Keyboard>/j");
                Assert.That(ControlPrompt.MoveDisplay(action, "Keyboard&Mouse"), Is.EqualTo("J/D"));
            }
            finally { action.Dispose(); }
        }

        [Test]
        public void Gamepad_ShowsTurkishStickName()
        {
            var action = CreateMove();
            try { Assert.That(ControlPrompt.MoveDisplay(action, "Gamepad"), Is.EqualTo("Sol çubuk")); }
            finally { action.Dispose(); }
        }

        [TestCase("<Mouse>/leftButton", "Sol tık")]
        [TestCase("<Mouse>/rightButton", "Sağ tık")]
        [TestCase("<Mouse>/middleButton", "Orta tık")]
        public void MouseBindings_ShowTurkishNames(string path, string expected)
        {
            var action = new InputAction("MouseButton", InputActionType.Button);
            action.AddBinding(path).WithGroup("Keyboard&Mouse");
            try { Assert.That(ControlPrompt.BindingDisplay(action, 0), Is.EqualTo(expected)); }
            finally { action.Dispose(); }
        }

        [Test]
        public void ReboundMouseBinding_UsesTurkishName()
        {
            var action = new InputAction("MouseButton", InputActionType.Button);
            action.AddBinding("<Mouse>/leftButton").WithGroup("Keyboard&Mouse");
            try
            {
                action.ApplyBindingOverride(0, "<Mouse>/middleButton");
                Assert.That(ControlPrompt.BindingDisplay(action, 0), Is.EqualTo("Orta tık"));
            }
            finally { action.Dispose(); }
        }
    }
}
