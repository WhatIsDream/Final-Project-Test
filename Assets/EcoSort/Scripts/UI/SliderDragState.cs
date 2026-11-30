using UnityEngine;
using UnityEngine.EventSystems;

namespace EcoSort
{
    /// <summary>Tells whether the player is currently pressing / dragging a slider (used by the video seek bar).</summary>
    public class SliderDragState : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool IsDragging { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsDragging = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsDragging = false;
        }

        void OnDisable()
        {
            IsDragging = false;
        }
    }
}
