using Game.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Oyuncu bağlarını klavye/fare ve gamepad için etkileşimli yeniden atar.</summary>
    public sealed class ControlBindingSettings : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] TMP_Text status;
        InputActionRebindingExtensions.RebindingOperation operation;
        InputAction activeAction;
        int activeBinding = -1;
        string previousOverride;

        static readonly string[] ActionNames = { "Move", "Jump", "Attack", "ThrowHook", "Pause" };
        static readonly string[] Labels = { "Hareket", "Zıpla", "Saldır", "Kanca", "Duraklat" };

        void Awake()
        {
            if (content == null) content = (RectTransform)transform;
            BuildRows();
        }

        void OnDestroy() => CancelRebind();

        public static bool HasBindingConflict(InputActionAsset asset, InputAction targetAction, int targetIndex)
        {
            if (asset == null || targetAction == null) return false;
            string path = targetAction.bindings[targetIndex].effectivePath;
            if (string.IsNullOrEmpty(path)) return false;
            foreach (var map in asset.actionMaps)
                foreach (var action in map.actions)
                    if (action != targetAction)
                        for (int i = 0; i < action.bindings.Count; i++)
                            if (!action.bindings[i].isComposite && action.bindings[i].effectivePath == path) return true;
            return false;
        }

        public void StartRebind(string actionName, int bindingIndex, string devicePath)
        {
            CancelRebind();
            var action = PlayerActions.FindPlayerAction(actionName);
            if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count) return;
            activeAction = action;
            activeBinding = bindingIndex;
            previousOverride = action.bindings[bindingIndex].overridePath;
            SetStatus("Yeni tuşa bas. İptal: Esc");
            action.Disable();
            operation = action.PerformInteractiveRebinding(bindingIndex)
                .WithControlsHavingToMatchPath(devicePath)
                .WithCancelingThrough("<Keyboard>/escape")
                .OnCancel(_ => FinishRebind(false))
                .OnComplete(_ => FinishRebind(true));
            operation.Start();
        }

        public void ResetToDefaults()
        {
            CancelRebind();
            PlayerActions.ResetOverrides();
            RefreshRows();
            SetStatus("Varsayılan kontroller yüklendi.");
        }

        void FinishRebind(bool completed)
        {
            if (operation != null) { operation.Dispose(); operation = null; }
            if (activeAction != null)
            {
                if (completed && HasBindingConflict(PlayerActions.Asset, activeAction, activeBinding))
                {
                    activeAction.RemoveBindingOverride(activeBinding);
                    if (!string.IsNullOrEmpty(previousOverride)) activeAction.ApplyBindingOverride(activeBinding, previousOverride);
                    PlayerActions.SaveOverrides();
                    SetStatus("Bu tuş başka bir eylemde kullanılıyor. Çakışma: yeni tuşu seçin.");
                }
                else if (completed)
                {
                    PlayerActions.SaveOverrides();
                    SetStatus("Kontrol kaydedildi.");
                }
                else SetStatus("Tuş ataması iptal edildi.");
                activeAction.Enable();
            }
            activeAction = null;
            activeBinding = -1;
            previousOverride = null;
            RefreshRows();
        }

        void CancelRebind()
        {
            if (operation == null) return;
            operation.Cancel();
            operation.Dispose();
            operation = null;
        }

        void BuildRows()
        {
            if (content == null || PlayerActions.PlayerMap == null) return;
            for (int a = 0; a < ActionNames.Length; a++)
            {
                var action = PlayerActions.FindPlayerAction(ActionNames[a]);
                if (action == null) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite) continue;
                    bool gamepad = binding.groups.Contains("Gamepad") || binding.effectivePath.StartsWith("<Gamepad>");
                    bool keyboard = binding.groups.Contains("Keyboard&Mouse") || binding.effectivePath.StartsWith("<Keyboard>") || binding.effectivePath.StartsWith("<Mouse>");
                    if (!keyboard && !gamepad) continue;
                    if (ActionNames[a] == "Move" && binding.isPartOfComposite && !binding.groups.Contains("Keyboard&Mouse")) continue;
                    if (ActionNames[a] == "Move" && !binding.isPartOfComposite && !gamepad) continue;
                    CreateRow(Labels[a] + (binding.isPartOfComposite ? " " + binding.name : "") + (gamepad ? " (Gamepad)" : ""), action, i, gamepad);
                }
            }
            var reset = AddButton(content, "Varsayılana dön", 80f);
            reset.onClick.AddListener(ResetToDefaults);
        }

        void CreateRow(string title, InputAction action, int index, bool gamepad)
        {
            var row = new GameObject("Binding_" + action.name + "_" + index, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(content, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 3f; layout.childControlWidth = true; layout.childForceExpandWidth = true;
            AddText(row.transform, title, 70f);
            var button = AddButton(row.transform, ControlPrompt.BindingDisplay(action, index), 60f);
            int capturedIndex = index;
            string path = gamepad ? "<Gamepad>" : action.bindings[index].effectivePath.StartsWith("<Mouse>") ? "<Mouse>" : "<Keyboard>";
            button.onClick.AddListener(() => StartRebind(action.name, capturedIndex, path));
        }

        void RefreshRows()
        {
            if (content == null) return;
            for (int i = 0; i < content.childCount; i++)
            {
                var row = content.GetChild(i);
                if (!row.name.StartsWith("Binding_")) continue;
                var button = row.GetComponentInChildren<Button>();
                if (button == null) continue;
                string bindingName = row.name.Substring("Binding_".Length);
                int split = bindingName.LastIndexOf('_');
                if (split <= 0 || !int.TryParse(bindingName.Substring(split + 1), out int index)) continue;
                var action = PlayerActions.FindPlayerAction(bindingName.Substring(0, split));
                var text = button.GetComponentInChildren<TMP_Text>();
                if (action != null && text != null && index < action.bindings.Count) text.text = ControlPrompt.BindingDisplay(action, index);
            }
        }

        void SetStatus(string message) { if (status != null) status.text = message; }

        static TMP_Text AddText(Transform parent, string value, float width)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = value; text.fontSize = 56f / 3f; text.color = Color.white;
            go.AddComponent<TextPixelSnap>();
            go.GetComponent<LayoutElement>().preferredWidth = width;
            return text;
        }

        static Button AddButton(Transform parent, string value, float width)
        {
            var go = new GameObject("BindingButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.18f, 0.21f, 0.28f, 1f);
            go.GetComponent<LayoutElement>().preferredWidth = width;
            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(6f, 2f); rect.offsetMax = new Vector2(-6f, -2f);
            var text = textGo.GetComponent<TextMeshProUGUI>(); text.text = value; text.fontSize = 56f / 3f; text.alignment = TextAlignmentOptions.Center; text.color = Color.white;
            textGo.AddComponent<TextPixelSnap>();
            return go.GetComponent<Button>();
        }
    }
}
