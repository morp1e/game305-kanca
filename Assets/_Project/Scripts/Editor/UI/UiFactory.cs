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
        static readonly Vector2 Reference = new Vector2(480f, 270f);
        const string ChurchBackground = "Assets/ThirdParty/GothicVania/church/environment/derived/backgrounds-cathedral-base.png";
        const string CandleFullSprite = "Assets/_Project/Art/UI/Menu/candle-full.png";
        const string CandleEmptySprite = "Assets/_Project/Art/UI/Menu/candle-empty.png";
        const string CandleCrackedSprite = "Assets/_Project/Art/UI/Menu/candle-cracked.png";
        const string HookCursorSprite = "Assets/_Project/Art/UI/Menu/hook-cursor.png";
        const string PanelSprite = "Assets/_Project/Art/UI/Menu/stone-tablet.png";

        [MenuItem("Tools/Necrosword/Content/Arayuzu Kur")]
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
            NormalizeCanvasToVirtualPixels(canvas);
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
            Anchor(healthRoot, new Vector2(0f, 1f), new Vector2(32f, -32f), new Vector2(400f, 64f));
            var layout = healthRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var template = CreateRect("MaskTemplate", healthRoot);
            template.sizeDelta = new Vector2(64f, 64f);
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
            // 1920 birim = 480 oyun px (4:1). Kök: üstten 8 px, 464x48 px.
            Anchor(bossRoot, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(1856f, 192f));
            var bossGroup = bossRoot.gameObject.AddComponent<CanvasGroup>();
            bossGroup.blocksRaycasts = false;
            var nameLabel = CreateText("BossName", bossRoot, "Boss", 30f, UiPalette.Text, TextAlignmentOptions.Top);
            // Can göstergesi x=8..108 px'te biter; ad kutusu x=112 px'ten başlar ve en az 4 px pay bırakır.
            RectTransform nameRect = nameLabel.rectTransform;
            nameRect.anchorMin = new Vector2(416f / 1856f, 1f);
            nameRect.anchorMax = Vector2.one;
            nameRect.pivot = new Vector2(0f, 1f);
            nameRect.anchoredPosition = Vector2.zero;
            nameRect.sizeDelta = new Vector2(0f, 192f);
            nameLabel.alignment = TextAlignmentOptions.TopLeft;
            nameLabel.characterSpacing = 0f;
            var frame = CreateRect("Frame", bossRoot);
            Anchor(frame, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(960f, 32f));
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
            NormalizeCanvasToVirtualPixels(canvas);
            SavePrefab(canvas.gameObject, UiPrefabDir + "/GameHud.prefab");
        }

        static void BuildNeroSubtitleBar(Transform canvas)
        {
            const string lineSetPath = "Assets/_Project/Data/Dialogue/SwordLines.asset";
            var lineSet = AssetDatabase.LoadAssetAtPath<Game.Dialogue.SwordLineSet>(lineSetPath);
            var settings = lineSet != null ? lineSet.Subtitles : null;
            if (settings != null)
            {
                // Jersey satırı 20 px: tek satır 20+8, iki satır 40+8 px; altta 8 px kenar, yanlarda 12 px iç boşluk.
                settings.singleLineHeightReferencePixels = 28;
                settings.twoLineHeightReferencePixels = 48;
                settings.bottomOffsetReferencePixels = 8;
                settings.horizontalPaddingReferencePixels = 12;
                settings.maximumWidthScreenFraction = 0.9f;
                EditorUtility.SetDirty(lineSet);
            }
            var font = settings != null && settings.font != null ? settings.font :
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Jersey 10 Bitmap.asset");
            var root = CreateRect("NeroSubtitleBar", canvas);
            int bottom = (settings != null ? settings.bottomOffsetReferencePixels : 0) * 4;
            int singleHeight = (settings != null ? settings.singleLineHeightReferencePixels : 22) * 4;
            int horizontalPadding = (settings != null ? settings.horizontalPaddingReferencePixels : 0) * 4;
            float initialWidth = settings != null ? 1920f * settings.maximumWidthScreenFraction : 1f;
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
            // 176x152 px panel; başlık + 22 px aralıklı beş düğme.
            Anchor(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(704f, 608f));
            var pausePanelImage = panel.gameObject.AddComponent<Image>();
            pausePanelImage.sprite = LoadSprite(PanelSprite, 6);
            pausePanelImage.type = Image.Type.Sliced;
            pausePanelImage.color = Color.white;
            var heading = CreateText("Heading", panel, "DURAKLATILDI", 64f, UiPalette.Text, TextAlignmentOptions.Center);
            Anchor(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 232f), new Vector2(640f, 80f));
            heading.characterSpacing = 18f;
            var resume = CreateButton("Resume", panel, "Devam", new Vector2(0f, 128f), MenuButtonSize);
            var settings = BuildSettingsMenu(root);
            var settingsButton = CreateButton("Settings", panel, "Ayarlar", new Vector2(0f, 40f), MenuButtonSize);
            var restart = CreateButton("Restart", panel, "Bölümü yeniden başlat", new Vector2(0f, -48f), MenuButtonSize);
            var title = CreateButton("Title", panel, "Ana menü", new Vector2(0f, -136f), MenuButtonSize);
            var quit = CreateButton("Quit", panel, "Çıkış", new Vector2(0f, -224f), MenuButtonSize);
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
            // 288x162 px tablet: üst 88..alt -72 px. Başlık, ince çizgi, iki satır alt başlık, 22 px aralıklı üç düğme.
            Anchor(tablet, new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(1152f, 672f));
            var tabletImage = tablet.gameObject.AddComponent<Image>();
            tabletImage.sprite = LoadSprite(PanelSprite, 6);
            tabletImage.type = Image.Type.Sliced;
            tabletImage.color = Color.white;
            tabletImage.raycastTarget = false;
            var title = CreateText("Title", canvas, "NECROSWORD", 128f, UiPalette.Text, TextAlignmentOptions.Center);
            title.alignment = TextAlignmentOptions.Top;
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 264f), new Vector2(1120f, 176f));
            title.characterSpacing = 0f;
            title.fontStyle = FontStyles.Normal;
            var rule = CreateRect("Rule", canvas);
            Anchor(rule, new Vector2(0.5f, 0.5f), new Vector2(0f, 192f), new Vector2(160f, 8f));
            rule.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            var subtitle = CreateText("Subtitle", canvas, "Konuşan bir kılıç, sol elde bir kanca, yolun sonunda bir bekçi.", 30f, UiPalette.TextDim, TextAlignmentOptions.Top);
            subtitle.textWrappingMode = TextWrappingModes.Normal;
            Anchor(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 96f), new Vector2(1056f, 160f));
            var start = CreateButton("Start", canvas, "Başla", new Vector2(0f, -40f), MenuButtonSize);
            var settingsButton = CreateButton("Settings", canvas, "Ayarlar", new Vector2(0f, -128f), MenuButtonSize);
            var quit = CreateButton("Quit", canvas, "Çıkış", new Vector2(0f, -216f), MenuButtonSize);
            var settings = BuildSettingsMenu(canvas);
            var controls = CreateText("Controls", canvas, "", 24f, UiPalette.TextDim, TextAlignmentOptions.Center);
            Anchor(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(1856f, 80f));
            var menu = canvas.gameObject.AddComponent<TitleMenu>();
            Set(menu, ("titleLabel", title), ("subtitleLabel", subtitle), ("controlsLabel", controls),
                ("startButton", start.button), ("startLabel", start.label),
                ("settingsButton", settingsButton.button), ("settingsMenu", settings),
                ("quitButton", quit.button), ("quitLabel", quit.label));
            NormalizeCanvasToVirtualPixels(canvas);
            OrganizeMenuScene(scene);
            EditorSceneManager.SaveScene(scene, MenuSceneDir + "/Title.unity");
        }

        // Ayarlar: 456x236 px panel, iki sütun. Sol: 16 px satır aralığıyla ses/görüntü satırları; sağ: kaydırılabilir tuş listesi.
        // Değerler 1920 birimde (4 birim = 1 oyun px); NormalizeCanvasToVirtualPixels 480x270'e indirir.
        const float SettingsRowTop = 76f * 4f;
        const float SettingsRowPitch = 16f * 4f;
        const float LeftColumnCenter = -112f * 4f;
        const float RightColumnCenter = 112f * 4f;
        const float ColumnWidth = 216f * 4f;

        static float SettingsRowY(int index) => SettingsRowTop - index * SettingsRowPitch;

        static SettingsMenu BuildSettingsMenu(Transform parent)
        {
            var root = CreateRect("SettingsMenu", parent);
            Stretch(root);
            var panel = CreateRect("Panel", root);
            Anchor(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(456f * 4f, 236f * 4f));
            var settingsPanelImage = panel.gameObject.AddComponent<Image>();
            settingsPanelImage.sprite = LoadSprite(PanelSprite, 6);
            settingsPanelImage.type = Image.Type.Sliced;
            var heading = CreateText("Heading", panel, "AYARLAR", 54f, UiPalette.Accent, TextAlignmentOptions.Center);
            Anchor(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 100f * 4f), new Vector2(200f * 4f, 20f * 4f));
            var masterSlider = CreateSettingSlider(panel, "Ana ses", SettingsRowY(0), out var masterValue);
            var musicSlider = CreateSettingSlider(panel, "Müzik", SettingsRowY(1), out var musicValue);
            var sfxSlider = CreateSettingSlider(panel, "Efekt", SettingsRowY(2), out var sfxValue);
            var shakeSlider = CreateSettingSlider(panel, "Sarsıntı", SettingsRowY(3), out var shakeValue);
            var shakeToggle = CreateSettingToggle(panel, "Sarsıntı açık", SettingsRowY(4));
            var reducedToggle = CreateSettingToggle(panel, "Azaltılmış efekt", SettingsRowY(5));
            var reduceFlashingToggle = CreateSettingToggle(panel, "Yanıp sönmeyi azalt", SettingsRowY(6));
            var fullscreenToggle = CreateSettingToggle(panel, "Tam ekran", SettingsRowY(7));
            var scaleSelector = CreateScaleSelector(panel, SettingsRowY(8));
            var bindingStatus = CreateText("BindingStatus", panel, "Kontroller", 19f, UiPalette.TextDim, TextAlignmentOptions.Center);
            Anchor(bindingStatus.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(RightColumnCenter, SettingsRowY(0)), new Vector2(ColumnWidth, SettingsRowPitch));
            var bindingScroll = CreateBindingScroll(panel);
            var bindings = bindingScroll.content.gameObject.AddComponent<ControlBindingSettings>();
            Set(bindings, ("content", bindingScroll.content), ("status", bindingStatus));
            var close = CreateButton("Close", panel, "Geri", new Vector2(0f, -102f * 4f), new Vector2(80f * 4f, 20f * 4f));
            var settings = root.gameObject.AddComponent<SettingsMenu>();
            Set(settings, ("panel", panel.gameObject), ("master", masterSlider), ("music", musicSlider), ("sfx", sfxSlider), ("shake", shakeSlider),
                ("shakeEnabled", shakeToggle), ("reduced", reducedToggle), ("reduceFlashing", reduceFlashingToggle), ("fullscreen", fullscreenToggle),
                ("integerScale", scaleSelector), ("controlBindings", bindings), ("masterValue", masterValue), ("musicValue", musicValue),
                ("sfxValue", sfxValue), ("shakeValue", shakeValue), ("closeButton", close.button));
            root.gameObject.SetActive(false);
            return settings;
        }

        static RectTransform CreateSettingRow(Transform parent, string name, float y)
        {
            var row = CreateRect(name, parent);
            Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(LeftColumnCenter, y), new Vector2(ColumnWidth, SettingsRowPitch));
            return row;
        }

        static TMP_Text CreateRowLabel(RectTransform row, string name, string text, float x, float width)
        {
            var label = CreateText(name, row, text, 25f, UiPalette.Text, TextAlignmentOptions.Left);
            Anchor(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(width, SettingsRowPitch));
            return label;
        }

        static IntegerScaleDropdown CreateScaleSelector(Transform parent, float y)
        {
            var row = CreateSettingRow(parent, "PixelScale", y);
            CreateRowLabel(row, "Label", "Piksel ölçeği", 0f, 96f * 4f);
            var previous = CreateButton("Previous", row, "<", new Vector2(104f * 4f, 0f), new Vector2(16f * 4f, 16f * 4f), new Vector2(0f, 0.5f), false);
            var scale = CreateText("Value", row, "1x", 23f, UiPalette.Accent, TextAlignmentOptions.Center);
            Anchor(scale.rectTransform, new Vector2(0f, 0.5f), new Vector2(120f * 4f, 0f), new Vector2(40f * 4f, SettingsRowPitch));
            var next = CreateButton("Next", row, ">", new Vector2(160f * 4f, 0f), new Vector2(16f * 4f, 16f * 4f), new Vector2(0f, 0.5f), false);
            var selector = row.gameObject.AddComponent<IntegerScaleDropdown>();
            Set(selector, ("previous", previous.button), ("next", next.button), ("label", scale));
            return selector;
        }

        static ScrollRect CreateBindingScroll(Transform parent)
        {
            var viewport = CreateRect("BindingViewport", parent);
            // Sağ sütun: durum satırının altından Geri düğmesinin üstüne kadar (y 66..-86 px).
            Anchor(viewport, new Vector2(0.5f, 0.5f), new Vector2(RightColumnCenter, -10f * 4f), new Vector2(ColumnWidth, 152f * 4f));
            viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.18f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = CreateRect("BindingRows", viewport);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f; layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var follower = viewport.gameObject.AddComponent<ScrollRectSelectionFollower>();
            Set(follower, ("scrollRect", scroll));
            return scroll;
        }

        static Slider CreateSettingSlider(Transform parent, string label, float y, out TMP_Text value)
        {
            var row = CreateSettingRow(parent, label + "Row", y);
            CreateRowLabel(row, label, label, 0f, 96f * 4f);
            var sliderRect = CreateRect(label + "Slider", row);
            Anchor(sliderRect, new Vector2(0f, 0.5f), new Vector2(104f * 4f, 0f), new Vector2(76f * 4f, 4f * 4f));
            var track = CreateRect("Track", sliderRect);
            Stretch(track);
            track.gameObject.AddComponent<Image>().color = UiPalette.Empty;
            var fill = CreateRect("Fill", track);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(1f, 1f); fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
            fill.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            var handle = CreateRect("Handle", sliderRect);
            handle.sizeDelta = new Vector2(4f * 4f, 10f * 4f);
            handle.gameObject.AddComponent<Image>().color = Color.white;
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0f; slider.maxValue = 1f;
            slider.colors = SelectionColors(UiPalette.Text);
            value = CreateText(label + "Value", row, "100%", 23f, UiPalette.Accent, TextAlignmentOptions.Right);
            Anchor(value.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(32f * 4f, SettingsRowPitch));
            return slider;
        }

        static Toggle CreateSettingToggle(Transform parent, string label, float y)
        {
            var rect = CreateSettingRow(parent, label + "Toggle", y);
            var bg = CreateRect("Box", rect);
            Anchor(bg, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f * 4f, 8f * 4f));
            var image = bg.gameObject.AddComponent<Image>(); image.color = Color.white;
            var check = CreateRect("Check", bg);
            Stretch(check);
            check.offsetMin = new Vector2(8f, 8f); check.offsetMax = new Vector2(-8f, -8f);
            check.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            CreateRowLabel(rect, "Label", label, 14f * 4f, 200f * 4f);
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = image; toggle.graphic = check.GetComponent<Image>(); toggle.isOn = false;
            toggle.colors = SelectionColors(UiPalette.Empty);
            return toggle;
        }

        /// <summary>Gamepad seçimi görünür olsun: seçili/üzerinde durumda hedef grafik vurgu rengine döner.</summary>
        static ColorBlock SelectionColors(Color normal)
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = normal;
            colors.highlightedColor = UiPalette.Accent;
            colors.selectedColor = UiPalette.Accent;
            colors.pressedColor = UiPalette.Text;
            colors.disabledColor = UiPalette.Empty;
            colors.fadeDuration = 0.08f;
            return colors;
        }

        static void BuildEndScene()
        {
            var scene = NewMenuScene(out var canvas);
            var heading = CreateText("Heading", canvas, "", 84f, UiPalette.Text, TextAlignmentOptions.Center);
            Anchor(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(1600f, 80f));
            heading.characterSpacing = 8f;
            var rule = CreateRect("Rule", canvas);
            Anchor(rule, new Vector2(0.5f, 0.5f), new Vector2(0f, 112f), new Vector2(160f, 8f));
            rule.gameObject.AddComponent<Image>().color = UiPalette.Accent;
            var summary = CreateText("Summary", canvas, "", 36f, UiPalette.TextDim, TextAlignmentOptions.Center);
            Anchor(summary.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(1600f, 80f));
            var back = CreateButton("Title", canvas, "Başlık ekranına dön", new Vector2(0f, -32f));
            var end = canvas.gameObject.AddComponent<EndScreen>();
            Set(end, ("headingLabel", heading), ("summaryLabel", summary), ("titleButton", back.button), ("buttonLabel", back.label));
            NormalizeCanvasToVirtualPixels(canvas);
            OrganizeMenuScene(scene);
            EditorSceneManager.SaveScene(scene, MenuSceneDir + "/End.unity");
        }

        static void OrganizeMenuScene(UnityEngine.SceneManagement.Scene scene)
        {
            Transform managers = NewSceneGroup("_Managers");
            NewSceneGroup("_Environment");
            NewSceneGroup("_Gameplay");
            Transform ui = NewSceneGroup("_UI");
            NewSceneGroup("_Lighting");
            Transform cameraGroup = NewSceneGroup("_Camera");
            NewSceneGroup("_Debug");
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.transform.parent != null || root.name.StartsWith("_", System.StringComparison.Ordinal)) continue;
                Transform target = root.GetComponentInChildren<Camera>(true) != null ? cameraGroup
                    : root.GetComponentInChildren<Canvas>(true) != null || root.GetComponentInChildren<EventSystem>(true) != null ? ui
                    : managers;
                root.transform.SetParent(target, true);
            }
        }

        static Transform NewSceneGroup(string name)
        {
            var group = new GameObject(name);
            return group.transform;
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

        public static void NormalizeCanvasToVirtualPixels(RectTransform canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.referenceResolution = Reference;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // UI sprite'ları 16 PPU: 1 sprite pikseli = 1 sanal piksel; 9-slice kenarları (6 px) 37.5 px'e şişmez.
            scaler.referencePixelsPerUnit = 16f;
            foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect == canvas) continue;
                // offsetMin/offsetMax, anchoredPosition ve sizeDelta'dan türer; onları ayrıca bölmek ölçeği 16'ya çıkarıyordu.
                rect.anchoredPosition /= 4f;
                rect.sizeDelta /= 4f;
            }
            foreach (var layout in canvas.GetComponentsInChildren<LayoutGroup>(true))
            {
                var padding = layout.padding;
                padding.left = Mathf.RoundToInt(padding.left / 4f);
                padding.right = Mathf.RoundToInt(padding.right / 4f);
                padding.top = Mathf.RoundToInt(padding.top / 4f);
                padding.bottom = Mathf.RoundToInt(padding.bottom / 4f);
                layout.padding = padding;
                if (layout is HorizontalOrVerticalLayoutGroup row) row.spacing /= 4f;
                if (layout is GridLayoutGroup grid) { grid.cellSize /= 4f; grid.spacing /= 4f; }
            }
            foreach (var item in canvas.GetComponentsInChildren<LayoutElement>(true))
            {
                if (item.minWidth >= 0f) item.minWidth /= 4f;
                if (item.minHeight >= 0f) item.minHeight /= 4f;
                if (item.preferredWidth >= 0f) item.preferredWidth /= 4f;
                if (item.preferredHeight >= 0f) item.preferredHeight /= 4f;
            }
            foreach (var outline in canvas.GetComponentsInChildren<Outline>(true))
                outline.effectDistance = new Vector2(1f, -1f);
            var head = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAtlasFactory.HeadPath);
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAtlasFactory.BodyPath);
            foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                bool heading = TextRoles.IsHeading(text.gameObject.name, text.text);
                text.font = heading ? head : body;
                text.fontSize = heading ? 43f : 56f / 3f;
                text.enableAutoSizing = false;
                text.characterSpacing = 0f;
                if (text.gameObject.name.IndexOf("bossname", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    text.overflowMode = TextOverflowModes.Overflow;
            }
        }

        static RectTransform CreateCanvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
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
            bar.offsetMin = new Vector2(8f, 8f);
            bar.offsetMax = new Vector2(-8f, -8f);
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
            bool heading = TextRoles.IsHeading(name, text);
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(heading ? FontAtlasFactory.HeadPath : FontAtlasFactory.BodyPath);
            label.fontSize = heading ? 43f : 56f / 3f;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.characterSpacing = 0f;
            label.enableAutoSizing = false;
            label.raycastTarget = false;
            label.gameObject.AddComponent<TextPixelSnap>();
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.025f, 0.03f, 0.045f, 0.96f);
            outline.effectDistance = new Vector2(1f, -1f);
            return label;
        }

        /// <summary>Menü düğmesi: 160x20 oyun px; Jersey satır yüksekliği (20 px) kutuya tam oturur.</summary>
        static readonly Vector2 MenuButtonSize = new Vector2(160f * 4f, 20f * 4f);

        static (Button button, TMP_Text label) CreateButton(string name, Transform parent, string text, Vector2 position) =>
            CreateButton(name, parent, text, position, MenuButtonSize);

        static (Button button, TMP_Text label) CreateButton(string name, Transform parent, string text, Vector2 position, Vector2 size) =>
            CreateButton(name, parent, text, position, size, new Vector2(0.5f, 0.5f), true);

        static (Button button, TMP_Text label) CreateButton(string name, Transform parent, string text, Vector2 position, Vector2 size,
            Vector2 anchor, bool hookCursor)
        {
            var rect = CreateRect(name, parent);
            Anchor(rect, anchor, position, size);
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
            if (!hookCursor) return (button, label);
            // Seçim sırasında etiketin yanında kanca imleci görünür (16 px, sprite'ın doğal boyu).
            var cursor = CreateRect("HookCursor", rect);
            Anchor(cursor, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(64f, 64f));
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
