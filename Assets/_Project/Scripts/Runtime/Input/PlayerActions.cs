using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Input
{
    /// <summary>Oyuncu girdisinin ortak action asset'i ve kalıcı override'ları.</summary>
    public static class PlayerActions
    {
        public const string OverridesKey = "input.bindingOverrides";
        static InputActionAsset asset;
        static bool loaded;

        public static InputActionAsset Asset
        {
            get
            {
                if (asset == null) asset = Resources.Load<InputActionAsset>("InputSystem_Actions");
                if (asset != null && !loaded)
                {
                    string json = PlayerPrefs.GetString(OverridesKey, string.Empty);
                    if (!string.IsNullOrEmpty(json)) asset.LoadBindingOverridesFromJson(json);
                    loaded = true;
                }
                return asset;
            }
        }

        public static InputActionMap PlayerMap => Asset != null ? Asset.FindActionMap("Gameplay", true) : null;
        public static InputActionMap UiMap => Asset != null ? Asset.FindActionMap("UI-Dialogue", true) : null;

        public static void SaveOverrides()
        {
            if (Asset == null) return;
            PlayerPrefs.SetString(OverridesKey, Asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public static void ResetOverrides()
        {
            if (Asset == null) return;
            Asset.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(OverridesKey);
            PlayerPrefs.Save();
        }

        public static InputAction FindPlayerAction(string name) => PlayerMap?.FindAction(name, false);
    }
}
