using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>F1-F5 profillerini FixedUpdate öncesinde uygular ve son seçimi saklar.</summary>
    [DefaultExecutionOrder(-1)]
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class MovementProfileSwitcher : MonoBehaviour
    {
        public const string PlayerPrefsKey = "Kanca.MovementProfile.v2";
        public static readonly bool EnableInReleaseBuilds = false;

        [SerializeField] PlayerMovementTuning[] profiles = new PlayerMovementTuning[5];
        [SerializeField] string[] profileNames = { "Seçilen", "Ağır", "Orta", "Celeste oranı", "Mevcut" };

        PlayerMotor motor;
        MovementProfileLabel label;
        int pendingProfile;
        int currentProfile;
        bool applyPending;

        public int CurrentProfile => currentProfile;
        public PlayerMovementTuning[] Profiles => profiles;

        void Awake()
        {
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            if (!EnableInReleaseBuilds)
            {
                enabled = false;
                return;
            }
#endif
            motor = GetComponent<PlayerMotor>();
            label = gameObject.AddComponent<MovementProfileLabel>();
            int profileCount = profiles == null ? 0 : profiles.Length;
            currentProfile = profileCount == 0 ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(PlayerPrefsKey, 0), 0, profileCount - 1);
            pendingProfile = currentProfile;
            applyPending = true;
            label.Show(NameAt(currentProfile));
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) SelectProfile(0);
            else if (keyboard.f2Key.wasPressedThisFrame) SelectProfile(1);
            else if (keyboard.f3Key.wasPressedThisFrame) SelectProfile(2);
            else if (keyboard.f4Key.wasPressedThisFrame) SelectProfile(3);
            else if (keyboard.f5Key.wasPressedThisFrame) SelectProfile(4);
        }

        void FixedUpdate()
        {
            if (!applyPending) return;
            if (profiles != null && pendingProfile < profiles.Length && profiles[pendingProfile] != null)
            {
                motor.SetMovementTuning(profiles[pendingProfile]);
                currentProfile = pendingProfile;
            }
            applyPending = false;
        }

        public void SelectProfile(int profileIndex)
        {
            if (profiles == null || profileIndex < 0 || profileIndex >= profiles.Length) return;
            pendingProfile = profileIndex;
            applyPending = true;
            PlayerPrefs.SetInt(PlayerPrefsKey, profileIndex);
            PlayerPrefs.Save();
            if (label != null) label.Show(NameAt(profileIndex));
        }

        string NameAt(int index) => profileNames != null && index < profileNames.Length ? profileNames[index] : "Profil " + (index + 1);
    }
}
