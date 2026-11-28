using Game.Core;
using Game.Combat;
using Game.Hook;
using Game.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;

namespace Game.Dialogue
{
    /// <summary>Kılıç olaylarını repliklere ve dünya uzayı balonuna bağlar.</summary>
    public class SwordVoice : MonoBehaviour
    {
        [SerializeField] SwordLineSet lines;
        [SerializeField] GrappleHook hook;
        [SerializeField] SwordVoiceEvents swordEvents;
        [SerializeField] SwordAttack swordAttack;
        [SerializeField, FormerlySerializedAs("sword")] Transform hookVisual;
        [SerializeField] GameEvent deathEvent;
        [SerializeField] GameEvent respawnEvent;
        [Tooltip("Hareketsizlik ve balon takibi için oyuncu. Boşsa bileşenin sahibi kullanılır.")]
        [SerializeField] Transform player;
        [Tooltip("Balonun kılıca göre konumu.")]
        [SerializeField] Vector3 bubbleOffset = new Vector3(0f, 0.8f, 0f);
        [Tooltip("Kılıç elde iken balonun oyuncu merkezine göre konumu; John'un başının üstü.")]
        [SerializeField] Vector3 headBubbleOffset = new Vector3(0f, 2.75f, 0f);

        /// <summary>Balon yazı boyu; ~0.45 birim satır (16 PPU'da ~7 px), oyun ölçeğinde okunur.</summary>
        public const float BubbleFontSize = 8.5f;

        /// <summary>Şu an gösterilen replik; yoksa null.</summary>
        public string CurrentLine { get; private set; }

        LineSelector selector;
        HookState previousState;
        bool hasThrown;
        bool hasLaunched;
        bool idleSpoken;
        float lastLaunchTime;
        float idleElapsed;
        Vector3 lastPlayerPosition;
        GameObject bubble;
        SpriteRenderer background;
        TextMeshPro label;
        Sprite bubbleSprite;
        Texture2D bubbleTexture;
        float typeElapsed;
        float displayRemaining;
        float lastShieldHint = float.NegativeInfinity;
        int shieldHintCount;
        readonly List<SwordCue> pendingCues = new List<SwordCue>();

        void Awake()
        {
            selector = new LineSelector();
            if (swordAttack == null) swordAttack = GetComponent<SwordAttack>();
            if (player == null) player = transform;
            lastPlayerPosition = player.position;
            CreateBubble();
        }

        void OnEnable()
        {
            if (hook != null)
            {
                previousState = hook.State;
                hook.StateChanged += OnHookStateChanged;
            }
            if (swordEvents != null) { swordEvents.HitLanded += OnSwordHit; swordEvents.SwingMissed += OnSwordMiss; }
            if (swordAttack != null) swordAttack.BlockedHitOccurred += OnBlockedHit;
            if (deathEvent != null) deathEvent.Register(OnDeath);
            if (respawnEvent != null) respawnEvent.Register(OnRespawn);
        }

        void OnDisable()
        {
            if (hook != null) hook.StateChanged -= OnHookStateChanged;
            if (swordEvents != null) { swordEvents.HitLanded -= OnSwordHit; swordEvents.SwingMissed -= OnSwordMiss; }
            if (swordAttack != null) swordAttack.BlockedHitOccurred -= OnBlockedHit;
            if (deathEvent != null) deathEvent.Unregister(OnDeath);
            if (respawnEvent != null) respawnEvent.Unregister(OnRespawn);
        }

        void Update()
        {
            FlushCueQueue();
            UpdateIdle();
            UpdateBubble();
        }

        void OnHookStateChanged(HookState next)
        {
            if (previousState == HookState.InHand && next == HookState.Thrown && !hasThrown)
            {
                hasThrown = true;
                Speak(SwordCue.FirstThrow);
            }
            else if (previousState == HookState.Thrown && next == HookState.Stuck)
            {
                var chained = hasLaunched && lines != null && Time.time - lastLaunchTime <= lines.chainWindow;
                Speak(chained ? SwordCue.ChainLaunch : SwordCue.Stick);
            }
            else if (previousState == HookState.Thrown && next == HookState.Returning)
            {
                Speak(SwordCue.Miss);
            }
            else if (previousState == HookState.Pulling && next == HookState.Launch)
            {
                QueueCue(SwordCue.Launch);
                QueueCue(SwordCue.FirstLaunchSuccess);
                hasLaunched = true;
                lastLaunchTime = Time.time;
            }
            previousState = next;
        }

        void OnDeath() => Speak(SwordCue.Death);
        void OnRespawn() => Speak(SwordCue.Respawn);
        void OnSwordHit() => Speak(SwordCue.HitLanded);
        void OnSwordMiss() => Speak(SwordCue.SwingMissed);

        void OnBlockedHit(Vector2 point, Vector2 direction)
        {
            if (lines == null || !SfxSelection.CanSpeakShieldHint(Time.time, lastShieldHint, shieldHintCount, lines.shieldHintCooldown, lines.shieldHintLimit)) return;
            shieldHintCount++;
            lastShieldHint = Time.time;
            Speak(SwordCue.BlockedHitHint);
        }

        public void TriggerCue(SwordCue cue) => QueueCue(cue);

        void QueueCue(SwordCue cue)
        {
            if (!pendingCues.Contains(cue)) pendingCues.Add(cue);
        }

