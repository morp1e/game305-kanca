using System;
using System.Collections;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine;
using Game.Player;

namespace Game.Combat
{
    public sealed class SwordVisual : MonoBehaviour
    {
        [Serializable] public struct SlashVisual { public Sprite[] frames; }
        [SerializeField, Tooltip("Üç adıma atanacak animasyon kareleri; doluysa procedural hilal kapanır.")] SlashVisual[] spriteSteps = new SlashVisual[3];
        [SerializeField, Tooltip("Opsiyonel Animator; slash1, slash2 ve slash3 state/tag adlarını kullanır.")] Animator animator;
        [SerializeField, Tooltip("Adım başına Aseprite animasyon klibi; klip adı slash1, slash2 veya slash3 olur.")] AnimationClip[] clipSteps = new AnimationClip[3];
        PlayableGraph clipGraph;
        AnimationPlayableOutput clipOutput;
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] SpriteRenderer bladeSpriteRenderer;
        [SerializeField] Sprite bladeSprite;
        [SerializeField] MeshFilter meshFilter;
        [SerializeField] MeshRenderer meshRenderer;
        [SerializeField] ParticleSystem spark;
        [SerializeField] SwordTuning tuning;
        [SerializeField, Tooltip("Atanmış oyuncu gövde seti kılıcı çiziyorsa gri kutu bıçağı gizle.")] bool hideBladeSprite;
        [SerializeField] Material sparkMaterial;
        Mesh mesh;
        Material generatedMaterial;
        Material generatedSparkMaterial;
        Coroutine spriteRoutine;
        Coroutine proceduralRoutine;
        PlayerCombat attack;
        LaunchStrikeWindow launchStrike;
        float lastAimAngle;
        float lastArc;
        float lastAlpha;
        float lastHandTipDistance;
        Vector3 slashBaseScale = Vector3.one;
        bool hasSmearGeometry;
        bool bladeSuppressed;
        bool slashActive;
        Transform gripAnchor;
        Color defaultSparkColor = Color.white;
        Color slashBaseColor = Color.white;
        Color activeSlashColor = Color.white;
        public int CurrentSpriteFrame { get; private set; } = -1;
        /// <summary>Yay gövdenin (1) ve kılıcın (0/2) önünde çizilir.</summary>
        public const int SlashSortingOrder = 5;
        /// <summary>Kombo adımına göre yay rengi ve ek ölçeği: 1. düz, 2. ters ve soğuk, 3. bitiriş geniş ve parlak.</summary>
        public static Color StepTint(int step) => step == 1 ? new Color(1f, 0.82f, 0.78f, 0.95f) : step == 2 ? new Color(1f, 1f, 0.92f, 1f) : new Color(1f, 0.92f, 0.86f, 0.95f);
        public static float StepScaleBoost(int step) => step == 2 ? 1.18f : 1f;

        public void SetBladeSuppressed(bool suppressed)
        {
            bladeSuppressed = suppressed;
            UpdateBladeVisibility();
        }

        public Transform GripAnchor => gripAnchor;

        public void BindGripAnchor(Transform anchor)
        {
            gripAnchor = anchor;
            if (anchor == null || bladeSpriteRenderer == null || bladeSpriteRenderer.transform == anchor) return;
            Transform bladeTransform = bladeSpriteRenderer.transform;
            if (bladeTransform.parent == anchor) return;
            Vector3 scale = bladeTransform.localScale;
            bladeTransform.SetParent(anchor, false);
            bladeTransform.localPosition = Vector3.zero;
            bladeTransform.localRotation = Quaternion.identity;
            bladeTransform.localScale = scale;
        }

        void SetSlashActive(bool active)
        {
            slashActive = active;
            UpdateBladeVisibility();
        }

        void UpdateBladeVisibility()
        {
            if (bladeSpriteRenderer != null)
                bladeSpriteRenderer.enabled = bladeSprite != null && (slashActive || !bladeSuppressed);
        }

