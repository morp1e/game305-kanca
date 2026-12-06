using Game.Hook;
using Game.Player;
using UnityEngine;

namespace Game.Feedback
{
    /// <summary>Kanca eli ile uçuşan kanca başı arasındaki zinciri gösterir.</summary>
    public class GrappleChainVisual : MonoBehaviour
    {
        [SerializeField, Tooltip("Kancanın durumunu ve etkin noktasını sağlayan bileşen. Ö")]
        GrappleHook hook;
        [SerializeField, Tooltip("Zincirin oyuncu elindeki başlangıç noktası. Ö")]
        Transform startAnchor;
        [SerializeField, Tooltip("Zincirin uçan veya saplı kanca başındaki bitiş noktası. Ö")]
        Transform endAnchor;
        [SerializeField, Tooltip("Yatay döşenecek zincir bağlantı sprite'ı. Boşsa yer tutucu üretilir. Ö")]
        Sprite linkSprite;
        [SerializeField, Tooltip("Sprite'ın piksel başına birim ölçeği. Ö")]
        float pixelsPerUnit = 16f;
        [SerializeField, Tooltip("Zincirin bir bağlantı yüksekliğindeki kalınlığı, birim. Ö")]
        float width = 8f / 16f;
        [SerializeField, Tooltip("Kanca başının çizim sırasına eklenecek değer. Ö")]
        int sortingOrderOffset;
        [SerializeField, Tooltip("Zincir sprite'ının rengi. Ö")]
        Color tint = new Color(0.92f, 0.96f, 1f, 1f);
        [SerializeField, Tooltip("Kullanılacak zincir SpriteRenderer. Boşsa çocuk nesne oluşturulur. Ö")]
        SpriteRenderer chainRenderer;
        [SerializeField, Tooltip("Halka periyodu, piksel. Halkalar bu aralıkla tek tek dizilir. Ö")]
        float linkPeriodPixels = 8f;
        [SerializeField, Tooltip("Atışta zincirin yan dalga genliği, birim. Ö")]
        float throwWaveAmplitude = 0.16f;
        [SerializeField, Tooltip("Atış dalgasının zincir boyunca tur sayısı. Ö")]
        float throwWaveCycles = 1.5f;
        [SerializeField, Tooltip("Geri dönüşte zincirin aşağı sarkma miktarı, birim. Ö")]
        float returnSag = 0.35f;
        [SerializeField, Tooltip("Saplanınca kanca başından ele koşan gerilme dalgasının genliği, birim. Ö")]
        float stuckPulseAmplitude = 0.12f;
        [SerializeField, Tooltip("Gerilme dalgasının sönme süresi, saniye. Ö")]
        float stuckPulseDuration = 0.16f;
        [SerializeField, Tooltip("John'un çekiş karelerinde zincirin çıktığı el noktası, sprite pikseli (sol alt köken). Ö")]
        Vector2 pullHandSocketPixels = new Vector2(54f, 46f);

        Texture2D generatedTexture;
        Sprite generatedSprite;
        float launchPulseRemaining;
        Vector2 launchPulseAnchor;
        float stateTime;
        Transform linkRoot;
        readonly System.Collections.Generic.List<SpriteRenderer> links = new System.Collections.Generic.List<SpriteRenderer>();
        SpriteRenderer bodyRenderer;
        SpriteRenderer headRenderer;
        Material highlightMaterial;
        readonly System.Collections.Generic.List<SpriteRenderer> linkHighlights = new System.Collections.Generic.List<SpriteRenderer>();

        /// <summary>Son yenilemede görünen halka sayısı (test ve QA için).</summary>
        public int VisibleLinkCount { get; private set; }

        void Awake()
        {
            EnsureRenderer();
        }

        void OnEnable()
        {
            if (hook != null) hook.StateChanged += OnStateChanged;
            ApplyVisibility();
        }

        void OnDisable()
        {
            if (hook != null) hook.StateChanged -= OnStateChanged;
            if (chainRenderer != null) chainRenderer.enabled = false;
            HideLinks(0);
        }

        void OnDestroy()
        {
            DestroyGenerated(generatedSprite);
            DestroyGenerated(generatedTexture);
            DestroyGenerated(highlightMaterial);
        }

