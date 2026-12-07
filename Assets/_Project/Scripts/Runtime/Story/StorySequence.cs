using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Story
{
    [CreateAssetMenu(menuName = "Kanca/Story/Story Sequence", fileName = "ChurchStory")]
    public sealed class StorySequence : ScriptableObject
    {
        public string levelScene = "Level_01";
        public string endScene = "End";
        public StoryCard[] openingCards;
        public StoryCard[] endingCards;
        public TMP_FontAsset pixelFont;
        [Min(1f)] public float charactersPerSecond = 28f;
        [Min(0f)] public float advanceRepeatLockSeconds = 0.12f;
        public StringEvent bossFightStarted;
        public HealthEvent bossHealth;
        public GameEvent bossDefeated;
        public GameEvent gameWon;
        [Range(0f, 1f)] public float secondPhaseHealthRatio = 0.5f;
    }
}
