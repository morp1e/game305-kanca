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

        [SerializeField] PlayerMovementTuning[] profiles = new PlayerMovementTuning[5];
        [SerializeField] PlayerMovementTuning defaultProfile;
        [SerializeField] string[] profileNames = { "Seçilen", "Ağır", "Orta", "Celeste oranı", "Mevcut" };

        PlayerMotor motor;
        MovementProfileLabel label;
        int pendingProfile;
        int currentProfile;
        bool applyPending;

        public int CurrentProfile => currentProfile;
        public PlayerMovementTuning[] Profiles => profiles;
        public PlayerMovementTuning DefaultProfile => defaultProfile != null
            ? defaultProfile
            : profiles != null && profiles.Length > 0 ? profiles[0] : null;

        public static bool IsEnabledForBuild(bool isEditor, bool isDebugBuild, bool isDevelopmentBuild) =>
            isEditor || (isDebugBuild && isDevelopmentBuild);

        public static int ResolveStartupProfileIndex(PlayerMovementTuning[] availableProfiles,
            PlayerMovementTuning selectedDefault, int savedIndex, bool allowSavedSelection)
        {
            int profileCount = availableProfiles == null ? 0 : availableProfiles.Length;
            if (profileCount == 0) return 0;
            if (allowSavedSelection) return Mathf.Clamp(savedIndex, 0, profileCount - 1);

            if (selectedDefault != null)
            {
                for (int i = 0; i < profileCount; i++)
                    if (availableProfiles[i] == selectedDefault) return i;
            }
            return 0;
        }

        void Awake()
        {
#if DEVELOPMENT_BUILD
            const bool isDevelopmentBuild = true;
#else
            const bool isDevelopmentBuild = false;
#endif
            if (!IsEnabledForBuild(Application.isEditor, Debug.isDebugBuild, isDevelopmentBuild))
            {
                enabled = false;
                return;
            }

            motor = GetComponent<PlayerMotor>();
            label = gameObject.AddComponent<MovementProfileLabel>();
            int profileCount = profiles == null ? 0 : profiles.Length;
            bool allowSavedSelection = Application.isEditor || isDevelopmentBuild;
            currentProfile = ResolveStartupProfileIndex(profiles, DefaultProfile,
                PlayerPrefs.GetInt(PlayerPrefsKey, 0), allowSavedSelection);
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
            if (!enabled) return;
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