        void Awake()
        {
            if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (hideBladeSprite && spriteRenderer != null) spriteRenderer.enabled = false;
            if (spriteRenderer != null) slashBaseColor = spriteRenderer.color;
            slashBaseScale = transform.localScale;
            ConfigureBladeSprite();
            mesh = new Mesh { name = "SwordProceduralSmear" };
            if (meshFilter != null) meshFilter.sharedMesh = mesh;
            if (meshRenderer != null)
            {
                Shader shader = FindSpriteShader();
                if (shader != null) { generatedMaterial = new Material(shader); meshRenderer.sharedMaterial = generatedMaterial; }
                meshRenderer.sortingOrder = 3;
            }
            if (spriteRenderer != null)
            {
                // Savuruş yayı ışık kaynağıdır: 2D ışıkla karartılırsa koyu kırmızı kareler sahnede kaybolur.
                if (generatedMaterial != null) spriteRenderer.sharedMaterial = generatedMaterial;
                spriteRenderer.sortingOrder = SlashSortingOrder;
            }
            if (UsesAnyClip())
            {
                if (animator == null) animator = GetComponentInChildren<Animator>();
                if (animator == null)
                {
                    GameObject animationTarget = spriteRenderer != null ? spriteRenderer.gameObject : gameObject;
                    animator = animationTarget.AddComponent<Animator>();
                }
                clipGraph = PlayableGraph.Create("SwordVisualClips");
                clipOutput = AnimationPlayableOutput.Create(clipGraph, "SwordVisualClip", animator);
            }
            if (spark == null) spark = GetComponentInChildren<ParticleSystem>();
            if (spark == null)
            {
                var sparkObject = new GameObject("HitSparks");
                sparkObject.transform.SetParent(transform, false);
                spark = sparkObject.AddComponent<ParticleSystem>();
            }
            var main = spark.main;
            defaultSparkColor = main.startColor.color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            if (tuning != null) { main.startLifetime = tuning.sparkLifetime; main.startSpeed = tuning.sparkSpeed; main.startSize = tuning.sparkSize; main.maxParticles = Mathf.Max(1, tuning.finisherSparkCount); }
            var emission = spark.emission; emission.enabled = false;
            var sparkRenderer = spark.GetComponent<ParticleSystemRenderer>();
            if (sparkRenderer != null)
            {
                sparkRenderer.sortingOrder = 4;
                if (sparkMaterial == null && tuning != null) sparkMaterial = tuning.sparkMaterial;
                sparkRenderer.sharedMaterial = sparkMaterial != null ? sparkMaterial : CreateSparkMaterial();
            }
            attack = GetComponentInParent<PlayerCombat>();
            if (gripAnchor == null)
            {
                PlayerArmRig rig = GetComponentInParent<PlayerArmRig>();
                if (rig != null) BindGripAnchor(rig.SwordHandTip);
            }
            launchStrike = GetComponentInParent<LaunchStrikeWindow>();
            if (attack != null) { attack.SlashStarted += BeginSlash; attack.HitOccurred += OnHit; }
        }

        void OnDestroy()
        { if (attack != null) { attack.SlashStarted -= BeginSlash; attack.HitOccurred -= OnHit; } if (clipGraph.IsValid()) clipGraph.Destroy(); if (mesh != null) Destroy(mesh); if (generatedMaterial != null) Destroy(generatedMaterial); if (generatedSparkMaterial != null) Destroy(generatedSparkMaterial); }

        Material CreateSparkMaterial()
        {
            Shader shader = FindSpriteShader();
            if (shader == null) return null;
            generatedSparkMaterial = new Material(shader) { name = "SwordSparkRuntime" };
            return generatedSparkMaterial;
        }

