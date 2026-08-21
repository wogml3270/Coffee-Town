using UnityEngine;
using UnityEngine.EventSystems;

namespace CoffeeTown.Runtime
{
    public sealed class DraggableWorkItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private ShiftController controller;
        private RectTransform rectTransform;
        private RectTransform dragArea;
        private CanvasGroup canvasGroup;
        private Vector2 origin;

        public void Configure(ShiftController shiftController, RectTransform area)
        {
            controller = shiftController;
            dragArea = area;
            rectTransform = (RectTransform)transform;
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (controller.IsProcessing)
            {
                return;
            }

            origin = rectTransform.anchoredPosition;
            rectTransform.localScale = Vector3.one * 1.08f;
            canvasGroup.blocksRaycasts = false;
            transform.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (controller.IsProcessing)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    dragArea,
                    eventData.position,
                    eventData.pressEventCamera,
                    out var localPoint))
            {
                rectTransform.anchoredPosition = localPoint;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            rectTransform.localScale = Vector3.one;
            canvasGroup.blocksRaycasts = true;

            StationView selected = null;
            var stations = FindObjectsByType<StationView>(FindObjectsSortMode.None);
            foreach (var station in stations)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(
                        station.RectTransform,
                        eventData.position,
                        eventData.pressEventCamera))
                {
                    selected = station;
                    break;
                }
            }

            if (selected == null || !controller.TryUseStation(selected, rectTransform))
            {
                rectTransform.anchoredPosition = origin;
            }
        }
    }
}
