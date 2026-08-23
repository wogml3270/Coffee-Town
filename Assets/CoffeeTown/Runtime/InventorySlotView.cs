using CoffeeTown.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoffeeTown.Runtime
{
    public sealed class InventorySlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public int Index { get; private set; }
        public bool HasItem => controller != null && controller.HasInventoryItem(Index);

        private ShiftController controller;
        private RawImage icon;
        private Text label;
        private Canvas canvas;
        private Texture defaultAtlas;
        private RawImage dragGhost;
        private CanvasGroup sourceGroup;
        private PixelFrameAnimator frameAnimator;
        private static InventorySlotView activeDrag;

        public void Configure(int index, ShiftController owner, RawImage itemIcon, Text itemLabel, Canvas parentCanvas)
        {
            Index = index;
            controller = owner;
            icon = itemIcon;
            label = itemLabel;
            canvas = parentCanvas;
            defaultAtlas = itemIcon.texture;
            frameAnimator = itemIcon.GetComponent<PixelFrameAnimator>();
            if (frameAnimator == null) frameAnimator = itemIcon.gameObject.AddComponent<PixelFrameAnimator>();
            frameAnimator.Configure(3, 6f);
            sourceGroup = GetComponent<CanvasGroup>();
            if (sourceGroup == null) sourceGroup = gameObject.AddComponent<CanvasGroup>();
            var motion = GetComponent<UiMotion>();
            if (motion == null) motion = gameObject.AddComponent<UiMotion>();
            motion.Configure(false, -1f);
            Refresh();
        }

        public void Refresh()
        {
            var unlocked = controller != null && controller.IsInventorySlotUnlocked(Index);
            var item = controller != null ? controller.GetInventoryItem(Index) : null;
            icon.gameObject.SetActive(unlocked && item.HasValue);
            frameAnimator?.SetWorking(item.HasValue);
            label.text = !unlocked ? "잠김" : item.HasValue ? ShiftController.DisplayName(item.Value.Kind) : "비어 있음";
            label.color = !unlocked ? new Color32(231, 111, 86, 255) : item.HasValue ? new Color32(255, 234, 199, 255) : new Color32(139, 122, 115, 255);
            GetComponent<Image>().color = unlocked ? new Color32(65, 49, 46, 255) : new Color32(42, 35, 36, 245);
            if (item.HasValue)
            {
                var visual = ItemVisualCatalog.Get(item.Value.Kind, defaultAtlas);
                icon.texture = visual.Texture;
                icon.uvRect = visual.Uv;
            }
            if (item.HasValue && isActiveAndEnabled) GetComponent<UiMotion>()?.Pop(1.06f);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!HasItem || !controller.IsInventorySlotUnlocked(Index)) return;
            if (activeDrag != null) activeDrag.CleanupDrag();
            activeDrag = this;
            var target = new GameObject("Dragged Item", typeof(RectTransform), typeof(RawImage), typeof(CanvasGroup));
            target.transform.SetParent(canvas.transform, false);
            dragGhost = target.GetComponent<RawImage>();
            dragGhost.texture = icon.texture;
            dragGhost.uvRect = icon.uvRect;
            dragGhost.color = Color.white;
            dragGhost.raycastTarget = false;
            dragGhost.rectTransform.sizeDelta = new Vector2(78f, 78f);
            target.GetComponent<CanvasGroup>().blocksRaycasts = false;
            icon.color = new Color(1f, 1f, 1f, .35f);
            sourceGroup.blocksRaycasts = false;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragGhost != null) dragGhost.rectTransform.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            CleanupDrag();
        }

        public void OnDrop(PointerEventData eventData)
        {
            var source = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<InventorySlotView>() : null;
            if (source != null && source.Index != Index) controller.TryCombineInventory(source.Index, Index);
        }

        private void Update()
        {
            if (dragGhost != null && !Input.GetMouseButton(0) && Input.touchCount == 0) CleanupDrag();
        }

        private void OnDisable() => CleanupDrag();

        private void CleanupDrag()
        {
            if (icon != null) icon.color = Color.white;
            if (sourceGroup != null) sourceGroup.blocksRaycasts = true;
            if (dragGhost != null)
            {
                dragGhost.gameObject.SetActive(false);
                Destroy(dragGhost.gameObject);
                dragGhost = null;
            }
            if (activeDrag == this) activeDrag = null;
        }
    }
}
