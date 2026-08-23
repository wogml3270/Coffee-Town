using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CoffeeTown.Runtime
{
    public sealed class StationView : MonoBehaviour, IPointerClickHandler, IDropHandler
    {
        public StationId Station { get; private set; }
        public RectTransform RectTransform => (RectTransform)transform;

        private Text progressLabel;
        private RawImage equipmentImage;
        private int equipmentColumn;
        private int equipmentColumns;
        private int equipmentRows;
        private Rect authoredUv;
        private Image progressFill;
        private Image interactionArea;
        private Text stationName;
        private PixelFrameAnimator frameAnimator;
        private ShiftController controller;
        private bool unlocked = true;
        private Coroutine labelRoutine;

        public void Configure(StationId station, Text label, RawImage equipment = null, int column = 0, int columns = 1, int rows = 1, Image fill = null, Text name = null, Rect? staticUv = null)
        {
            Station = station;
            progressLabel = label;
            interactionArea = GetComponent<Image>();
            equipmentImage = equipment;
            authoredUv = staticUv ?? (equipment != null ? equipment.uvRect : new Rect(0f, 0f, 1f, 1f));
            equipmentColumn = column;
            equipmentColumns = columns;
            equipmentRows = rows;
            progressFill = fill;
            stationName = name;
            if (equipmentImage != null)
            {
                frameAnimator = equipmentImage.GetComponent<PixelFrameAnimator>();
                if (frameAnimator == null) frameAnimator = equipmentImage.gameObject.AddComponent<PixelFrameAnimator>();
                frameAnimator.Configure(3, 8f);
            }
            controller = FindFirstObjectByType<ShiftController>();
            var motion = GetComponent<UiMotion>();
            if (motion == null) motion = gameObject.AddComponent<UiMotion>();
            motion.Configure(false, -1f);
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
                if (labelRoutine != null) StopCoroutine(labelRoutine);
                if (stationName != null) stationName.gameObject.SetActive(false);
                if (progressLabel != null) progressLabel.text = string.Empty;
                if (progressFill != null) progressFill.transform.parent.gameObject.SetActive(false);
            }
        }

        public void BindController(ShiftController owner)
        {
            if (controller != null) controller.MachineOverheatChanged -= HandleMachineOverheatChanged;
            controller = owner;
            if (controller != null) controller.MachineOverheatChanged += HandleMachineOverheatChanged;
        }

        public void ShowIntroLabel(float seconds)
        {
            if (!unlocked || stationName == null) return;
            if (labelRoutine != null) StopCoroutine(labelRoutine);
            labelRoutine = StartCoroutine(ShowLabel(seconds));
        }

        private System.Collections.IEnumerator ShowLabel(float seconds)
        {
            stationName.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(Mathf.Max(.1f, seconds));
            stationName.gameObject.SetActive(false);
            labelRoutine = null;
        }

        public void SetProgress(float normalized, bool unused = false, string phase = "작업 중")
        {
            if (progressLabel != null)
            {
                progressLabel.text = normalized <= 0f ? string.Empty : $"{phase} {Mathf.RoundToInt(normalized * 100f)}%";
                progressLabel.color = Color.white;
            }
            SetEquipmentState(normalized <= 0f ? 0 : normalized >= .9f ? 2 : 1);
            frameAnimator?.SetWorking(normalized > 0f);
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
            if (equipmentColumns == 1 && equipmentRows == 1)
            {
                equipmentImage.uvRect = authoredUv;
                return;
            }
            equipmentImage.uvRect = new Rect(
                equipmentColumn / (float)equipmentColumns,
                1f - (Mathf.Clamp(row, 0, equipmentRows - 1) + 1f) / equipmentRows,
                1f / equipmentColumns,
                1f / equipmentRows);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!unlocked || controller == null) return;
            if (controller.TryInteractStation(this)) GetComponent<UiMotion>()?.Pop();
        }

        public void OnDrop(PointerEventData eventData)
        {
            var source = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<InventorySlotView>() : null;
            if (source == null) return;
            if (unlocked && controller != null && controller.TryProcessInventory(source.Index, this)) GetComponent<UiMotion>()?.Pop(1.1f);
        }

        private void HandleMachineOverheatChanged(StationId station, int remainingTaps, int totalTaps)
        {
            if (station != Station) return;
            var overheated = remainingTaps > 0;
            if (progressLabel != null)
            {
                progressLabel.text = overheated ? $"과열 · 수리 {totalTaps - remainingTaps}/{totalTaps}" : string.Empty;
                progressLabel.color = overheated ? new Color32(255, 111, 86, 255) : Color.white;
            }
            if (progressFill != null)
            {
                progressFill.fillAmount = overheated ? (totalTaps - remainingTaps) / (float)totalTaps : 0f;
                progressFill.color = new Color32(235, 82, 82, 255);
                progressFill.transform.parent.gameObject.SetActive(overheated);
            }
            if (equipmentImage != null) equipmentImage.color = overheated ? new Color32(255, 155, 135, 255) : Color.white;
        }

        private void OnDestroy()
        {
            if (controller != null) controller.MachineOverheatChanged -= HandleMachineOverheatChanged;
        }

    }
}
