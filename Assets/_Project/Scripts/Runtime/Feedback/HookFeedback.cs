using Game.Core;
using Game.Hook;
using Game.Player;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Feedback
{
    /// <summary>Kancanın görsel geri bildirimi: nişan çizgisi, kanca izi ve çekiş itkisi.</summary>
    public class HookFeedback : MonoBehaviour
    {
        [SerializeField] GrappleHook hook;
        [SerializeField] HookFeedbackTuning tuning = new HookFeedbackTuning();
        [SerializeField, FormerlySerializedAs("sword")] Transform hookVisual;
        [SerializeField] LineRenderer aimLine;
        [SerializeField] LineRenderer aimOutline;
        [SerializeField] TrailRenderer trail;
        [SerializeField] Vector2Event kickEvent;
        [SerializeField, Tooltip("Nişan çizgisinin rengi. Ö")]
        Color aimColor = Color.yellow;
        [SerializeField, Tooltip("İz rengi. Ö")]
        Color trailColor = new Color(0.35f, 0.85f, 1f, 1f);
        [SerializeField, Tooltip("Kanca izinin süresi, saniye. Ö")]
        float trailTime = 0.3f;
        [SerializeField, Tooltip("Kancanın uçuş süresini görünür kılmak için gereken en kısa iz süresi, saniye. Ö")]
        float minimumTrailTime = 0.3f;
        [SerializeField, Tooltip("Nişan çizgisinin kalınlığı, 1/16 unit. Ö")]
        float aimWidth = 1f / 16f;
        [SerializeField, Tooltip("Kesikli doku genişliği, piksel. Ö")]
        int dashTextureWidth = 8;
        [SerializeField, Tooltip("Kesikli doku içindeki çizgi uzunluğu, piksel. Ö")]
        int dashLength = 4;

        Texture2D dashTexture;
        Material generatedMaterial;
        Material generatedTrailMaterial;
        bool trailWasEmitting;
        HookAimPattern currentPattern;
        SpriteRenderer reticleRenderer;
        SpriteRenderer lockFlashRenderer;
        SpriteRenderer rangeMarkerRenderer;
        SpriteRenderer assistHighlightRenderer;
        SpriteRenderer reticleOutlineRenderer;
        Sprite reticleSprite;
        Vector2 lastPointerScreen;
        bool hasPointerSample;
        float lastPointerMoveTime = float.NegativeInfinity;
        float lockFlashStartTime = float.NegativeInfinity;
        bool aimAlways;
        /// <summary>Nişan çizgisinin son hesaplanan görünürlüğü (0..1).</summary>
        public float AimVisibility { get; private set; }
        public HookAimState CurrentAimState { get; private set; } = HookAimState.None;

        void Awake()
        {
            if (aimLine == null) aimLine = CreateAimLine();
            if (aimOutline == null) aimOutline = CreateAimOutline();
            if (trail == null) trail = CreateTrail();
            aimAlways = tuning != null && !string.IsNullOrEmpty(tuning.aimAlwaysPreferenceKey)
                && PlayerPrefs.GetInt(tuning.aimAlwaysPreferenceKey, 0) == 1;
            if (hook != null && hook.AimReticle != null)
                reticleRenderer = hook.AimReticle.GetComponent<SpriteRenderer>();
            reticleSprite = Resources.Load<Sprite>("HookReticle");
            if (reticleRenderer != null && reticleSprite != null) reticleRenderer.sprite = reticleSprite;
            ConfigureAimLine();
            ConfigureTrail();
            ApplyTrailState();
            SetHookVisualVisible(IsHookVisible(hook != null ? hook.State : HookState.InHand));
            SetReticleVisible(hook == null || hook.State == HookState.InHand);
            UpdateAimLine();
        }

        void OnEnable()
        {
            if (hook != null) hook.StateChanged += OnStateChanged;
            ApplyTrailState();
            SetHookVisualVisible(IsHookVisible(hook != null ? hook.State : HookState.InHand));
            SetReticleVisible(hook == null || hook.State == HookState.InHand);
        }

        void OnDisable()
        {
            if (hook != null) hook.StateChanged -= OnStateChanged;
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
                trailWasEmitting = false;
            }
        }

        void OnDestroy()
        {
            if (dashTexture != null) Destroy(dashTexture);
            if (generatedMaterial != null) Destroy(generatedMaterial);
            if (generatedTrailMaterial != null) Destroy(generatedTrailMaterial);
        }

        void Update()
        {
            RefreshNow();
        }

        /// <summary>Updates hook feedback immediately for a rendered QA snapshot.</summary>
        public void RefreshNow()
        {
            UpdateAimLine();
            UpdateLockFlash();
            UpdateTrailPosition();
            ApplyTrailState();
        }

        /// <summary>Erişilebilirlik: nişan çizgisini sürekli gösterir.</summary>
        public void SetAimAlways(bool value) => aimAlways = value;

        /// <summary>Testler ve QA çekimi için imleç hareketini şimdi olmuş sayar.</summary>
        public void MarkPointerActivity() => lastPointerMoveTime = Time.unscaledTime;

        void SamplePointerActivity()
        {
            if (hook == null) return;
            var screen = hook.PointerScreen;
            if (hasPointerSample && (screen - lastPointerScreen).sqrMagnitude > 0.25f)
                lastPointerMoveTime = Time.unscaledTime;
            lastPointerScreen = screen;
            hasPointerSample = true;
        }

        void UpdateLockFlash()
        {
            if (tuning == null) return;
            var alpha = HookFeedbackMath.LockFlashAlpha(Time.unscaledTime - lockFlashStartTime, tuning.lockFlashSeconds);
            if (alpha <= 0f)
            {
                if (lockFlashRenderer != null) lockFlashRenderer.enabled = false;
                return;
            }
            if (lockFlashRenderer == null) lockFlashRenderer = CreateLockFlash();
            if (lockFlashRenderer == null) return;
            lockFlashRenderer.enabled = true;
            lockFlashRenderer.transform.position = hook.ActivePoint;
            var color = tuning.lockFlashColor;
            color.a *= alpha;
            lockFlashRenderer.color = color;
        }

        SpriteRenderer CreateLockFlash()
        {
            var index = HookFeedbackMath.Index(HookAimState.Hookable);
            if (tuning.icons == null || index >= tuning.icons.Length || tuning.icons[index] == null) return null;
            var child = new GameObject("HookLockFlash");
            child.transform.SetParent(transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = tuning.icons[index];
            renderer.sortingLayerName = "UI_World";
            renderer.sortingOrder = 10;
            return renderer;
        }

        void UpdateTrailPosition()
        {
            if (trail != null && hookVisual != null)
                trail.transform.position = hookVisual.position;
        }

        void OnStateChanged(HookState state)
        {
            ApplyTrailState(state);
            if (state == HookState.Stuck) lockFlashStartTime = Time.unscaledTime;
            SetHookVisualVisible(IsHookVisible(state));
            SetReticleVisible(state == HookState.InHand);
            // Yön saplanılan yüzey noktasından alınır.
            if (state == HookState.Pulling && kickEvent != null)
            {
                var direction = (hook.ActivePoint - (Vector2)transform.position).normalized;
                kickEvent.Raise(direction);
            }
        }

        LineRenderer CreateAimLine()
        {
            var child = new GameObject("AimLine");
            child.transform.SetParent(transform, false);
            return child.AddComponent<LineRenderer>();
        }

        TrailRenderer CreateTrail()
        {
            var child = new GameObject("HookTrail");
            child.transform.SetParent(transform, false);
            return child.AddComponent<TrailRenderer>();
        }

        LineRenderer CreateAimOutline()
        {
            var child = new GameObject("AimLineOutline");
            child.transform.SetParent(transform, false);
            return child.AddComponent<LineRenderer>();
        }

        void ConfigureAimLine()
        {
            aimLine.positionCount = 2;
            aimLine.useWorldSpace = true;
            aimLine.startWidth = tuning != null ? tuning.lineWidth : aimWidth;
            aimLine.endWidth = tuning != null ? tuning.lineWidth * tuning.lineEndWidthMultiplier : aimWidth;
            aimLine.textureMode = LineTextureMode.Tile;
            aimLine.sortingLayerName = "UI_World";
            var lineColor = tuning != null ? tuning.lineColor : aimColor;
            aimLine.startColor = lineColor;
            aimLine.endColor = lineColor;
            currentPattern = HookAimPattern.Dashed;
            dashTexture = CreateTexture(currentPattern);
            var shader = FindSpriteShader();
            if (shader != null)
            {
                generatedMaterial = new Material(shader);
                generatedMaterial.mainTexture = dashTexture;
                aimLine.material = generatedMaterial;
                aimOutline.material = generatedMaterial;
            }
            aimLine.enabled = false;
            aimOutline.positionCount = 2;
            aimOutline.useWorldSpace = true;
            aimOutline.textureMode = LineTextureMode.Tile;
            aimOutline.sortingLayerName = "UI_World";
            aimOutline.sortingOrder = aimLine.sortingOrder - 1;
            aimOutline.startWidth = aimLine.startWidth + 2f / 16f;
            aimOutline.endWidth = aimLine.endWidth + 2f / 16f;
            var outlineColor = tuning != null ? tuning.lineOutlineColor : new Color(0.035f, 0.025f, 0.07f, 1f);
            aimOutline.startColor = aimOutline.endColor = outlineColor;
            aimOutline.enabled = false;
        }

        void ConfigureTrail()
        {
            if (trail.sharedMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                if (shader != null)
                {
                    generatedTrailMaterial = new Material(shader) { name = "HookTrailRuntime" };
                    trail.sharedMaterial = generatedTrailMaterial;
                }
            }
            trail.time = Mathf.Max(trailTime, minimumTrailTime);
            trail.widthMultiplier = HookThickness();
            trail.widthCurve = HookFeedbackMath.TrailWidth;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(trailColor, 0f), new GradientColorKey(trailColor, 1f) },
                new[] { new GradientAlphaKey(trailColor.a, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.emitting = false;
        }

        static Shader FindSpriteShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            return shader;
        }

        float HookThickness()
        {
            if (hookVisual != null)
            {
                var sprite = hookVisual.GetComponentInChildren<SpriteRenderer>();
                if (sprite != null) return sprite.bounds.size.y;
            }
            return aimWidth;
        }

        void ApplyTrailState()
        {
            ApplyTrailState(hook != null ? hook.State : HookState.InHand);
        }

        void ApplyTrailState(HookState state)
        {
            // Zincir zaten eli kanca başına bağlar; iz ikinci, çubuk gibi bir çizgi üretirdi.
            const bool shouldEmit = false;
            if (trail != null && shouldEmit != trailWasEmitting)
            {
                trail.emitting = false;
                trail.Clear();
                UpdateTrailPosition();
                trail.emitting = shouldEmit;
                trailWasEmitting = shouldEmit;
            }
            else if (trail != null && !shouldEmit)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }

        static bool IsHookVisible(HookState state) => state == HookState.Thrown
            || state == HookState.Stuck || state == HookState.Pulling || state == HookState.Reeling;

        void SetReticleVisible(bool visible)
        {
            if (reticleRenderer == null && hook != null && hook.AimReticle != null)
                reticleRenderer = hook.AimReticle.GetComponent<SpriteRenderer>();
            if (reticleRenderer != null) reticleRenderer.enabled = visible;
            if (reticleOutlineRenderer != null) reticleOutlineRenderer.enabled = visible;
        }

        void SetHookVisualVisible(bool visible)
        {
            if (hookVisual != null && hookVisual.gameObject.activeSelf != visible)
                hookVisual.gameObject.SetActive(visible);
        }

        void UpdateAimLine()
        {
            if (aimLine == null || hook == null || hook.State != HookState.InHand || hookVisual == null)
            {
                if (aimLine != null) aimLine.enabled = false;
                if (aimOutline != null) aimOutline.enabled = false;
                SetReticleVisible(hook == null || hook.State == HookState.InHand);
                return;
            }

            SetReticleVisible(true);
            SamplePointerActivity();
            var result = hook.GetAimResult();
            AimVisibility = tuning == null ? 1f : HookFeedbackMath.AimAlpha(
                aimAlways, false, Time.unscaledTime - lastPointerMoveTime,
                tuning.pointerActivitySeconds, tuning.fadeSeconds);
            aimLine.enabled = AimVisibility > 0f;
            if (aimOutline != null)
            {
                aimOutline.enabled = aimLine.enabled;
                aimOutline.SetPosition(0, AimOrigin());
                aimOutline.SetPosition(1, result.EndPoint);
                var outline = tuning != null ? tuning.lineOutlineColor : new Color(0.035f, 0.025f, 0.07f, 1f);
                outline.a *= AimVisibility;
                aimOutline.startColor = aimOutline.endColor = outline;
            }
            var color = tuning != null ? tuning.lineColor : aimColor;
            color.a *= AimVisibility * (tuning != null ? tuning.aimAlpha : 1f);
            var endColor = color;
            endColor.a *= 0.35f;
            aimLine.startColor = color;
            aimLine.endColor = endColor;
            aimLine.SetPosition(0, AimOrigin());
            aimLine.SetPosition(1, result.EndPoint);
            UpdateAimState(result.State);
            UpdateRangeMarker(result);
            UpdateAssistHighlight();
        }

        void UpdateRangeMarker(HookAimResult result)
        {
            if (result.State != HookAimState.OutOfRange || reticleRenderer == null)
            {
                if (rangeMarkerRenderer != null) rangeMarkerRenderer.enabled = false;
                return;
            }
            if (rangeMarkerRenderer == null)
            {
                var marker = new GameObject("HookRangeEndMarker");
                marker.transform.SetParent(transform, false);
                rangeMarkerRenderer = marker.AddComponent<SpriteRenderer>();
                rangeMarkerRenderer.sortingLayerName = "UI_World";
                rangeMarkerRenderer.sortingOrder = 11;
            }
            rangeMarkerRenderer.enabled = true;
            rangeMarkerRenderer.sprite = reticleRenderer.sprite;
            rangeMarkerRenderer.color = reticleRenderer.color;
            rangeMarkerRenderer.transform.position = result.EndPoint;
            rangeMarkerRenderer.transform.localScale = Vector3.one * (hook != null && hook.AimTuning != null
                ? hook.AimTuning.rangeEndMarkerSize : 0f);
        }

        void UpdateAssistHighlight()
        {
            if (hook == null || !hook.AssistedTargetPoint.HasValue || reticleRenderer == null)
            {
                if (assistHighlightRenderer != null) assistHighlightRenderer.enabled = false;
                return;
            }
            if (assistHighlightRenderer == null)
            {
                var marker = new GameObject("HookAssistHighlight");
                marker.transform.SetParent(transform, false);
                assistHighlightRenderer = marker.AddComponent<SpriteRenderer>();
                assistHighlightRenderer.sortingLayerName = "UI_World";
                assistHighlightRenderer.sortingOrder = 9;
            }
            assistHighlightRenderer.enabled = true;
            assistHighlightRenderer.sprite = reticleRenderer.sprite;
            assistHighlightRenderer.color = new Color(0.35f, 1f, 0.55f, 0.75f);
            assistHighlightRenderer.transform.position = hook.AssistedTargetPoint.Value;
        }

        Vector3 AimOrigin()
        {
            PlayerArmRig armRig = hook.GetComponent<PlayerArmRig>();
            if (armRig != null && armRig.HookHandTip != null) return armRig.HookHandTip.position;
            return hookVisual.position;
        }

        void UpdateAimState(HookAimState state)
        {
            CurrentAimState = state;
            if (reticleRenderer == null && hook != null && hook.AimReticle != null)
                reticleRenderer = hook.AimReticle.GetComponent<SpriteRenderer>();
            if (reticleRenderer == null) return;

            var index = HookFeedbackMath.Index(state);
            var color = HookFeedbackMath.ColorFor(tuning, state);
            reticleRenderer.color = color;
            if (reticleSprite != null) reticleRenderer.sprite = reticleSprite;
            else if (tuning != null && tuning.icons != null && index < tuning.icons.Length && tuning.icons[index] != null)
                reticleRenderer.sprite = tuning.icons[index];
            UpdateReticleOutline();

            var pattern = HookFeedbackMath.PatternFor(tuning, state);
            if (pattern == currentPattern || aimLine == null) return;
            currentPattern = pattern;
            if (dashTexture != null) Destroy(dashTexture);
            dashTexture = CreateTexture(pattern);
            if (generatedMaterial != null) generatedMaterial.mainTexture = dashTexture;
        }

        void UpdateReticleOutline()
        {
            if (reticleRenderer == null || reticleRenderer.sprite == null) return;
            if (reticleOutlineRenderer == null)
            {
                var outline = new GameObject("HookReticleOutline");
                outline.transform.SetParent(reticleRenderer.transform.parent, true);
                reticleOutlineRenderer = outline.AddComponent<SpriteRenderer>();
                reticleOutlineRenderer.sortingLayerID = reticleRenderer.sortingLayerID;
                reticleOutlineRenderer.sortingOrder = reticleRenderer.sortingOrder - 1;
            }
            reticleOutlineRenderer.sprite = reticleRenderer.sprite;
            reticleOutlineRenderer.color = new Color(0.035f, 0.025f, 0.07f, reticleRenderer.color.a);
            reticleOutlineRenderer.transform.position = reticleRenderer.transform.position;
            reticleOutlineRenderer.transform.rotation = reticleRenderer.transform.rotation;
            reticleOutlineRenderer.transform.localScale = reticleRenderer.transform.localScale * 1.5f;
        }

        Texture2D CreateTexture(HookAimPattern pattern)
        {
            var width = tuning != null ? tuning.textureWidth : dashTextureWidth;
            var dash = tuning != null ? tuning.dashLength : dashLength;
            var dot = tuning != null ? tuning.dotLength : 1;
            return HookFeedbackMath.CreatePatternTexture(width, pattern, dash, dot);
        }
    }
}
