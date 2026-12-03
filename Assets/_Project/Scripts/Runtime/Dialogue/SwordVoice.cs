using System.Collections.Generic;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Hook;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Dialogue
{
    /// <summary>Nero olaylarını replik seçimine ve ekran altyazısına bağlar.</summary>
    public class SwordVoice : MonoBehaviour
    {
        [SerializeField] SwordLineSet lines;
        [SerializeField] GrappleHook hook;
        [SerializeField] SwordVoiceEvents swordEvents;
        [SerializeField] SwordAttack swordAttack;
        [SerializeField, FormerlySerializedAs("sword")] Transform hookVisual;
        [SerializeField] GameEvent deathEvent;
        [SerializeField] GameEvent respawnEvent;
        [SerializeField] Transform player;

        public string CurrentLine { get; private set; }
        LineSelector selector;
        HookState previousState;
        bool hasThrown;
        bool hasLaunched;
        bool idleSpoken;
        float lastLaunchTime;
        float idleElapsed;
        Vector3 lastPlayerPosition;
        int currentPriority = int.MinValue;
        DialogueLinePresenter presenter;
        MonoBehaviour presenterComponent;
        readonly List<SwordCue> pendingCues = new List<SwordCue>();

        void Awake()
        {
            selector = new LineSelector();
            if (swordAttack == null) swordAttack = GetComponent<SwordAttack>();
            if (player == null) player = transform;
            lastPlayerPosition = player.position;
        }

        void OnEnable()
        {
            if (hook != null) { previousState = hook.State; hook.StateChanged += OnHookStateChanged; }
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
            if (CurrentLine != null && lines != null)
            {
                if (presenterComponent == null || !presenter.IsPresenting) { CurrentLine = null; currentPriority = int.MinValue; }
            }
            FlushCueQueue();
            UpdateIdle(Time.deltaTime);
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
            else if (previousState == HookState.Thrown && next == HookState.Returning) Speak(SwordCue.Miss);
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
            if (lines == null || !SfxSelection.CanSpeakShieldHint(Time.time, float.NegativeInfinity, 0, lines.shieldHintCooldown, lines.shieldHintLimit)) return;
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
            if (CurrentLine != null)
                pendingCues.RemoveAll(cue => IsCritical(cue) && lines.GetCue(cue) != null && lines.GetCue(cue).priority <= currentPriority);
            if (pendingCues.Count == 0) return;
            var selected = selector != null && lines != null ? selector.SelectHighest(lines, pendingCues.ToArray(), Time.time) : null;
            pendingCues.Clear();
            if (selected != null) Present(selected, selector.LastSelectedCue);
        }

        void Speak(SwordCue cue)
        {
            if (selector == null || lines == null) return;
            var entry = lines.GetCue(cue);
            if (entry == null || (CurrentLine != null && entry.priority < currentPriority)) return;
            bool critical = IsCritical(cue);
            if (critical && CurrentLine != null && entry.priority <= currentPriority) return;
            var selected = selector.Select(lines, cue, Time.time, critical);
            if (selected != null) Present(selected, cue);
        }

        static bool IsCritical(SwordCue cue) => cue == SwordCue.FirstThrow || cue == SwordCue.FirstBrute ||
            cue == SwordCue.FirstBanshee || cue == SwordCue.FirstBloodAcolyte || cue == SwordCue.FirstBreakableWall ||
            cue == SwordCue.FirstLaunchSuccess || cue == SwordCue.BossEntrance || cue == SwordCue.BossSecondPhase ||
            cue == SwordCue.BossDefeated;

        void Present(string line, SwordCue cue)
        {
            var entry = lines.GetCue(cue);
            int priority = entry != null ? entry.priority : 0;
            if (CurrentLine != null && priority < currentPriority) return;
            if (presenterComponent == null) ResolvePresenter();
            if (presenter == null || presenterComponent == null || !presenter.ShowLine(line, priority)) return;
            CurrentLine = line;
            currentPriority = priority;
        }

        void ResolvePresenter()
        {
            presenter = null;
            presenterComponent = null;
            var components = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < components.Length; i++)
            {
                if (!(components[i] is DialogueLinePresenter candidate)) continue;
                presenter = candidate;
                presenterComponent = components[i];
                return;
            }
        }

        void UpdateIdle(float deltaTime)
        {
            if (player == null) return;
            var position = player.position;
            var threshold = lines != null ? lines.movementThreshold : 0f;
            if ((position - lastPlayerPosition).sqrMagnitude > threshold * threshold)
            {
                idleElapsed = 0f;
                idleSpoken = false;
                lastPlayerPosition = position;
                return;
            }
            idleElapsed += deltaTime;
            if (!idleSpoken && lines != null && idleElapsed >= lines.idleSeconds)
            {
                idleSpoken = true;
                Speak(SwordCue.Idle);
            }
        }
    }
}
