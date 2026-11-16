using System.Reflection;
using Game.Player;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class PlayerExternalKnockbackTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject playerObject;
        PlayerMovementTuning movementTuning;

        [TearDown]
        public void Cleanup()
        {
            if (playerObject != null) Object.DestroyImmediate(playerObject);
            if (movementTuning != null) Object.DestroyImmediate(movementTuning);
        }

        [Test]
        public void ExternalKnockbackChangesVelocityWhilePlayerIsInvulnerable()
        {
            playerObject = new GameObject("Player");
            playerObject.SetActive(false);
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<BoxCollider2D>();
            PlayerMotor motor = playerObject.AddComponent<PlayerMotor>();
            PlayerHealth health = playerObject.AddComponent<PlayerHealth>();
            movementTuning = ScriptableObject.CreateInstance<PlayerMovementTuning>();
            typeof(PlayerMotor).GetField("tuning", PrivateInstance).SetValue(motor, movementTuning);

            playerObject.SetActive(true);
            health.DebugInvulnerable = true;
            Vector2 pushVelocity = new Vector2(-5f, 2f);

            health.ApplyKnockback(pushVelocity);

            Assert.That(motor.Velocity, Is.EqualTo(pushVelocity));
            Assert.That(health.CurrentHealth, Is.EqualTo(1f));
        }
    }
}