        void FlushCueQueue()
        {
            if (pendingCues.Count == 0) return;
            var selected = selector != null && lines != null
                ? selector.SelectHighest(lines, pendingCues.ToArray(), Time.time)
                : null;
            pendingCues.Clear();
            if (selected == null) return;
            ShowLine(selected);
        }

        void Speak(SwordCue cue)
        {
            if (selector == null || lines == null) return;
            var selected = selector.Select(lines, cue, Time.time);
            if (selected == null) return;
            ShowLine(selected);
        }

        void ShowLine(string selected)
        {
            CurrentLine = selected;
            typeElapsed = 0f;
            displayRemaining = lines.displayBaseSeconds + selected.Length * lines.displaySecondsPerCharacter;
            if (label == null || label.font == null)
            {
                if (bubble != null) bubble.SetActive(false);
                return;
            }
            if (bubble != null) bubble.SetActive(true);
            label.text = string.Empty;
            FitBubble(selected);
        }

        void UpdateBubble()
        {
            if (CurrentLine == null) return;
            if (bubble != null && bubble.activeSelf)
            {
                bubble.transform.position = BubbleAnchor();
                bubble.transform.rotation = Quaternion.identity;
                if (label != null)
                {
                    typeElapsed += Time.deltaTime * (lines != null ? lines.charactersPerSecond : 1f);
                    var count = Mathf.Min(CurrentLine.Length, Mathf.FloorToInt(typeElapsed));
                    if (label.text.Length != count) label.text = CurrentLine.Substring(0, count);
                }
            }
            displayRemaining -= Time.deltaTime;
            if (displayRemaining <= 0f)
            {
                if (bubble != null) bubble.SetActive(false);
                CurrentLine = null;
            }
        }

        /// <summary>Kılıç elde iken balon John'un başının üstünde durur (gövdeyi kapatmaz); kanca uçtayken kılıcın üstünde.</summary>
        Vector3 BubbleAnchor()
        {
            bool swordInHand = hook == null || hook.State == HookState.InHand;
            if (swordInHand && player != null) return player.position + headBubbleOffset;
            var follow = hookVisual != null ? hookVisual : transform;
            return follow.position + bubbleOffset;
        }

        void UpdateIdle()
        {
            var position = player.position;
            var threshold = lines != null ? lines.movementThreshold : 0f;
            if ((position - lastPlayerPosition).sqrMagnitude > threshold * threshold)
            {
                idleElapsed = 0f;
                idleSpoken = false;
                lastPlayerPosition = position;
                return;
            }
            idleElapsed += Time.deltaTime;
            if (!idleSpoken && lines != null && idleElapsed >= lines.idleSeconds)
            {
                idleSpoken = true;
                Speak(SwordCue.Idle);
            }
        }

        void CreateBubble()
        {
            // TMP_Settings.defaultFontAsset, TMP Essential Resources kurulu değilse NullReference atar.
            // Kurulum Tools/Kanca/Projeyi Kur'dadır; burada yalnız çökmemek için önce ayar dosyasına bakılır.
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            var defaultFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Pixelify Sans Bitmap") ??
                (settings != null ? TMP_Settings.defaultFontAsset : null);
            if (defaultFont == null)
            {
                Debug.LogWarning("[SwordVoice] TMP varsayılan fontu yok; replik yalnız CurrentLine'da tutulacak.", this);
                return;
            }

            bubble = new GameObject("SwordVoiceBubble");
            bubble.transform.SetParent(null);
            bubble.SetActive(false);

            bubbleTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "SwordVoiceBubbleTexture" };
            bubbleTexture.SetPixel(0, 0, new Color(0.08f, 0.07f, 0.1f, 0.9f));
            bubbleTexture.Apply();
            bubbleSprite = Sprite.Create(bubbleTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            bubbleSprite.name = "SwordVoiceBubbleSprite";

            var backgroundObject = new GameObject("Background");
            backgroundObject.transform.SetParent(bubble.transform, false);
            background = backgroundObject.AddComponent<SpriteRenderer>();
            background.sprite = bubbleSprite;
            background.sortingLayerName = "UI_World";
            background.sortingOrder = 0;

            var textObject = new GameObject("Text");
            textObject.transform.SetParent(bubble.transform, false);
            label = textObject.AddComponent<TextMeshPro>();
            label.font = defaultFont;
            // TextMeshPro (3D) yazı boyunu 0.1 ile ölçekler: 0.32 satırı ~0.04 birim yapıyordu,
            // replik piksel kamerada iki nokta gibi görünen boş koyu kutuya dönüşüyordu.
            label.fontSize = BubbleFontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.sortingLayerID = SortingLayer.NameToID("UI_World");
            label.sortingOrder = 1;
        }

        void FitBubble(string text)
        {
            if (background == null || label == null || label.font == null) return;
            // Kısıtsız ölçü kısa replikte dar balon verir; uzun replik 5 birimde sarılır.
            var size = label.GetPreferredValues(text);
            if (size.x > 7f) size = label.GetPreferredValues(text, 7f, 0f);
            var width = Mathf.Clamp(size.x + 0.3f, 0.8f, 7.3f);
            var height = Mathf.Max(3.2f, Mathf.Min(size.y + 0.2f, 3.6f));
            background.transform.localScale = new Vector3(width, height, 1f);
            label.rectTransform.sizeDelta = new Vector2(width - 0.2f, height - 0.1f);
        }

        void OnDestroy()
        {
            if (bubble != null) Destroy(bubble);
            if (bubbleSprite != null) Destroy(bubbleSprite);
            if (bubbleTexture != null) Destroy(bubbleTexture);
        }
    }
}
