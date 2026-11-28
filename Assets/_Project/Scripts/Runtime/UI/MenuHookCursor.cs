using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Düğme odakta veya imleç üstündeyken küçük kanca işaretini gösterir.</summary>
    public sealed class MenuHookCursor : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] Image cursor;
        bool pointerOver;
        bool selected;

        public void Initialize(Image image)
        {
            cursor = image;
            Refresh();
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            Refresh();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            Refresh();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerOver = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerOver = false;
            Refresh();
        }

        void Refresh()
        {
            if (cursor != null) cursor.gameObject.SetActive(selected || pointerOver);
        }
    }
}
