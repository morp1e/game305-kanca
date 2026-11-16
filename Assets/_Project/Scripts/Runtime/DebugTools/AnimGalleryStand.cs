using Game.Visual;
using TMPro;
using UnityEngine;

namespace Game.DebugTools
{
    /// <summary>Fizik ve AI olmadan bir SpriteAnimSet içindeki klipleri sırayla gösterir.</summary>
    public sealed class AnimGalleryStand : MonoBehaviour
    {
        [SerializeField] SpriteAnimSet set;
        [SerializeField] SpriteAnimPlayer player;
        [SerializeField] TMP_Text label;
        [SerializeField, Min(0.1f)] float loopClipSeconds = 2f;

        int currentClipIndex = -1;
        float loopElapsed;

        public string ActiveClipName => set != null && set.clips != null && currentClipIndex >= 0 && currentClipIndex < set.clips.Length
            ? set.clips[currentClipIndex].name
            : string.Empty;

        void Awake()
        {
            if (player == null) player = GetComponentInChildren<SpriteAnimPlayer>();
            if (player != null)
            {
                player.ClipFinished += HandleClipFinished;
                player.SetFlip(false);
            }
            PlayNextClip();
        }

        void OnDestroy()
        {
            if (player != null) player.ClipFinished -= HandleClipFinished;
        }

        void Update()
        {
            if (set == null || currentClipIndex < 0 || currentClipIndex >= set.clips.Length) return;
            SpriteAnimClip clip = set.clips[currentClipIndex];
            if (clip == null || !clip.loop) return;
            loopElapsed += Time.deltaTime;
            if (loopElapsed >= Mathf.Max(0.1f, loopClipSeconds)) PlayNextClip();
        }

        void HandleClipFinished(string clipName)
        {
            if (set != null && currentClipIndex >= 0 && currentClipIndex < set.clips.Length &&
                set.clips[currentClipIndex] != null && set.clips[currentClipIndex].name == clipName)
                PlayNextClip();
        }

        void PlayNextClip()
        {
            if (set == null || player == null) return;
            currentClipIndex = DevSandboxMath.NextClipIndex(set.clips, currentClipIndex);
            if (currentClipIndex < 0)
            {
                if (label != null) label.text = set.name + "\nKlip yok";
                player.Stop();
                return;
            }

            SpriteAnimClip clip = set.clips[currentClipIndex];
            loopElapsed = 0f;
            player.Play(clip.name, true);
            if (label != null) label.text = set.name + "\n" + clip.name;
        }
    }
}
