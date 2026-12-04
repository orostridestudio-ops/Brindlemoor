using UnityEngine;
using UnityEngine.EventSystems;

namespace Gloomdelve
{
    /// <summary>
    /// The bag's scroll bar (InventoryScreen): a track beside the grid. Pressed or dragged with the mouse, it tells where
    /// along it the pointer is - 0 at its top, 1 at its bottom - and the grid slides there.
    /// </summary>
    public class BagScrollbar : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public System.Action<float> onMoved;

        public void OnPointerDown(PointerEventData e) => At(e);
        public void OnDrag(PointerEventData e) => At(e);

        void At(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var p)) return;
            float h = Mathf.Max(1f, rt.rect.height);
            onMoved?.Invoke(Mathf.Clamp01((rt.rect.yMax - p.y) / h));
        }
    }
}
