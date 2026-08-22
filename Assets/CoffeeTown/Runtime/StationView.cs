using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CoffeeTown.Runtime
{
    public sealed class StationView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IDropHandler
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
        private ShiftController controller;
        private bool unlocked = true;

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
            controller = FindFirstObjectByType<ShiftController>();
            var motion = GetComponent<UiMotion>();
            if (motion == null) motion = gameObject.AddComponent<UiMotion>();
            motion.Configure(true, -1f);
            SetEquipmentState(0);
        }

        public void SetUnlocked(bool value)
        {
            unlocked = value;
            if (equipmentImage != null) equipmentImage.gameObject.SetActive(value);
            interactionArea.raycastTarget = value;
            interactionArea.color = Color.clear;
            if (!value)
            {
                if (stationName != null) stationName.gameObject.SetActive(false);
                if (progressLabel != null) progressLabel.text = string.Empty;
                if (progressFill != null) progressFill.transform.parent.gameObject.SetActive(false);
            }
        }

        public void BindController(ShiftController owner) => controller = owner;

        public void SetNearby(bool nearby)
        {
            if (interactionArea == null) return;
            interactionArea.color = nearby
                ? new Color32(255, 222, 122, 34)
                : Color.clear;
            if (stationName != null) stationName.gameObject.SetActive(nearby);
        }

        public void SetProgress(float normalized, bool unused = false, string phase = "작업 중")
        {
            if (progressLabel != null)
            {
                progressLabel.text = normalized <= 0f ? string.Empty : $"{phase} {Mathf.RoundToInt(normalized * 100f)}%";
                progressLabel.color = Color.white;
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
                progressFill.color = new Color32(232, 156, 79, 255);
                progressFill.transform.parent.gameObject.SetActive(normalized > 0f);
            }
        }

        public void SetCooldown(float normalized, float secondsRemaining)
        {
            if (progressLabel != null)
            {
                progressLabel.text = secondsRemaining <= 0f ? string.Empty : $"재사용 {secondsRemaining:0.0}s";
                progressLabel.color = new Color32(221, 215, 204, 255);
            }
            if (progressFill != null)
            {
                progressFill.fillAmount = Mathf.Clamp01(1f - normalized);
                progressFill.color = new Color32(113, 139, 153, 255);
                progressFill.transform.parent.gameObject.SetActive(secondsRemaining > 0f);
            }
            if (secondsRemaining <= 0f) SetEquipmentState(0);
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
            if (!unlocked || controller == null) return;
            controller.TryActivateGenerator(this);
            GetComponent<UiMotion>()?.Pop();
        }

        public void OnDrop(PointerEventData eventData)
        {
            var source = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<InventorySlotView>() : null;
            if (source == null) return;
            if (unlocked && controller != null && controller.TryProcessInventory(source.Index, this)) GetComponent<UiMotion>()?.Pop(1.1f);
        }

        public void OnPointerEnter(PointerEventData eventData) { if (unlocked) SetNearby(true); }
        public void OnPointerExit(PointerEventData eventData) => SetNearby(false);
    }
}
