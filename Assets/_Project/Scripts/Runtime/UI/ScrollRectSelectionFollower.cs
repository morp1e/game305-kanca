using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Gamepad ile seçilen satırı kaydırılabilir ayar listesinde görünür tutar.</summary>
    public sealed class ScrollRectSelectionFollower : MonoBehaviour
    {
        [SerializeField] ScrollRect scrollRect;
        GameObject previousSelection;

        void LateUpdate()
        {
            if (scrollRect == null || EventSystem.current == null) return;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == previousSelection) return;
            previousSelection = selected;
            if (selected == null || !selected.transform.IsChildOf(scrollRect.content)) return;
            float overflow = scrollRect.content.rect.height - scrollRect.viewport.rect.height;
            if (overflow <= 0f) return;
            var item = selected.GetComponent<RectTransform>();
            if (item == null) return;
            float topDistance = -item.anchoredPosition.y;
            float normalized = 1f - Mathf.Clamp01(topDistance / overflow);
            scrollRect.verticalNormalizedPosition = normalized;
        }
    }
}
