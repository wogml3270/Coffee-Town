using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CoffeeTown.Runtime
{
    public sealed class StationView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public StationId Station { get; private set; }
        public RectTransform RectTransform => (RectTransform)transform;

        private Text progressLabel;
        private RawImage equipmentImage;
        private int equipmentColumn;
        private int equipmentColumns;
        private int equipmentRows;
        private Image progressFill;
        private Image interactionArea;
        private Text stationName;

        public void Configure(StationId station, Text label, RawImage equipment = null, int column = 0, int columns = 1, int rows = 1, Image fill = null, Text name = null)
        {
            Station = station;
            progressLabel = label;
            interactionArea = GetComponent<Image>();
            equipmentImage = equipment;
            equipmentColumn = column;
            equipmentColumns = columns;
            equipmentRows = rows;
            progressFill = fill;
            stationName = name;
            SetEquipmentState(0);
        }

        public void SetNearby(bool nearby)
        {
            if (interactionArea == null) return;
            interactionArea.color = nearby
                ? new Color32(255, 222, 122, 34)
                : Color.clear;
            if (stationName != null) stationName.gameObject.SetActive(nearby);
        }

        public void SetProgress(float normalized, bool timingZone = false)
        {
            if (progressLabel != null)
            {
                progressLabel.text = normalized <= 0f ? string.Empty : $"{Mathf.RoundToInt(normalized * 100f)}%";
                progressLabel.color = timingZone ? new Color32(116, 220, 125, 255) : Color.white;
            }
            SetEquipmentState(normalized <= 0f ? 0 : normalized >= .9f ? 2 : 1);
            if (equipmentImage != null)
            {
                equipmentImage.rectTransform.localScale = normalized > 0f
                    ? Vector3.one * (1f + Mathf.Sin(Time.time * 16f) * .018f)
                    : Vector3.one;
            }
            if (progressFill != null)
            {
                progressFill.fillAmount = normalized;
                progressFill.color = timingZone ? new Color32(102, 215, 116, 255) : new Color32(232, 156, 79, 255);
                progressFill.transform.parent.gameObject.SetActive(normalized > 0f);
            }
        }

        private void SetEquipmentState(int row)
        {
            if (equipmentImage == null || equipmentColumns <= 0 || equipmentRows <= 0) return;
            equipmentImage.uvRect = new Rect(
                equipmentColumn / (float)equipmentColumns,
                1f - (Mathf.Clamp(row, 0, equipmentRows - 1) + 1f) / equipmentRows,
                1f / equipmentColumns,
                1f / equipmentRows);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            var controller = FindFirstObjectByType<ShiftController>();
            if (controller == null) return;
            if (controller.IsProcessing)
            {
                controller.TryLockTiming(this);
                return;
            }

            var item = GameObject.Find("Work Item")?.GetComponent<RectTransform>();
            if (item != null) controller.TryUseStation(this, item);
        }

        public void OnPointerEnter(PointerEventData eventData) => SetNearby(true);
        public void OnPointerExit(PointerEventData eventData) => SetNearby(false);
    }
}
