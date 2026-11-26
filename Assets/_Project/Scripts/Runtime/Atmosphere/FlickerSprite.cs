using UnityEngine;

namespace Game.Atmosphere
{
    public sealed class FlickerSprite : MonoBehaviour
    {
        [SerializeField] SpriteRenderer target;
        [SerializeField] Sprite[] frames;
        [SerializeField] float framesPerSecond = 10f;
        float elapsed;

        void Awake()
        {
            if (target == null) target = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (target == null || frames == null || frames.Length == 0) return;
            elapsed += Time.deltaTime;
            int index = Mathf.FloorToInt(elapsed * Mathf.Max(0.01f, framesPerSecond)) % frames.Length;
            target.sprite = frames[index];
        }

        public void Configure(Sprite[] spriteFrames, float fps)
        {
            frames = spriteFrames;
            framesPerSecond = Mathf.Max(0.01f, fps);
            if (target == null) target = GetComponent<SpriteRenderer>();
            if (target != null && frames != null && frames.Length > 0) target.sprite = frames[0];
        }
    }
}
