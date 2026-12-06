using System.IO;
using System.Linq;
using Game.Core;
using Game.Flow;
using Game.Settings;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.Editor.UI
{
    /// <summary>
    /// Oyun içi arayüzü, sahne akışını ve menü sahnelerini kurar. Var olan asset'lerin değerlerini ezmez;
    /// prefab'lar ve Title/End sahneleri her çalıştırmada bu koddan yeniden üretilir (elle düzenlenmez).
    /// </summary>
    public static class UiFactory
    {
        const string Root = "Assets/_Project";
        const string EventDir = Root + "/Data/Events";
        const string FlowDir = Root + "/Data/Flow";
        const string UiPrefabDir = Root + "/Prefabs/UI";
        const string ResourcesFlowDir = Root + "/Resources/Flow";
        const string SceneDir = Root + "/Scenes";
        const string MenuSceneDir = SceneDir + "/Menus";
        static readonly Vector2 Reference = new Vector2(1920f, 1080f);
        const string ChurchBackground = "Assets/ThirdParty/GothicVania/church/environment/derived/backgrounds-cathedral-base.png";
        const string CandleFullSprite = "Assets/_Project/Art/UI/Menu/candle-full.png";
        const string CandleEmptySprite = "Assets/_Project/Art/UI/Menu/candle-empty.png";
        const string CandleCrackedSprite = "Assets/_Project/Art/UI/Menu/candle-cracked.png";
        const string HookCursorSprite = "Assets/_Project/Art/UI/Menu/hook-cursor.png";
        const string PanelSprite = "Assets/_Project/Art/UI/Menu/stone-tablet.png";

        [MenuItem("Tools/Kanca/Arayuzu Kur")]
        public static void BuildAll()
        {
            foreach (var folder in new[] { EventDir, FlowDir, UiPrefabDir, ResourcesFlowDir, SceneDir, MenuSceneDir }) EnsureFolder(folder);
            var catalog = GetOrCreate<SceneCatalog>(FlowDir + "/SceneCatalog.asset");
            var playerHealth = GetOrCreate<HealthEvent>(EventDir + "/Event_PlayerHealth.asset");
            var bossStarted = GetOrCreate<StringEvent>(EventDir + "/Event_BossFightStarted.asset");
            var bossHealth = GetOrCreate<HealthEvent>(EventDir + "/Event_BossHealth.asset");
            var bossDefeated = GetOrCreate<GameEvent>(EventDir + "/Event_BossDefeated.asset");
            var gameWon = GetOrCreate<GameEvent>(EventDir + "/Event_GameWon.asset");
            var playerDeath = GetOrCreate<GameEvent>(EventDir + "/Event_PlayerDeath.asset");
            var playerRespawn = GetOrCreate<GameEvent>(EventDir + "/Event_PlayerRespawn.asset");

            BuildSceneFlowPrefab(catalog, gameWon, playerDeath);
            BuildEventSystemPrefab();
            BuildGameHud(playerHealth, bossStarted, bossHealth, bossDefeated, playerRespawn);
            BuildTitleScene();
            BuildEndScene();
            AddMenuScenesToBuild(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UiFactory] Arayüz, sahne akışı, Title ve End sahneleri kuruldu.");
        }

        public static void RebuildSubtitleBarOnly()
        {
            string path = UiPrefabDir + "/GameHud.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var existing = root.GetComponentInChildren<NeroSubtitleBar>(true);
                Transform canvas = existing != null ? existing.transform.parent : root.GetComponentInChildren<Canvas>(true).transform;
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
                BuildNeroSubtitleBar(canvas);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        // ---------- Prefab'lar ----------

        static void BuildSceneFlowPrefab(SceneCatalog catalog, GameEvent gameWon, GameEvent playerDeath)
        {
            var root = new GameObject("SceneFlow");
            var flow = root.AddComponent<SceneFlow>();
            var stats = root.AddComponent<RunStats>();
            var canvas = CreateCanvas("FaderCanvas", root.transform, 1000);
            var black = CreateRect("Black", canvas.transform);
            Stretch(black);
            black.gameObject.AddComponent<Image>().color = Color.black;
            var group = black.gameObject.AddComponent<CanvasGroup>();
            var fader = canvas.gameObject.AddComponent<ScreenFader>();
            Set(fader, ("group", group));
            Set(flow, ("catalog", catalog), ("fader", fader), ("gameWon", gameWon));
            Set(stats, ("playerDeath", playerDeath));
            SavePrefab(root, ResourcesFlowDir + "/SceneFlow.prefab");
        }

        static void BuildEventSystemPrefab()
        {
            var root = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SavePrefab(root, UiPrefabDir + "/EventSystem.prefab");
        }

        static void BuildGameHud(HealthEvent playerHealth, StringEvent bossStarted, HealthEvent bossHealth, GameEvent bossDefeated, GameEvent playerRespawn)
        {
            var canvas = CreateCanvas("GameHud", null, 10);
            canvas.gameObject.AddComponent<FlowBootstrap>();

            // Sol üst: kilise mumu biçimli can göstergeleri.
            var healthRoot = CreateRect("PlayerHealth", canvas.transform);
            Anchor(healthRoot, new Vector2(0f, 1f), new Vector2(56f, -48f), new Vector2(400f, 48f));
            var layout = healthRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var template = CreateRect("MaskTemplate", healthRoot);
            template.sizeDelta = new Vector2(34f, 34f);
            var templateImage = template.gameObject.AddComponent<Image>();
            templateImage.color = Color.white;
            templateImage.raycastTarget = false;
            templateImage.sprite = LoadSprite(CandleFullSprite);
            templateImage.preserveAspect = true;
            var hud = healthRoot.gameObject.AddComponent<HealthHud>();
            Set(hud, ("health", playerHealth), ("container", healthRoot), ("iconTemplate", templateImage),
                ("fullSprite", LoadSprite(CandleFullSprite)), ("emptySprite", LoadSprite(CandleEmptySprite)),
                ("crackedSprite", LoadSprite(CandleCrackedSprite)));

            // Üst orta: boss çubuğu. Altta olunca arena kamerasında zemin şeridine ve zemin boyunca giden şok dalgasına biniyordu.
            var bossRoot = CreateRect("BossHealth", canvas.transform);
            Anchor(bossRoot, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(960f, 64f));
            var bossGroup = bossRoot.gameObject.AddComponent<CanvasGroup>();
            bossGroup.blocksRaycasts = false;
            var nameLabel = CreateText("BossName", bossRoot, "Boss", 30f, UiPalette.Text, TextAlignmentOptions.Left);
            Anchor(nameLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(960f, 40f));
            nameLabel.characterSpacing = 6f;
            var frame = CreateRect("Frame", bossRoot);
            Anchor(frame, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(960f, 30f));
            var frameImage = frame.gameObject.AddComponent<Image>();
            frameImage.sprite = LoadSprite(PanelSprite, 6);
            frameImage.type = Image.Type.Sliced;
            var trail = CreateBar("DamageTrail", frame, UiPalette.Damage);
            var fill = CreateBar("Health", frame, UiPalette.Accent);
            var bar = bossRoot.gameObject.AddComponent<BossHealthBar>();
            Set(bar, ("fightStarted", bossStarted), ("health", bossHealth), ("defeated", bossDefeated), ("playerRespawned", playerRespawn),
                ("group", bossGroup), ("bossName", nameLabel), ("fill", fill), ("trail", trail));

            BuildNeroSubtitleBar(canvas.transform);

            BuildPauseMenu(canvas.transform);
            SavePrefab(canvas.gameObject, UiPrefabDir + "/GameHud.prefab");
        }

        static void BuildNeroSubtitleBar(Transform canvas)
        {
            const string lineSetPath = "Assets/_Project/Data/Dialogue/SwordLines.asset";
            var lineSet = AssetDatabase.LoadAssetAtPath<Game.Dialogue.SwordLineSet>(lineSetPath);
            var settings = lineSet != null ? lineSet.Subtitles : null;
            var font = settings != null && settings.font != null ? settings.font :
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Pixelify Sans Bitmap 8px.asset");
            var root = CreateRect("NeroSubtitleBar", canvas);
            int bottom = settings != null ? settings.bottomOffsetReferencePixels : 0;
            int singleHeight = settings != null ? settings.singleLineHeightReferencePixels : 64;
            int horizontalPadding = settings != null ? settings.horizontalPaddingReferencePixels : 0;
            float initialWidth = settings != null ? Reference.x * settings.maximumWidthScreenFraction : 1f;
            initialWidth = Mathf.Round(initialWidth / 4f) * 4f;
            Anchor(root, new Vector2(0.5f, 0f), new Vector2(0f, bottom), new Vector2(initialWidth, singleHeight));
            var background = root.gameObject.AddComponent<Image>();
            background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            if (background.sprite == null)
                throw new System.InvalidOperationException("Unity yerleşik UI sprite'ı altyazı plakası için bulunamadı.");
            background.color = new Color(0f, 0f, 0f, settings != null ? settings.backgroundAlpha : 0f);
            background.type = Image.Type.Sliced;
            background.raycastTarget = false;
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            var label = CreateText("Text", root, string.Empty, settings != null ? settings.fontSizeReferencePixels : 32, UiPalette.Text, TextAlignmentOptions.Center);
            var outline = label.GetComponent<Outline>();
            if (outline != null) UnityEngine.Object.DestroyImmediate(outline);
            label.font = font;
            label.richText = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(horizontalPadding, 0f);
            label.rectTransform.offsetMax = new Vector2(-horizontalPadding, 0f);
            // 1920x1080 canvas units map to the 480x270 virtual game view at four-to-one.
            root.anchoredPosition = new Vector2(Mathf.Round(root.anchoredPosition.x / 4f) * 4f,
                Mathf.Round(root.anchoredPosition.y / 4f) * 4f);
            var bar = root.gameObject.AddComponent<NeroSubtitleBar>();
            Set(bar, ("lineSet", lineSet), ("group", group), ("background", background), ("label", label));
        }

        static void BuildPauseMenu(Transform canvas)
        {
            var root = CreateRect("PauseMenu", canvas);
            Stretch(root);
            var canvasGroup = root.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            var shade = CreateRect("DimOverlay", root);
            Stretch(shade);
            var shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0.015f, 0.02f, 0.035f, 0.82f);
            shadeImage.raycastTarget = true;
            var panel = CreateRect("Panel", root);
            Anchor(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 800f));
            var pausePanelImage = panel.gameObject.AddComponent<Image>();
            pausePanelImage.sprite = LoadSprite(PanelSprite, 6);
            pausePanelImage.type = Image.Type.Sliced;
            pausePanelImage.color = Color.white;
            var heading = CreateText("Heading", panel, "DURAKLATILDI", 64f, UiPalette.Text, TextAlignmentOptions.Center);
            Anchor(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(900f, 90f));
            heading.characterSpacing = 18f;
            var resume = CreateButton("Resume", panel, "Devam", new Vector2(0f, 90f));
            var settings = BuildSettingsMenu(root);
            var settingsButton = CreateButton("Settings", panel, "Ayarlar", new Vector2(0f, 0f));
            var restart = CreateButton("Restart", panel, "Bölümü yeniden başlat", new Vector2(0f, -90f));
            var title = CreateButton("Title", panel, "Ana menü", new Vector2(0f, -180f));
            var quit = CreateButton("Quit", panel, "Çıkış", new Vector2(0f, -270f));
            var menu = root.gameObject.AddComponent<PauseMenu>();
            Set(menu, ("panel", panel.gameObject), ("transitionGroup", canvasGroup), ("headingLabel", heading),
                ("resumeButton", resume.button), ("resumeLabel", resume.label),
                ("settingsButton", settingsButton.button), ("settingsLabel", settingsButton.label),
                ("settingsMenu", settings),
                ("restartButton", restart.button), ("restartLabel", restart.label),
                ("titleButton", title.button), ("titleLabel", title.label),
                ("quitButton", quit.button), ("quitLabel", quit.label));
            root.gameObject.SetActive(true);
            panel.gameObject.SetActive(false);
            canvasGroup.alpha = 0f;
        }

        // ---------- Sahneler ----------

        static void BuildTitleScene()
        {
            var scene = NewMenuScene(out var canvas);
            var background = CreateRect("CathedralBackground", canvas);
            Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.sprite = LoadSprite(ChurchBackground);
            backgroundImage.preserveAspect = false;
            backgroundImage.color = new Color(0.54f, 0.56f, 0.66f, 1f);
            backgroundImage.raycastTarget = false;
            var shade = CreateRect("Shade", canvas);
            Stretch(shade);
            var shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0.03f, 0.04f, 0.08f, 0.58f);
            shadeImage.raycastTarget = false;
            var tablet = CreateRect("TitleTablet", canvas);
            Anchor(tablet, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1100f, 940f));
            var tabletImage = tablet.gameObject.AddComponent<Image>();
            tabletImage.sprite = LoadSprite(PanelSprite, 6);
            tabletImage.type = Image.Type.Sliced;
            tabletImage.color = Color.white;
            tabletImage.raycastTarget = false;
            var title = CreateText("Title", canvas, "NECROSWORD", 128f, UiPalette.Text, TextAlignmentOptions.Center);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(1500f, 200f));
            title.characterSpacing = 24f;
            title.fontStyle = FontStyles.Bold;
            var rule = CreateRect("Rule", canvas);
            Anchor(rule, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(180f, 6f));
            rule.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            var subtitle = CreateText("Subtitle", canvas, "", 30f, UiPalette.TextDim, TextAlignmentOptions.Center);
            Anchor(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1400f, 50f));
            var start = CreateButton("Start", canvas, "Başla", new Vector2(0f, 10f));
            var settingsButton = CreateButton("Settings", canvas, "Ayarlar", new Vector2(0f, -80f));
            var quit = CreateButton("Quit", canvas, "Çıkış", new Vector2(0f, -170f));
            var settings = BuildSettingsMenu(canvas);
            var controls = CreateText("Controls", canvas, "", 24f, UiPalette.TextDim, TextAlignmentOptions.Center);
            Anchor(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(1700f, 40f));
            var menu = canvas.gameObject.AddComponent<TitleMenu>();
            Set(menu, ("titleLabel", title), ("subtitleLabel", subtitle), ("controlsLabel", controls),
                ("startButton", start.button), ("startLabel", start.label),
                ("settingsButton", settingsButton.button), ("settingsMenu", settings),
                ("quitButton", quit.button), ("quitLabel", quit.label));
            EditorSceneManager.SaveScene(scene, MenuSceneDir + "/Title.unity");
        }

        static SettingsMenu BuildSettingsMenu(Transform parent)
        {
            var root = CreateRect("SettingsMenu", parent);
            Stretch(root);
            var panel = CreateRect("Panel", root);
            Anchor(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1120f, 1020f));
            var settingsPanelImage = panel.gameObject.AddComponent<Image>();
            settingsPanelImage.sprite = LoadSprite(PanelSprite, 6);
            settingsPanelImage.type = Image.Type.Sliced;
            var heading = CreateText("Heading", panel, "AYARLAR", 54f, UiPalette.Text, TextAlignmentOptions.Center);
            Anchor(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(800f, 72f));
            var masterSlider = CreateSettingSlider(panel, "Ana ses", 365f, out var masterValue);
            var musicSlider = CreateSettingSlider(panel, "Müzik", 285f, out var musicValue);
            var sfxSlider = CreateSettingSlider(panel, "Efekt", 205f, out var sfxValue);
            var shakeSlider = CreateSettingSlider(panel, "Ekran sarsıntısı", 125f, out var shakeValue);
            var shakeToggle = CreateSettingToggle(panel, "Sarsıntı açık", 70f);
            var reducedToggle = CreateSettingToggle(panel, "Azaltılmış efekt", 20f);
            var reduceFlashingToggle = CreateSettingToggle(panel, "Yanıp sönmeyi azalt", -30f);
            var fullscreenToggle = CreateSettingToggle(panel, "Tam ekran", -80f);
            var scaleSelector = CreateScaleSelector(panel, -135f);
            var bindingStatus = CreateText("BindingStatus", panel, "Kontroller", 19f, UiPalette.TextDim, TextAlignmentOptions.Center);
            Anchor(bindingStatus.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -185f), new Vector2(860f, 34f));
            var bindingScroll = CreateBindingScroll(panel);
            var bindings = bindingScroll.content.gameObject.AddComponent<ControlBindingSettings>();
            Set(bindings, ("content", bindingScroll.content), ("status", bindingStatus));
            var close = CreateButton("Close", panel, "Geri", new Vector2(0f, -465f));
            var settings = root.gameObject.AddComponent<SettingsMenu>();
            Set(settings, ("panel", panel.gameObject), ("master", masterSlider), ("music", musicSlider), ("sfx", sfxSlider), ("shake", shakeSlider),
                ("shakeEnabled", shakeToggle), ("reduced", reducedToggle), ("reduceFlashing", reduceFlashingToggle), ("fullscreen", fullscreenToggle),
                ("integerScale", scaleSelector), ("controlBindings", bindings), ("masterValue", masterValue), ("musicValue", musicValue),
                ("sfxValue", sfxValue), ("shakeValue", shakeValue), ("closeButton", close.button));
            root.gameObject.SetActive(false);
            return settings;
        }

        static IntegerScaleDropdown CreateScaleSelector(Transform parent, float y)
        {
            var row = CreateRect("PixelScale", parent);
            Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(600f, 46f));
            var title = CreateText("Label", row, "Piksel ölçeği", 25f, UiPalette.Text, TextAlignmentOptions.Left);
            Anchor(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(260f, 42f));
            var previous = CreateButton("Previous", row, "◀", new Vector2(300f, 0f));
            var scale = CreateText("Value", row, "1x", 23f, UiPalette.Accent, TextAlignmentOptions.Center);
            Anchor(scale.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(390f, 0f), new Vector2(160f, 42f));
            var next = CreateButton("Next", row, "▶", new Vector2(500f, 0f));
            var selector = row.gameObject.AddComponent<IntegerScaleDropdown>();
            Set(selector, ("previous", previous.button), ("next", next.button), ("label", scale));
            return selector;
        }

        static ScrollRect CreateBindingScroll(Transform parent)
        {
            var viewport = CreateRect("BindingViewport", parent);
            Anchor(viewport, new Vector2(0.5f, 0.5f), new Vector2(0f, -325f), new Vector2(900f, 250f));
            viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.18f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = CreateRect("BindingRows", viewport);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 5f; layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            var follower = viewport.gameObject.AddComponent<ScrollRectSelectionFollower>();
            Set(follower, ("scrollRect", scroll));
            return scroll;
        }

        static Slider CreateSettingSlider(Transform parent, string label, float y, out TMP_Text value)
        {
            var title = CreateText(label, parent, label, 27f, UiPalette.Text, TextAlignmentOptions.Left);
            Anchor(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(110f, y), new Vector2(330f, 40f));
            var sliderRect = CreateRect(label + "Slider", parent);
            Anchor(sliderRect, new Vector2(0.5f, 0.5f), new Vector2(130f, y), new Vector2(360f, 28f));
            var track = CreateRect("Track", sliderRect);
            Stretch(track);
            track.gameObject.AddComponent<Image>().color = UiPalette.Empty;
            var fill = CreateRect("Fill", track);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(1f, 1f); fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
            fill.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            var handle = CreateRect("Handle", sliderRect);
            handle.sizeDelta = new Vector2(24f, 36f);
            handle.gameObject.AddComponent<Image>().color = UiPalette.Text;
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0f; slider.maxValue = 1f;
            value = CreateText(label + "Value", parent, "100%", 23f, UiPalette.Accent, TextAlignmentOptions.Right);
            Anchor(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(-110f, y), new Vector2(100f, 40f));
            return slider;
        }

        static Toggle CreateSettingToggle(Transform parent, string label, float y)
        {
            var rect = CreateRect(label + "Toggle", parent);
            Anchor(rect, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(500f, 48f));
            var bg = CreateRect("Box", rect);
            Anchor(bg, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(32f, 32f));
            var image = bg.gameObject.AddComponent<Image>(); image.color = UiPalette.Empty;
            var check = CreateRect("Check", bg); Stretch(check); check.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            var text = CreateText("Label", rect, label, 26f, UiPalette.Text, TextAlignmentOptions.Left);
            Anchor(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(440f, 42f));
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = image; toggle.graphic = check.GetComponent<Image>(); toggle.isOn = false;
            return toggle;
        }

        static void BuildEndScene()
        {
            var scene = NewMenuScene(out var canvas);
            var heading = CreateText("Heading", canvas, "", 84f, UiPalette.Text, TextAlignmentOptions.Center);
            Anchor(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1600f, 110f));
            heading.characterSpacing = 8f;
            var rule = CreateRect("Rule", canvas);
            Anchor(rule, new Vector2(0.5f, 0.5f), new Vector2(0f, 72f), new Vector2(120f, 4f));
            rule.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            var summary = CreateText("Summary", canvas, "", 36f, UiPalette.TextDim, TextAlignmentOptions.Center);
            Anchor(summary.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1200f, 60f));
            var back = CreateButton("Title", canvas, "Başlık ekranına dön", new Vector2(0f, -120f));
            var end = canvas.gameObject.AddComponent<EndScreen>();
            Set(end, ("headingLabel", heading), ("summaryLabel", summary), ("titleButton", back.button), ("buttonLabel", back.label));
            EditorSceneManager.SaveScene(scene, MenuSceneDir + "/End.unity");
        }

        static UnityEngine.SceneManagement.Scene NewMenuScene(out RectTransform canvas)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiPalette.Ink;
            camera.orthographic = true;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabDir + "/EventSystem.prefab"));
            canvas = CreateCanvas("Canvas", null, 0);
            return scene;
        }

        static void AddMenuScenesToBuild(SceneCatalog catalog)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.RemoveAll(s => s.path == SceneDir + "/Title.unity" || s.path == SceneDir + "/End.unity");
            void Ensure(string path, int index)
            {
                scenes.RemoveAll(s => s.path == path);
                scenes.Insert(Mathf.Clamp(index, 0, scenes.Count), new EditorBuildSettingsScene(path, true));
            }
            // Başlık ilk sahnedir (oyun buradan açılır); bitiş sona eklenir.
            Ensure(MenuSceneDir + "/Title.unity", 0);
            Ensure(MenuSceneDir + "/End.unity", scenes.Count);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- Yapı taşları ----------

        static RectTransform CreateCanvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Tek noktaya çapalar; pivot çapayla aynıdır, böylece konum çapadan uzaklıktır.</summary>
        static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static RectTransform CreateBar(string name, RectTransform frame, Color color)
        {
            var bar = CreateRect(name, frame);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = Vector2.one;
            bar.pivot = new Vector2(0f, 0.5f);
            bar.offsetMin = new Vector2(3f, 3f);
            bar.offsetMax = new Vector2(-3f, -3f);
            var image = bar.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return bar;
        }

        static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            var rect = CreateRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.025f, 0.03f, 0.045f, 0.96f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        static (Button button, TMP_Text label) CreateButton(string name, Transform parent, string text, Vector2 position)
        {
            var rect = CreateRect(name, parent);
            Anchor(rect, new Vector2(0.5f, 0.5f), position, new Vector2(520f, 72f));
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = UiPalette.Button;
            colors.highlightedColor = UiPalette.ButtonHover;
            colors.selectedColor = UiPalette.ButtonHover;
            colors.pressedColor = UiPalette.Accent;
            colors.disabledColor = UiPalette.Empty;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var label = CreateText("Label", rect, text, 32f, UiPalette.Text, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            // Seçim sırasında etiketin yanında kanca imleci görünür.
            var cursor = CreateRect("HookCursor", rect);
            Anchor(cursor, new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(24f, 24f));
            var cursorImage = cursor.gameObject.AddComponent<Image>();
            cursorImage.sprite = LoadSprite(HookCursorSprite);
            cursorImage.preserveAspect = true;
            cursorImage.raycastTarget = false;
            cursor.gameObject.SetActive(false);
            rect.gameObject.AddComponent<MenuHookCursor>().Initialize(cursorImage);
            return (button, label);
        }

        // ---------- Asset yardımcıları ----------

        static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Sprite LoadSprite(string path, int border = 0)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && path.StartsWith("Assets/_Project/Art/UI/Menu/"))
            {
                bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (border > 0 && importer.spriteBorder != new Vector4(border, border, border, border))
                {
                    importer.spriteBorder = new Vector4(border, border, border, border);
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void Set(Object target, params (string name, Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var property = serialized.FindProperty(name);
                if (property == null)
                {
                    Debug.LogWarning($"[UiFactory] {target.GetType().Name}.{name} alanı bulunamadı.");
                    continue;
                }
                property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
