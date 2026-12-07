using System.Collections;
using Game.Input;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class PlayerInputReaderDeviceTests : InputTestFixture
    {
        GameObject readerObject;

        [UnityTest]
        public IEnumerator ReboundJumpTriggersAndSurvivesJsonSaveLoad()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            readerObject = new GameObject("ReboundInputReader");
            var reader = readerObject.AddComponent<PlayerInputReader>();
            yield return null;
            var jump = PlayerActions.FindPlayerAction("Jump");
            int spaceBinding = -1;
            for (int i = 0; i < jump.bindings.Count; i++)
                if (jump.bindings[i].effectivePath == "<Keyboard>/space") { spaceBinding = i; break; }
            Assert.That(spaceBinding, Is.GreaterThanOrEqualTo(0));

            jump.ApplyBindingOverride(spaceBinding, "<Keyboard>/k");
            PlayerActions.SaveOverrides();
            jump.Enable();
            Press(keyboard.kKey);
            yield return null;
            Assert.That(reader.HasBufferedJump(0.5f), Is.True, "yeni tuş Jump aksiyonunu tetiklemeli");

            string saved = PlayerActions.Asset.SaveBindingOverridesAsJson();
            jump.RemoveAllBindingOverrides();
            Assert.That(jump.bindings[spaceBinding].effectivePath, Is.EqualTo("<Keyboard>/space"));
            PlayerActions.Asset.LoadBindingOverridesFromJson(saved);
            Assert.That(jump.bindings[spaceBinding].effectivePath, Is.EqualTo("<Keyboard>/k"));
        }

        [Test]
        public void RebindingToAnotherActionsKeyReportsConflict()
        {
            var pause = PlayerActions.FindPlayerAction("Pause");
            int index = -1;
            for (int i = 0; i < pause.bindings.Count; i++)
                if (pause.bindings[i].effectivePath == "<Keyboard>/escape") { index = i; break; }
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            pause.ApplyBindingOverride(index, "<Keyboard>/space");
            Assert.That(ControlBindingSettings.HasBindingConflict(PlayerActions.Asset, pause, index), Is.True);
            pause.RemoveBindingOverride(index);
        }

        [Test]
        public void ControlPromptUsesLastSelectedDeviceBindings()
        {
            var prompt = new GameObject("Prompt").AddComponent<ControlPrompt>();
            string keyboard = prompt.BuildText(PlayerInputReader.AimDevice.Mouse);
            string gamepad = prompt.BuildText(PlayerInputReader.AimDevice.Gamepad);
            Assert.That(keyboard, Is.Not.EqualTo(gamepad));
            Assert.That(keyboard, Does.Contain("Kanca"));
            Assert.That(keyboard, Does.Contain("Sol tık"));
            string keyboardSign = ControlPrompt.ReplaceKnownBindings("Sağ tık: kanca", PlayerInputReader.AimDevice.Mouse);
            string gamepadSign = ControlPrompt.ReplaceKnownBindings("Sağ tık: kanca", PlayerInputReader.AimDevice.Gamepad);
            Assert.That(keyboardSign, Is.Not.EqualTo(gamepadSign));
            Assert.That(keyboardSign, Does.Contain("Sağ tık"));
            Assert.That(keyboardSign, Does.Not.Contain("RMB"));
            Object.DestroyImmediate(prompt.gameObject);
        }

        [UnityTest]
        public IEnumerator MouseAndGamepadSwitchByTheControlThatProducedInput()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            readerObject = new GameObject("InputDeviceReaderTest");
            var reader = readerObject.AddComponent<PlayerInputReader>();
            yield return null;

            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Mouse),
                "bağlı olması tek başına gamepad moduna geçirmemeli");

            Set(mouse.delta, new Vector2(0.6f, 0f));
            yield return null;
            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Mouse),
                "gamepad bağlıyken fare delta fare modunu seçmeli");

            Set(gamepad.rightStick, new Vector2(0.1f, 0f));
            yield return null;
            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Mouse),
                "deadzone içindeki sağ çubuk cihaz değiştirmemeli");

            Set(gamepad.rightStick, new Vector2(0.2f, 0f));
            yield return null;
            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Gamepad),
                "deadzone dışındaki sağ çubuk gamepad moduna geçirmeli");

            Set(mouse.delta, new Vector2(0.4f, 0f));
            yield return null;
            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Gamepad),
                "tuning eşiğinin altındaki fare delta cihaz değiştirmemeli");

            Set(mouse.delta, new Vector2(0.6f, 0f));
            yield return null;
            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Mouse),
                "fare hareketi gamepad modundan fareye geri dönmeli");

            Press(gamepad.buttonSouth);
            yield return null;
            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Gamepad),
                "gamepad tuşu gamepad moduna geçirmeli");

            Press(mouse.leftButton);
            yield return null;
            Assert.That(reader.CurrentAimDevice, Is.EqualTo(PlayerInputReader.AimDevice.Mouse),
                "fare tıklaması fare moduna dönmeli");
        }

        [TearDown]
        public override void TearDown()
        {
            PlayerActions.ResetOverrides();
            if (readerObject != null) Object.DestroyImmediate(readerObject);
            readerObject = null;
            base.TearDown();
        }
    }
}
