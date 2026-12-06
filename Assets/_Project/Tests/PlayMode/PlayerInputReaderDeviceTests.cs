using System.Collections;
using Game.Input;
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
            if (readerObject != null) Object.DestroyImmediate(readerObject);
            readerObject = null;
            base.TearDown();
        }
    }
}
