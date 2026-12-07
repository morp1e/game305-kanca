using System.Collections;
using Game.Input;
using Game.Story;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;

namespace Game.Tests.PlayMode.Story
{
    public class StoryCardFlowTests
    {
        [UnityTest]
        public IEnumerator StoryCardCanBeSkippedAndReleasesPause()
        {
            var originalScale = Time.timeScale;
            var sequence = ScriptableObject.CreateInstance<StorySequence>();
            sequence.openingCards = new[]
            {
                new StoryCard { heading = "Kart", body = "Giriş metni." }
            };
            var directorObject = new GameObject("StoryDirectorTest");
            directorObject.SetActive(false);
            var director = directorObject.AddComponent<StoryDirector>();
            typeof(StoryDirector).GetField("sequence", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(director, sequence);
            directorObject.SetActive(true);
            var show = typeof(StoryDirector).GetMethod("ShowCards", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            show.Invoke(director, new object[] { sequence.openingCards });
            yield return null;

            Assert.That(Time.timeScale, Is.Zero);
            director.SkipCards();

            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Object.Destroy(directorObject);
            Object.Destroy(sequence);
            Time.timeScale = originalScale;
        }
    }

    public sealed class StoryCardInputPlayModeTests : InputTestFixture
    {
        [UnityTest]
        public IEnumerator EscapeClosesStoryWithoutOpeningPauseOrLeakingOnRelease()
        {
            ResetSharedStoryAndPauseState();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var oldPlayerObject = new GameObject("OldPlayerInputReader");
            oldPlayerObject.AddComponent<PlayerInputReader>();
            var setup = CreateStory("Atlanacak giriş");
            Object.DestroyImmediate(oldPlayerObject);
            PlayerActions.PlayerMap.Disable();
            yield return null;

            Press(keyboard.escapeKey);
            yield return null;
            Assert.That(setup.director.IsShowing, Is.False, "Escape should skip the entire story card immediately");
            Assert.That(setup.pause.IsPaused, Is.False, "dialogue Escape must not open pause");
            yield return null;
            Assert.That(setup.pause.IsPaused, Is.False, "a held Escape must remain consumed after the card closes");
            Release(keyboard.escapeKey);
            yield return null;
            Assert.That(setup.pause.IsPaused, Is.False);

            DestroyStory(setup);
        }

        [UnityTest]
        public IEnumerator EscapeWithoutStoryStillOpensPauseMenu()
        {
            ResetSharedStoryAndPauseState();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pauseObject = new GameObject("PauseMenuOutsideStoryTest");
            var pause = pauseObject.AddComponent<PauseMenu>();
            PlayerActions.PlayerMap.Enable();
            yield return null;

            Press(keyboard.escapeKey);
            yield return null;
            Assert.That(pause.IsPaused, Is.True, "Escape outside dialogue should still open the pause menu");

            Release(keyboard.escapeKey);
            pause.Resume();
            Object.Destroy(pauseObject);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator SpaceCompletesThenAdvancesWithoutGameplayJumpAndDoesNotLeakOnClose()
        {
            ResetSharedStoryAndPauseState();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var setup = CreateStory("Satır bir|Satır iki");
            var body = GetBody(setup.director);
            var jump = PlayerActions.FindPlayerAction("Jump");
            yield return null;

            Press(keyboard.spaceKey);
            yield return null;
            Assert.That(body.maxVisibleCharacters, Is.EqualTo(body.textInfo.characterCount), "first press completes the typewriter line");
            Assert.That(jump.WasPressedThisFrame(), Is.False, "Space must not activate Gameplay Jump in dialogue");
            Release(keyboard.spaceKey);
            yield return null;
            yield return new UnityEngine.WaitForSecondsRealtime(0.14f);

            Press(keyboard.spaceKey);
            yield return null;
            Assert.That(body.text, Is.EqualTo("Satır iki"));
            Assert.That(jump.WasPressedThisFrame(), Is.False);
            Release(keyboard.spaceKey);
            yield return null;
            yield return new UnityEngine.WaitForSecondsRealtime(0.14f);
            Press(keyboard.spaceKey);
            yield return null;
            Assert.That(body.maxVisibleCharacters, Is.EqualTo(body.textInfo.characterCount), "the next press completes the final typewriter line");
            Release(keyboard.spaceKey);
            yield return null;
            yield return new UnityEngine.WaitForSecondsRealtime(0.14f);
            Press(keyboard.spaceKey);
            yield return null;
            Assert.That(setup.director.IsShowing, Is.False, "final Space press should close the story card");
            Assert.That(jump.WasPressedThisFrame(), Is.False, "the closing press must not leak into Gameplay");
            Release(keyboard.spaceKey);
            yield return null;
            Assert.That(jump.WasPressedThisFrame(), Is.False);

            DestroyStory(setup);
        }

        [UnityTest]
        public IEnumerator GamepadSouthAdvancesAndEastOrStartSkipsImmediately()
        {
            ResetSharedStoryAndPauseState();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            var setup = CreateStory("Gamepad bir|Gamepad iki");
            yield return null;
            Press(gamepad.buttonSouth);
            yield return null;
            Assert.That(GetBody(setup.director).maxVisibleCharacters, Is.EqualTo(GetBody(setup.director).textInfo.characterCount));
            Release(gamepad.buttonSouth);
            yield return null;
            yield return new UnityEngine.WaitForSecondsRealtime(0.14f);
            Press(gamepad.buttonSouth);
            yield return null;
            Assert.That(GetBody(setup.director).text, Is.EqualTo("Gamepad iki"), "South should advance to the next card");
            Release(gamepad.buttonSouth);
            yield return null;
            Press(gamepad.buttonEast);
            yield return null;
            Assert.That(setup.director.IsShowing, Is.False, "East should skip immediately");
            Assert.That(setup.pause.IsPaused, Is.False);
            Release(gamepad.buttonEast);
            yield return null;
            DestroyStory(setup);

            setup = CreateStory("Start skip");
            yield return null;
            Press(gamepad.startButton);
            yield return null;
            Assert.That(setup.director.IsShowing, Is.False, "Start should skip immediately");
            Assert.That(setup.pause.IsPaused, Is.False);
            Release(gamepad.startButton);
            yield return null;
            DestroyStory(setup);
        }

        (StoryDirector director, PauseMenu pause, GameObject directorObject, GameObject pauseObject, StorySequence sequence) CreateStory(string body)
        {
            Time.timeScale = 1f;
            PlayerActions.PlayerMap.Enable();
            PlayerActions.UiMap.Enable();
            var sequence = ScriptableObject.CreateInstance<StorySequence>();
            sequence.charactersPerSecond = 2f;
            var cardBodies = body.Split('|');
            sequence.openingCards = new StoryCard[cardBodies.Length];
            for (int i = 0; i < cardBodies.Length; i++)
                sequence.openingCards[i] = new StoryCard { heading = "Kart", body = cardBodies[i] };
            var directorObject = new GameObject("StoryDirectorInputTest");
            directorObject.SetActive(false);
            var director = directorObject.AddComponent<StoryDirector>();
            typeof(StoryDirector).GetField("sequence", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(director, sequence);
            directorObject.SetActive(true);
            typeof(StoryDirector).GetMethod("ShowCards", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(director, new object[] { sequence.openingCards });
            var pauseObject = new GameObject("PauseMenuInputTest");
            var pause = pauseObject.AddComponent<PauseMenu>();
            return (director, pause, directorObject, pauseObject, sequence);
        }

        static TMPro.TMP_Text GetBody(StoryDirector director) =>
            (TMPro.TMP_Text)typeof(StoryDirector).GetField("body", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(director);

        static void ResetSharedStoryAndPauseState()
        {
            Time.timeScale = 1f;
            foreach (StoryDirector director in Object.FindObjectsByType<StoryDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (director == null) continue;
                if (director.IsShowing) director.SkipCards();
                if (director.gameObject.name == "StoryDirectorInputTest" || director.gameObject.name == "StoryDirectorTest")
                    Object.DestroyImmediate(director.gameObject);
            }
            foreach (PauseMenu pause in Object.FindObjectsByType<PauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (pause == null) continue;
                if (pause.IsPaused) pause.Resume();
                if (pause.gameObject.name.StartsWith("PauseMenu", System.StringComparison.Ordinal))
                    Object.DestroyImmediate(pause.gameObject);
            }
            PlayerActions.Asset.Disable();
            Time.timeScale = 1f;
        }

        static void DestroyStory((StoryDirector director, PauseMenu pause, GameObject directorObject, GameObject pauseObject, StorySequence sequence) setup)
        {
            Object.Destroy(setup.directorObject);
            Object.Destroy(setup.pauseObject);
            Object.Destroy(setup.sequence);
            Time.timeScale = 1f;
            PlayerActions.PlayerMap.Enable();
            PlayerActions.UiMap.Enable();
        }

        [TearDown]
        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }
    }
}
