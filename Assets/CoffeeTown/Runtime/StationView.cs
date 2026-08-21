using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CoffeeTown.Runtime
{
    public sealed class StationView : MonoBehaviour, IPointerClickHandler
    {
        public StationId Station { get; private set; }
        public RectTransform RectTransform => (RectTransform)transform;

        private Text progressLabel;

        public void Configure(StationId station, Text label)
        {
            Station = station;
            progressLabel = label;
        }

        public void SetProgress(float normalized, bool timingZone = false)
        {
            if (progressLabel != null)
            {
                progressLabel.text = normalized <= 0f ? string.Empty : $"{Mathf.RoundToInt(normalized * 100f)}%";
                progressLabel.color = timingZone ? new Color32(116, 220, 125, 255) : Color.white;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            var controller = FindFirstObjectByType<ShiftController>();
            if (controller != null) controller.TryLockTiming(this);
        }
    }
}
