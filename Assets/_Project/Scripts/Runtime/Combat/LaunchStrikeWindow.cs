using Game.Hook;
using Game.Player;
using UnityEngine;

namespace Game.Combat
{
    [DisallowMultipleComponent]
    public sealed class LaunchStrikeWindow : MonoBehaviour
    {
        [SerializeField] SwordTuning tuning;
        readonly LaunchStrikeLogic logic = new LaunchStrikeLogic();
        GrappleHook hook;
        PlayerHealth health;
        HookState previousHookState;

        public bool IsActive => logic.IsActive;
        public float Remaining => logic.Remaining;

        public void Configure(SwordTuning value) => tuning = value;

        void Awake()
        {
            hook = GetComponent<GrappleHook>();
            health = GetComponent<PlayerHealth>();
        }

        void OnEnable()
        {
            if (hook != null)
            {
                previousHookState = hook.State;
                hook.StateChanged += OnHookStateChanged;
            }
            if (health != null) health.Died += OnPlayerDied;
        }

        void Update() => logic.Tick(Time.deltaTime);

        void OnDisable()
        {
            if (hook != null) hook.StateChanged -= OnHookStateChanged;
            if (health != null) health.Died -= OnPlayerDied;
            logic.Close();
        }

        void OnHookStateChanged(HookState next)
        {
            if (previousHookState == HookState.Pulling && next == HookState.Launch)
            {
                if (tuning != null) logic.Open(tuning.launchStrikeWindow);
                else logic.Close();
            }
            else if (next == HookState.Thrown || next == HookState.Returning)
                logic.Close();
            previousHookState = next;
        }

        void OnPlayerDied() => logic.Close();

        public bool ConsumeContact() => logic.Consume();
        public void OpenForTest(float duration) => logic.Open(duration);
        public void Close() => logic.Close();
    }
}