        static Shader FindSpriteShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            return shader;
        }

        public bool UsesSpriteStep(int step) => spriteSteps != null && step >= 0 && step < spriteSteps.Length && spriteSteps[step].frames != null && spriteSteps[step].frames.Length > 0;
        public bool UsesClipStep(int step) => clipSteps != null && step >= 0 && step < clipSteps.Length && clipSteps[step] != null;
        bool UsesAnyClip() { if (clipSteps == null) return false; for (int i = 0; i < clipSteps.Length; i++) if (clipSteps[i] != null) return true; return false; }
        public bool UsesProceduralStep(int step) => !UsesSpriteStep(step) && !UsesClipStep(step) && (animator == null || animator.runtimeAnimatorController == null || !animator.HasState(0, Animator.StringToHash("slash" + (step + 1))));
        public void SetStepSprites(int step, Sprite[] frames)
        { if (step < 0 || step >= 3) return; if (spriteSteps == null || spriteSteps.Length != 3) spriteSteps = new SlashVisual[3]; spriteSteps[step].frames = frames; }
        public static int StepFromTag(string tag) => tag == "slash1" ? 0 : tag == "slash2" ? 1 : tag == "slash3" ? 2 : -1;
        public static int StepFromAnimationName(string name) => StepFromTag(name);

        public void BeginSlash(int step, Vector2 origin, float aimAngle, float arc, float windup,
            float activeDuration, float handTipDistance)
        {
            SetSlashActive(true);
            transform.position = origin;
            transform.localScale = slashBaseScale;
            if (proceduralRoutine != null) StopCoroutine(proceduralRoutine);
            StopSprites();
            activeSlashColor = launchStrike != null && launchStrike.IsActive && tuning != null
                    ? tuning.launchStrikeSparkColor
                    : slashBaseColor;
            if (spriteRenderer != null) spriteRenderer.color = activeSlashColor;
            hasSmearGeometry = false;
            ClearMesh();
            if (UsesProceduralStep(step))
            {
                float initialArc = arc * Mathf.SmoothStep(0.15f, 1f, 0f);
                BuildMesh(aimAngle, initialArc, 1f, handTipDistance);
                if (meshRenderer != null) meshRenderer.enabled = true;
            }
            proceduralRoutine = StartCoroutine(RenderAfterWindup(step, aimAngle, arc, windup,
                activeDuration, handTipDistance));
        }

        IEnumerator RenderAfterWindup(int step, float aim, float arc, float windup, float active,
            float handTipDistance)
        {
            if (windup > 0f) yield return new WaitForSeconds(windup);
            if (UsesSpriteStep(step))
            {
                StartSprites(step, aim, arc);
                yield return WaitForVisibleDuration(active + 2f / 50f);
                StopSprites();
                if (hideBladeSprite && spriteRenderer != null) spriteRenderer.enabled = false;
            }
            else if (UsesClipStep(step) && clipGraph.IsValid())
            {
                transform.rotation = Quaternion.Euler(0f, 0f, aim);
                if (spriteRenderer != null) spriteRenderer.enabled = true;
                AnimationClipPlayable playable = AnimationClipPlayable.Create(clipGraph, clipSteps[step]);
                clipOutput.SetSourcePlayable(playable);
                clipGraph.Play();
                yield return WaitForVisibleDuration(active + 2f / 50f);
                clipGraph.Stop();
                clipGraph.DestroySubgraph(playable);
                if (hideBladeSprite && spriteRenderer != null) spriteRenderer.enabled = false;
            }
            else if (animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash("slash" + (step + 1))))
            {
                transform.rotation = Quaternion.Euler(0f, 0f, aim);
                if (spriteRenderer != null) spriteRenderer.enabled = true;
                animator.Play("slash" + (step + 1), 0, 0f);
                yield return WaitForVisibleDuration(active + 2f / 50f);
            }
            else
            {
                transform.rotation = Quaternion.identity;
                if (meshRenderer != null) meshRenderer.enabled = true;
                yield return Procedural(aim, arc, active + 2f / 50f, handTipDistance);
            }
            ClearMesh(); proceduralRoutine = null;
            SetSlashActive(false);
        }

        IEnumerator Procedural(float aimAngle, float arc, float duration, float handTipDistance)
        {
            float elapsed = 0f;
            float visible = Mathf.Max(0.001f, duration);
            while (elapsed < visible)
            {
                if (HitstopService.Instance != null && HitstopService.Instance.IsActive) { yield return null; continue; }
                float progress = Mathf.Clamp01(elapsed / visible);
                float openArc = arc * Mathf.SmoothStep(0.15f, 1f, progress);
                float fadeStart = Mathf.Clamp01(1f - (tuning != null ? tuning.smearFadeSeconds : 0.05f) / visible);
                float fade = progress < fadeStart ? 1f : 1f - (progress - fadeStart) / Mathf.Max(0.001f, 1f - fadeStart);
                BuildMesh(aimAngle, openArc, fade, handTipDistance);
                elapsed += Time.deltaTime;
                yield return null;
            }

            while (HitstopService.Instance != null && HitstopService.Instance.IsActive)
                yield return null;

            ClearMesh();
        }

        static IEnumerator WaitForVisibleDuration(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (HitstopService.Instance == null || !HitstopService.Instance.IsActive)
                    elapsed += Time.deltaTime;
                yield return null;
            }
        }

        void BuildMesh(float aim, float arc, float alpha, float handTipDistance)
        {
            if (mesh == null || tuning == null) return;
            lastAimAngle = aim;
            lastArc = arc;
            lastAlpha = alpha;
            lastHandTipDistance = handTipDistance;
            hasSmearGeometry = true;
            int segments = Mathf.Max(3, Mathf.CeilToInt(arc / 8f));
            var vertices = new Vector3[(segments + 1) * 2];
            var colors = new Color[vertices.Length];
            var triangles = new int[segments * 6];
            GetSmearRadii(tuning.BladeHitboxLength(tuning.bladeRadius), handTipDistance, out float inner, out float outer);
            for (int i = 0; i <= segments; i++)
            {
                float angle = (aim - arc * 0.5f + arc * i / segments) * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                vertices[i * 2] = direction * inner; vertices[i * 2 + 1] = direction * outer;
                Color color = tuning.smearColor; color.a *= alpha; colors[i * 2] = colors[i * 2 + 1] = color;
                if (i < segments)
                { int t = i * 6, v = i * 2; triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v + 1; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2; }
            }
            mesh.Clear(); mesh.vertices = vertices; mesh.colors = colors; mesh.triangles = triangles; mesh.RecalculateBounds();
        }

        void StartSprites(int step, float aimAngle, float arc)
        {
            StopSprites();
            if (spriteRenderer == null) return;
            transform.rotation = Quaternion.Euler(0f, 0f, aimAngle);
            float referenceArc = tuning != null && tuning.groundAttacks != null && tuning.groundAttacks.Length > 0
                ? Mathf.Max(Mathf.Epsilon, tuning.groundAttacks[0].visualArcDegrees)
                : Mathf.Max(Mathf.Epsilon, arc);
            float scaleFactor = (Mathf.Max(0f, arc) / referenceArc) * StepScaleBoost(step);
            transform.localScale = new Vector3(slashBaseScale.x * scaleFactor,
                slashBaseScale.y * scaleFactor, slashBaseScale.z);
            // Yay, vuruş kutusuyla aynı yönde çizilir: ters savuruşta (ikinci vuruş ya da
            // sola nişanda aynalanan yay) çizim dikey çevrilir; 180° dönüşle birlikte bu yatay aynadır.
            spriteRenderer.flipY = PlayerCombat.SwingDirectionFor(step, aimAngle) < 0;
            spriteRenderer.color = activeSlashColor * StepTint(step);
            spriteRenderer.enabled = true;
            if (meshRenderer != null) meshRenderer.enabled = false;
            CurrentSpriteFrame = -1;
            spriteRoutine = StartCoroutine(AnimateSprites(step));
        }
        IEnumerator AnimateSprites(int step)
        {
            Sprite[] frames = spriteSteps[step].frames;
            for (int i = 0; i < frames.Length; i++)
            {
                CurrentSpriteFrame = i;
                spriteRenderer.sprite = frames[i];
                yield return new WaitForSeconds(tuning != null ? tuning.spriteFrameSeconds : 0f);
            }
            spriteRenderer.sprite = null;
            CurrentSpriteFrame = -1;
            spriteRoutine = null;
        }
        void StopSprites()
        {
            if (spriteRoutine != null) StopCoroutine(spriteRoutine);
            spriteRoutine = null;
            CurrentSpriteFrame = -1;
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = null;
                spriteRenderer.color = slashBaseColor;
                spriteRenderer.flipX = false;
                spriteRenderer.flipY = false;
            }
            transform.rotation = Quaternion.identity;
            transform.localScale = slashBaseScale;
        }

        void ConfigureBladeSprite()
        {
            if (bladeSpriteRenderer == null) return;
            bladeSpriteRenderer.sprite = bladeSprite;
            UpdateBladeVisibility();
            bladeSpriteRenderer.sortingOrder = 3;
            if (bladeSprite != null && tuning != null)
            {
                float scale = Mathf.Max(0f, tuning.bladeVisualScale);
                bladeSpriteRenderer.transform.localScale = Vector3.one * scale;
            }
        }
        void OnHit(Vector2 point, Vector2 direction, bool killed)
        {
            if (spark != null)
            {
                var main = spark.main;
                main.startColor = attack != null && attack.LastHitWasLaunchStrike && tuning != null
                    ? tuning.launchStrikeSparkColor
                    : defaultSparkColor;
                spark.transform.position = point;
                spark.transform.right = direction;
                spark.Emit(killed || attack != null && attack.LastHitWasLaunchStrike
                    ? (tuning != null ? tuning.finisherSparkCount : 12)
                    : (tuning != null ? tuning.sparkCount : 7));
            }

            if (HitstopService.Instance != null && HitstopService.Instance.IsActive)
            {
                if (proceduralRoutine != null && mesh != null && mesh.vertexCount == 0 && hasSmearGeometry)
                {
                    BuildMesh(lastAimAngle, lastArc, lastAlpha, lastHandTipDistance);
                    if (meshRenderer != null) meshRenderer.enabled = true;
                }
                StartCoroutine(ClearHeldMeshAfterHitstop());
            }
        }

        IEnumerator ClearHeldMeshAfterHitstop()
        {
            while (HitstopService.Instance != null && HitstopService.Instance.IsActive)
                yield return null;

            if (proceduralRoutine == null) ClearMesh();
        }
        void ClearMesh() { if (mesh != null) mesh.Clear(); if (meshRenderer != null) meshRenderer.enabled = false; }

        public static void GetSmearRadii(float bladeLength, float handTipDistance,
            out float inner, out float outer)
        {
            outer = Mathf.Max(0f, bladeLength);
            inner = Mathf.Min(outer, Mathf.Max(0f, Mathf.Min(handTipDistance, outer * 0.12f)));
        }
    }
}
