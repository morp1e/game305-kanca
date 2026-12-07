using Game.Core;
using Game.Dialogue;
using Game.Story;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace Game.Editor.Story
{
    public static class StoryDataFactory
    {
        const string ResourceFolder = "Assets/_Project/Resources/Story";
        const string SequencePath = ResourceFolder + "/ChurchStory.asset";
        const string LinesPath = "Assets/_Project/Data/Dialogue/SwordLines.asset";
        const string SubtitleFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/Jersey 10 Bitmap.asset";

        [MenuItem("Tools/Necrosword/Content/Anlati Verisini Kur")]
        public static void BuildStoryData()
        {
            EnsureFolder("Assets/_Project/Resources", "Story");
            EnsureFolder("Assets/_Project/Data", "Dialogue");
            var lines = AssetDatabase.LoadAssetAtPath<SwordLineSet>(LinesPath);
            if (lines == null)
            {
                lines = ScriptableObject.CreateInstance<SwordLineSet>();
                AssetDatabase.CreateAsset(lines, LinesPath);
            }
            lines.EnsureCombatCues();
            lines.EnsureStoryCues();
            if (lines.Subtitles != null)
            {
                lines.Subtitles.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SubtitleFontPath);
                lines.Subtitles.fontSizeReferencePixels = 56f / 3f;
                lines.Subtitles.singleLineHeightReferencePixels = 28;
                lines.Subtitles.twoLineHeightReferencePixels = 48;
                lines.Subtitles.bottomOffsetReferencePixels = 8;
                lines.Subtitles.maximumWidthScreenFraction = 0.9f;
                lines.Subtitles.horizontalPaddingReferencePixels = 12;
                lines.Subtitles.backgroundAlpha = 0.68f;
            }
            EditorUtility.SetDirty(lines);

            var sequence = AssetDatabase.LoadAssetAtPath<StorySequence>(SequencePath);
            if (sequence == null)
            {
                sequence = ScriptableObject.CreateInstance<StorySequence>();
                AssetDatabase.CreateAsset(sequence, SequencePath);
            }
            sequence.levelScene = "Level_01";
            sequence.endScene = "End";
            sequence.openingCards = new[]
            {
                Card("Roma, 1657", "John, rahip ve tarih öğretmeniydi. Kılıç taşımayı hiç öğrenmedi."),
                Card("Kaçırılış", "Lazzaro ve askerleri onu şehrin dışındaki bir mağaraya götürdü."),
                Card("Eski kapı", "Lazzaro, John'u taş kapıyı açmaya zorladı. İçeriden bir şey aldı."),
                Card("Kilise", "John kaçtı ve kiliseye sığındı. Yanındaki yaşayan etten kılıç Nero, eski bir Roma askeriydi.")
            };
            sequence.endingCards = new[]
            {
                Card("Sessizlik", "Kalkanlı Ağır yere yığıldı. Kilise yeniden sessiz."),
                Card("Sonraki iz", "Lazzaro hâlâ dışarıda. Kan müritleri de onun peşinde.")
            };
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            sequence.pixelFont = settings != null ? TMP_Settings.defaultFontAsset : null;
            sequence.charactersPerSecond = 28f;
            sequence.bossFightStarted = AssetDatabase.LoadAssetAtPath<StringEvent>("Assets/_Project/Data/Events/Event_BossFightStarted.asset");
            sequence.bossHealth = AssetDatabase.LoadAssetAtPath<HealthEvent>("Assets/_Project/Data/Events/Event_BossHealth.asset");
            sequence.bossDefeated = AssetDatabase.LoadAssetAtPath<GameEvent>("Assets/_Project/Data/Events/Event_BossDefeated.asset");
            sequence.gameWon = AssetDatabase.LoadAssetAtPath<GameEvent>("Assets/_Project/Data/Events/Event_GameWon.asset");
            sequence.secondPhaseHealthRatio = 0.5f;
            EditorUtility.SetDirty(sequence);
            AssetDatabase.SaveAssets();
            Debug.Log("[StoryDataFactory] Hikâye ve kılıç replik verileri kuruldu.");
        }

        static StoryCard Card(string title, string text) => new StoryCard { heading = title, body = text };

        static void EnsureFolder(string parent, string name)
        {
            var path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
