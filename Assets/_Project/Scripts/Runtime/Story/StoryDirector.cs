using System.Collections;
using System;
using Game.Boss;
using Game.Dialogue;
using Game.Enemies;
using Game.Level;
using Game.Hook;
using Game.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Story
{
    public sealed class StoryDirector : MonoBehaviour
    {
        const string ResourcePath = "Story/ChurchStory";
        static StoryDirector instance;
        StorySequence sequence;
        Canvas canvas;
        Image shade;
        TMP_Text heading;
        TMP_Text body;
        TMP_Text prompt;
        StoryCard[] activeCards;
        int cardIndex;
        float typeElapsed;
        bool showing;
        InputAction advanceAction;
        InputAction skipAction;
        ButtonControl closingButton;
        float nextAdvanceAt;
        int visibleCharacterCount;
        bool gameplayWasEnabled;
        bool dialogueWasEnabled;
        bool waitForDialogueRelease;
        bool introShown;
        float previousTimeScale = 1f;
        bool endingPending;
        bool secondPhaseSpoken;
        bool bruteSeen;
        bool bansheeSeen;
        bool acolyteSeen;
        bool wallSeen;
        bool launchSeen;
        float previousBossHealth = float.PositiveInfinity;
        SwordVoice voice;

        public bool IsShowing => showing;
        public static bool AnyShowing
        {
            get
            {
                foreach (var director in FindObjectsByType<StoryDirector>(FindObjectsSortMode.None))
                    if (director != null && director.showing) return true;
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            var data = Resources.Load<StorySequence>(ResourcePath);
            if (data == null) return;
            var root = new GameObject("StoryDirector");
            instance = root.AddComponent<StoryDirector>();
            instance.sequence = data;
            DontDestroyOnLoad(root);
            SceneManager.sceneLoaded += instance.OnSceneLoaded;
            instance.Subscribe();
        }

        void Subscribe()
        {
            sequence.bossFightStarted?.Register(OnBossStarted);
            sequence.bossHealth?.Register(OnBossHealth);
            sequence.bossDefeated?.Register(OnBossDefeated);
            sequence.gameWon?.Register(OnGameWon);
        }

        void OnDestroy()
        {
            if (sequence != null)
            {
                sequence.bossFightStarted?.Unregister(OnBossStarted);
                sequence.bossHealth?.Unregister(OnBossHealth);
                sequence.bossDefeated?.Unregister(OnBossDefeated);
                sequence.gameWon?.Unregister(OnGameWon);
            }
            if (instance == this) instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == sequence.levelScene && !introShown)
            {
                introShown = true;
                if (!ShouldSkipOpeningCards()) ShowCards(sequence.openingCards);
            }
            else if (scene.name == sequence.endScene && endingPending)
            {
                ShowCards(sequence.endingCards);
            }
            voice = FindFirstObjectByType<SwordVoice>();
        }

        void Update()
        {
            PollWorldTriggers();
            if (waitForDialogueRelease)
            {
                if (closingButton == null || !closingButton.isPressed)
                {
                    waitForDialogueRelease = false;
                    closingButton = null;
                    if (gameplayWasEnabled) PlayerActions.PlayerMap.Enable();
                }
            }
            if (!showing) return;
            var pauseMenu = FindFirstObjectByType<Game.UI.PauseMenu>();
            if (pauseMenu != null && pauseMenu.IsPaused) return;

            if (skipAction.WasPressedThisFrame())
            {
                CloseCards();
                return;
            }
            if (!showing || pauseMenu != null && pauseMenu.IsPaused) return;
            typeElapsed += Time.unscaledDeltaTime * sequence.charactersPerSecond;
            body.maxVisibleCharacters = Mathf.FloorToInt(typeElapsed);
            if (!advanceAction.WasPressedThisFrame() || Time.unscaledTime < nextAdvanceAt) return;
            nextAdvanceAt = Time.unscaledTime + sequence.advanceRepeatLockSeconds;
            if (body.maxVisibleCharacters < visibleCharacterCount)
            {
                typeElapsed = visibleCharacterCount;
                body.maxVisibleCharacters = visibleCharacterCount;
                return;
            }
            if (cardIndex + 1 < activeCards.Length) SetCard(cardIndex + 1);
            else CloseCards();
        }

        void PollWorldTriggers()
        {
            if (showing) return;
            var enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;
                var name = enemy.gameObject.name.ToLowerInvariant();
                var visualName = enemy.Definition != null && enemy.Definition.visualSet != null
                    ? enemy.Definition.visualSet.name.ToLowerInvariant() : string.Empty;
                if (!bruteSeen && Contains(name, visualName, "brute"))
                {
                    bruteSeen = true;
                    Trigger(SwordCue.FirstBrute);
                    break;
                }
                if (!bansheeSeen && Contains(name, visualName, "banshee"))
                {
                    bansheeSeen = true;
                    Trigger(SwordCue.FirstBanshee);
                    break;
                }
                if (!acolyteSeen && Contains(name, visualName, "acolyte", "blood", "kan-muridi"))
                {
                    acolyteSeen = true;
                    Trigger(SwordCue.FirstBloodAcolyte);
                    break;
                }
            }

            foreach (var wall in FindObjectsByType<BreakableWall>(FindObjectsSortMode.None))
            {
                if (!wallSeen && wall != null && wall.IsBroken)
                {
                    wallSeen = true;
                    Trigger(SwordCue.FirstBreakableWall);
                    break;
                }
            }
            foreach (var hook in FindObjectsByType<GrappleHook>(FindObjectsSortMode.None))
            {
                if (!launchSeen && hook != null && hook.State == HookState.Launch)
                {
                    launchSeen = true;
                    Trigger(SwordCue.FirstLaunchSuccess);
                    break;
                }
            }
        }

        static bool Contains(string objectName, string visualName, params string[] markers)
        {
            foreach (var marker in markers)
                if (objectName.Contains(marker) || visualName.Contains(marker)) return true;
            return false;
        }

        void OnBossStarted(string displayName) => Trigger(SwordCue.BossEntrance);

        void OnBossHealth(float current, float maximum)
        {
            if (StoryFlowMath.ShouldShowSecondPhase(current, maximum, sequence.secondPhaseHealthRatio) &&
                !secondPhaseSpoken && current < previousBossHealth)
            {
                secondPhaseSpoken = true;
                Trigger(SwordCue.BossSecondPhase);
            }
            previousBossHealth = current;
        }

        void OnBossDefeated()
        {
            endingPending = true;
            Trigger(SwordCue.BossDefeated);
        }

        void OnGameWon() => endingPending = true;

        void Trigger(SwordCue cue)
        {
            if (voice == null) voice = FindFirstObjectByType<SwordVoice>();
            voice?.TriggerCue(cue);
        }

        void ShowCards(StoryCard[] cards)
        {
            if (cards == null || cards.Length == 0) return;
            var gameplay = PlayerActions.PlayerMap;
            gameplayWasEnabled = gameplay != null && gameplay.enabled;
            gameplay?.Disable();
            var dialogue = PlayerActions.UiMap;
            dialogueWasEnabled = dialogue != null && dialogue.enabled;
            advanceAction = dialogue.FindAction("AdvanceDialogue", true);
            skipAction = dialogue.FindAction("SkipDialogue", true);
            dialogue.Enable();
            previousTimeScale = Time.timeScale;
            activeCards = cards;
            CreateCanvas();
            canvas.gameObject.SetActive(true);
            showing = true;
            Time.timeScale = 0f;
            SetCard(0);
        }

        void CreateCanvas()
        {
            if (canvas != null) return;
            var root = new GameObject("StoryCardCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(480f, 270f);
            shade = MakeImage(root.transform, "Shade", new Color(0.035f, 0.025f, 0.045f, 0.84f), new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.88f));
            heading = MakeText(root.transform, "Heading", 18f, new Vector2(0.15f, 0.58f), new Vector2(0.85f, 0.78f));
            heading.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jacquard 24 Bitmap");
            heading.fontSize = 43f;
            body = MakeText(root.transform, "Body", 56f / 3f, new Vector2(0.16f, 0.29f), new Vector2(0.84f, 0.58f));
            body.alignment = TextAlignmentOptions.TopLeft;
            body.textWrappingMode = TextWrappingModes.Normal;
            prompt = MakeText(root.transform, "Prompt", 10f, new Vector2(0.70f, 0.035f), new Vector2(0.97f, 0.09f));
            prompt.text = string.Empty;
        }

        static Image MakeImage(Transform parent, string name, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        TMP_Text MakeText(Transform parent, string name, float size, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = go.GetComponent<TextMeshProUGUI>();
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            text.font = sequence.pixelFont != null
                ? sequence.pixelFont
                : settings != null ? TMP_Settings.defaultFontAsset : null;
            text.fontSize = size;
            text.color = new Color(0.93f, 0.88f, 0.8f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.text = string.Empty;
            return text;
        }

        void SetCard(int index)
        {
            cardIndex = StoryFlowMath.NextCardIndex(index - 1, activeCards.Length);
            heading.text = activeCards[cardIndex].heading;
            body.text = activeCards[cardIndex].body;
            body.maxVisibleCharacters = 0;
            body.ForceMeshUpdate();
            visibleCharacterCount = body.textInfo.characterCount;
            typeElapsed = 0f;
            nextAdvanceAt = 0f;
        }

        void CloseCards()
        {
            if (skipAction != null && skipAction.IsPressed()) closingButton = skipAction.activeControl as ButtonControl;
            else if (advanceAction != null && advanceAction.IsPressed()) closingButton = advanceAction.activeControl as ButtonControl;
            showing = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
            var dialogue = PlayerActions.UiMap;
            if (dialogueWasEnabled) dialogue.Enable();
            else dialogue.Disable();
            foreach (var reader in FindObjectsByType<PlayerInputReader>(FindObjectsSortMode.None)) reader.ClearBuffers();
            waitForDialogueRelease = closingButton != null && closingButton.isPressed;
            if (!waitForDialogueRelease && gameplayWasEnabled) PlayerActions.PlayerMap.Enable();
            Time.timeScale = previousTimeScale;
        }

        public void SkipCards() => CloseCards();

        static bool ShouldSkipOpeningCards()
        {
            if (PlayerPrefs.GetInt("story.introSeen", 0) != 0) return true;
            foreach (string argument in Environment.GetCommandLineArgs())
                if (argument.StartsWith("-qa", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "-runTests", StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        void LateUpdate()
        {
            if (!showing || sequence == null || prompt == null) return;
            var device = PlayerInputReader.LastUsedControlDevice;
            string group = device == PlayerInputReader.AimDevice.Gamepad ? "Gamepad" : "Keyboard&Mouse";
            prompt.text = Game.UI.ControlPrompt.ActionDisplay(advanceAction, group) + ": devam    " +
                          Game.UI.ControlPrompt.ActionDisplay(skipAction, group) + ": atla";
        }
    }
}