        // Edit modunda gecikmeli Destroy çalışmaz, testlerde sızıntı olmasın.
        static void DestroyGenerated(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }

        void LateUpdate()
        {
            launchPulseRemaining = Mathf.Max(0f, launchPulseRemaining - Time.deltaTime);
            stateTime += Time.deltaTime;
            RefreshNow();
        }

        /// <summary>RenderTexture tabanlı QA çekimlerinde zincir hizasını anında günceller.</summary>
        public void RefreshNow()
        {
            if (chainRenderer == null) return;
            // Tek parça döşeme yalnız şablondur; zinciri tek tek halkalar çizer.
            chainRenderer.enabled = false;
            if (hook == null || endAnchor == null || (!IsVisibleState(hook.State) && launchPulseRemaining <= 0f))
            {
                HideLinks(0);
                return;
            }

            var start = ResolveStartPoint();
            // Saplıyken uç dünya noktasıdır; kanca başı oyuncuyla taşınsa bile zincir kısalır.
            Vector2 end = GrappleHook.IsAnchoredState(hook.State) ? hook.ActivePoint : (Vector2)endAnchor.position;
            if (hook.State == HookState.InHand && launchPulseRemaining > 0f)
            {
                float duration = hook.Tuning != null ? Mathf.Max(0.01f, hook.Tuning.chainResponseDuration) : 0.2f;
                float retract = 1f - launchPulseRemaining / duration;
                end = Vector2.Lerp(launchPulseAnchor, start, Mathf.Clamp01(retract));
            }

            GrappleChainMath.Compute(start, end, out _, out _, out var length);
            float spacing = Mathf.Max(0.01f, linkPeriodPixels / Mathf.Max(1f, pixelsPerUnit));
            int count = GrappleChainMath.LinkCount(length, spacing);
            if (count == 0)
            {
                HideLinks(0);
                return;
            }

            ResolveShape(out float wave, out float cycles, out float phase, out float sag);
            EnsureLinks(count);
            ApplySortingOrder();
            for (int i = 0; i < count; i++)
            {
                // Halkalar kanca ucundan ele doğru sabit aralıkla dizilir; zincir kısaldıkça eldeki halkalar kaybolur.
                float distanceFromEnd = (i + 0.5f) * spacing;
                float t = Mathf.Clamp01(1f - distanceFromEnd / length);
                Vector2 point = GrappleChainMath.CurvePoint(start, end, t, wave, cycles, phase, sag);
                Vector2 ahead = GrappleChainMath.CurvePoint(start, end, Mathf.Clamp01(t + 0.02f), wave, cycles, phase, sag);
                Vector2 behind = GrappleChainMath.CurvePoint(start, end, Mathf.Clamp01(t - 0.02f), wave, cycles, phase, sag);
                Vector2 tangent = ahead - behind;
                float angle = tangent.sqrMagnitude > 1e-8f ? Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg : 0f;
                SpriteRenderer link = links[i];
                link.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle));
                float spriteHeight = link.sprite != null ? Mathf.Max(0.01f, link.sprite.bounds.size.y) : 0.3125f;
                link.transform.localScale = new Vector3(1f, width / spriteHeight, 1f);
                link.enabled = true;
                link.color = tint;
                SpriteRenderer highlight = linkHighlights[i];
                highlight.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 0f, angle));
                highlight.transform.localScale = link.transform.localScale * 1.35f;
                highlight.enabled = true;
            }
            HideLinks(count);
            VisibleLinkCount = count;
        }

        void ResolveShape(out float wave, out float cycles, out float phase, out float sag)
        {
            wave = 0f; cycles = 1f; phase = 0f; sag = 0f;
            switch (hook.State)
            {
                case HookState.Thrown:
                    // Atış: zincir kanca başının arkasından dalgalanarak açılır.
                    wave = throwWaveAmplitude;
                    cycles = throwWaveCycles;
                    phase = stateTime * 40f;
                    break;
                case HookState.Stuck:
                    // Saplanma: kısa, sönen gerilme dalgası; sonra zincir dümdüz gerilir.
                    float k = stuckPulseDuration <= 0f ? 1f : Mathf.Clamp01(stateTime / stuckPulseDuration);
                    wave = stuckPulseAmplitude * (1f - k);
                    cycles = 2.5f;
                    phase = stateTime * 60f;
                    break;
                case HookState.Returning:
                    sag = returnSag;
                    wave = throwWaveAmplitude * 0.5f;
                    cycles = 1f;
                    phase = stateTime * 25f;
                    break;
                case HookState.InHand:
                    sag = returnSag * 0.5f;
                    break;
            }
        }

        void EnsureLinks(int count)
        {
            if (linkRoot == null)
            {
                var root = new GameObject("GrappleChainLinks");
                root.transform.SetParent(transform, false);
                linkRoot = root.transform;
            }
            while (links.Count < count)
            {
                var child = new GameObject("Link" + links.Count);
                child.transform.SetParent(linkRoot, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = linkSprite != null ? linkSprite : chainRenderer.sprite;
                renderer.drawMode = SpriteDrawMode.Simple;
                renderer.enabled = false;
                links.Add(renderer);

                var highlightObject = new GameObject("LinkHighlight" + linkHighlights.Count);
                highlightObject.transform.SetParent(linkRoot, false);
                var highlight = highlightObject.AddComponent<SpriteRenderer>();
                highlight.sprite = renderer.sprite;
                highlight.sortingLayerID = renderer.sortingLayerID;
                highlight.sortingOrder = renderer.sortingOrder - 1;
                Shader shader = Shader.Find("Game/VFX/WhiteSpriteFlash");
                if (shader != null)
                {
                    if (highlightMaterial == null) highlightMaterial = new Material(shader) { name = "GrappleChainHighlightRuntime" };
                    highlight.sharedMaterial = highlightMaterial;
                }
                highlight.color = new Color(0.72f, 0.82f, 0.96f, 1f);
                highlight.enabled = false;
                linkHighlights.Add(highlight);
            }
        }

        void HideLinks(int fromIndex)
        {
            for (int i = fromIndex; i < links.Count; i++)
            {
                if (links[i] != null) links[i].enabled = false;
                if (linkHighlights[i] != null) linkHighlights[i].enabled = false;
            }
            if (fromIndex == 0) VisibleLinkCount = 0;
        }

        Vector2 ResolveStartPoint()
        {
            // Çekişte John'un çizili elindeki zincir ucu gerçek zincirin başlangıcıdır; iki zincir üst üste binmez.
            if (GrappleHook.IsAnchoredState(hook.State))
            {
                if (bodyRenderer == null)
                {
                    var driver = hook.GetComponentInChildren<PlayerAnimDriver>(true);
                    if (driver != null) bodyRenderer = driver.GetComponent<SpriteRenderer>();
                }
                if (bodyRenderer != null && bodyRenderer.sprite != null && bodyRenderer.enabled)
                    return GrappleChainMath.SpriteSocketWorld(bodyRenderer.transform, bodyRenderer.sprite,
                        pullHandSocketPixels, bodyRenderer.flipX);
            }
            return ResolveStartAnchor().position;
        }

        void OnStateChanged(HookState state)
        {
            stateTime = 0f;
            if (hook != null && hook.Tuning != null)
            {
                if (state == HookState.Launch)
                {
                    launchPulseRemaining = hook.Tuning.chainResponseDuration;
                    launchPulseAnchor = endAnchor != null ? endAnchor.position : hook.ActivePoint;
                }
            }
            ApplyVisibility();
        }

        /// <summary>Renderer'ı oluşturur ve testlerde açıkça başlatılabilmesini sağlar.</summary>
        public void EnsureRenderer()
        {
            if (chainRenderer == null)
            {
                var child = new GameObject("GrappleChain");
                child.transform.SetParent(transform, false);
                chainRenderer = child.AddComponent<SpriteRenderer>();
            }

            if (linkSprite == null)
            {
                CreatePlaceholderSprite();
                linkSprite = generatedSprite;
            }

            chainRenderer.sprite = linkSprite;
            chainRenderer.drawMode = SpriteDrawMode.Tiled;
            chainRenderer.tileMode = SpriteTileMode.Continuous;
            chainRenderer.color = tint;
            chainRenderer.enabled = false;
            ApplySortingOrder();
        }

        Transform ResolveStartAnchor()
        {
            if (startAnchor != null) return startAnchor;

            var armRig = hook.GetComponentInParent<PlayerArmRig>();
            if (armRig == null) armRig = hook.GetComponentInChildren<PlayerArmRig>();
            if (armRig != null && armRig.HookHandTip != null) return armRig.HookHandTip;
            return hook.transform;
        }

        void CreatePlaceholderSprite()
        {
            const int textureWidth = 8;
            const int textureHeight = 6;
            generatedTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false)
            {
                name = "GrappleChainPlaceholder",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            var clear = new Color(0f, 0f, 0f, 0f);
            var dark = new Color(0.22f, 0.24f, 0.27f, 1f);
            var light = new Color(0.68f, 0.7f, 0.72f, 1f);
            var pixels = new Color[textureWidth * textureHeight];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = clear;

            // İki iç içe halka yatay döşemede bağlantı zinciri izlenimi verir.
            SetPixel(pixels, textureWidth, 1, 2, dark);
            SetPixel(pixels, textureWidth, 2, 1, dark);
            SetPixel(pixels, textureWidth, 3, 1, light);
            SetPixel(pixels, textureWidth, 4, 2, dark);
            SetPixel(pixels, textureWidth, 4, 3, dark);
            SetPixel(pixels, textureWidth, 3, 4, dark);
            SetPixel(pixels, textureWidth, 2, 4, light);
            SetPixel(pixels, textureWidth, 1, 3, dark);
            SetPixel(pixels, textureWidth, 5, 2, light);
            SetPixel(pixels, textureWidth, 6, 1, dark);
            SetPixel(pixels, textureWidth, 7, 1, dark);
            SetPixel(pixels, textureWidth, 7, 2, light);
            SetPixel(pixels, textureWidth, 7, 3, dark);
            SetPixel(pixels, textureWidth, 6, 4, dark);
            SetPixel(pixels, textureWidth, 5, 3, dark);

            generatedTexture.SetPixels(pixels);
            generatedTexture.Apply(false, false);
            generatedSprite = Sprite.Create(
                generatedTexture,
                new Rect(0f, 0f, textureWidth, textureHeight),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
            generatedSprite.name = "GrappleChainPlaceholder";
        }

        static void SetPixel(Color[] pixels, int textureWidth, int x, int y, Color color)
        {
            pixels[y * textureWidth + x] = color;
        }

        void ApplySortingOrder()
        {
            if (chainRenderer == null) return;
            if (headRenderer == null && endAnchor != null) headRenderer = endAnchor.GetComponentInChildren<SpriteRenderer>();
            if (headRenderer != null)
            {
                chainRenderer.sortingLayerID = headRenderer.sortingLayerID;
                chainRenderer.sortingOrder = headRenderer.sortingOrder + sortingOrderOffset;
            }
            else
            {
                chainRenderer.sortingOrder = sortingOrderOffset;
            }
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i] == null) continue;
                links[i].sortingLayerID = chainRenderer.sortingLayerID;
                links[i].sortingOrder = chainRenderer.sortingOrder;
                links[i].sharedMaterial = chainRenderer.sharedMaterial;
                if (i < linkHighlights.Count && linkHighlights[i] != null)
                {
                    linkHighlights[i].sortingLayerID = chainRenderer.sortingLayerID;
                    linkHighlights[i].sortingOrder = links[i].sortingOrder - 1;
                }
            }
        }

        void ApplyVisibility()
        {
            if (chainRenderer != null) chainRenderer.enabled = false;
            bool visible = hook != null && endAnchor != null &&
                (IsVisibleState(hook.State) || launchPulseRemaining > 0f);
            if (!visible) HideLinks(0);
        }

        static bool IsVisibleState(HookState state)
        {
            return state == HookState.Thrown
                || state == HookState.Stuck
                || state == HookState.Pulling
                || state == HookState.Launch
                || state == HookState.Reeling
                || state == HookState.Returning;
        }
    }
}
