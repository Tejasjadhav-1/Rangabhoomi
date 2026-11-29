using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

namespace Rangabhoomi.Inventory
{
    /// <summary>
    /// Individual UI slot supporting both Drag-and-Drop and Click-to-Move interactions.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour,
        IPointerClickHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IDropHandler
    {
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.Image iconBadgeImage;
        [SerializeField] private TextMeshProUGUI shortCodeText;
        [SerializeField] private TextMeshProUGUI quantityText;
        [SerializeField] private UnityEngine.UI.Outline selectionOutline;

        private static readonly Color EmptySlotColor = new Color(0.11f, 0.13f, 0.18f, 1f);
        private static readonly Color FilledSlotColor = new Color(0.15f, 0.18f, 0.25f, 1f);
        private static readonly Color NormalBorder = new Color(0.18f, 0.22f, 0.29f, 1f);
        private static readonly Color SelectedBorder = new Color(0.96f, 0.62f, 0.04f, 1f);

        private int slotIndex;
        private InventoryUIController owner;
        private InventorySlotData cachedData;

        public void Initialize(int index, InventoryUIController controller)
        {
            slotIndex = index;
            owner = controller;
        }

        public void Refresh(InventorySlotData data, bool isSelected)
        {
            cachedData = data;
            bool hasItem = data != null && !data.IsEmpty;

            if (backgroundImage != null)
                backgroundImage.color = hasItem ? FilledSlotColor : EmptySlotColor;

            if (selectionOutline != null)
                selectionOutline.effectColor = isSelected ? SelectedBorder : NormalBorder;

            if (iconBadgeImage != null)
            {
                iconBadgeImage.gameObject.SetActive(hasItem);
                if (hasItem)
                    iconBadgeImage.color = data.item.badgeColor;
            }

            if (shortCodeText != null)
            {
                shortCodeText.gameObject.SetActive(hasItem);
                if (hasItem)
                    shortCodeText.text = data.item.shortCode;
            }

            if (quantityText != null)
            {
                bool showQty = hasItem && data.quantity > 1;
                quantityText.gameObject.SetActive(showQty);
                if (showQty)
                    quantityText.text = data.quantity.ToString();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            owner?.HandleSlotClick(slotIndex);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (cachedData == null || cachedData.IsEmpty) return;
            owner?.BeginDrag(slotIndex, cachedData, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            owner?.UpdateDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            owner?.EndDrag();
        }

        public void OnDrop(PointerEventData eventData)
        {
            owner?.DropOnSlot(slotIndex);
        }
    }
}
