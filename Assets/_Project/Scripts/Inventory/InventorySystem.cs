using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rangabhoomi.Inventory
{
    [Serializable]
    public class InventorySlotData
    {
        public InventoryItemData item;
        public int quantity;

        public bool IsEmpty => item == null || quantity <= 0;

        public void Clear()
        {
            item = null;
            quantity = 0;
        }
    }

    /// <summary>
    /// Stores inventory slots and handles adding, stacking, moving, and swapping items.
    /// </summary>
    public class InventorySystem : MonoBehaviour
    {
        [SerializeField] private int slotCount = 16;
        [SerializeField] private List<InventorySlotData> slots = new List<InventorySlotData>();

        public event Action OnInventoryChanged;

        public int SlotCount => slots.Count;

        private void Awake()
        {
            EnsureSlotCount();
        }

        public InventorySlotData GetSlot(int index)
        {
            if (index < 0 || index >= slots.Count) return null;
            return slots[index];
        }

        public bool AddItem(InventoryItemData item, int amount = 1)
        {
            if (item == null || amount <= 0) return false;
            EnsureSlotCount();

            int remaining = amount;

            if (item.isStackable)
            {
                for (int i = 0; i < slots.Count && remaining > 0; i++)
                {
                    var slot = slots[i];
                    if (slot.item == item && slot.quantity < item.maxStack)
                    {
                        int add = Mathf.Min(remaining, item.maxStack - slot.quantity);
                        slot.quantity += add;
                        remaining -= add;
                    }
                }
            }

            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                if (slots[i].IsEmpty)
                {
                    int add = item.isStackable ? Mathf.Min(remaining, item.maxStack) : 1;
                    slots[i].item = item;
                    slots[i].quantity = add;
                    remaining -= add;
                }
            }

            OnInventoryChanged?.Invoke();
            return remaining == 0;
        }

        /// <summary>
        /// Moves, stacks, or swaps items between two inventory slots.
        /// </summary>
        public bool MoveOrSwap(int fromIndex, int toIndex)
        {
            if (fromIndex == toIndex) return false;
            if (fromIndex < 0 || fromIndex >= slots.Count) return false;
            if (toIndex < 0 || toIndex >= slots.Count) return false;

            var from = slots[fromIndex];
            var to = slots[toIndex];
            if (from.IsEmpty) return false;

            // Stack if same stackable item
            if (!to.IsEmpty && to.item == from.item && from.item.isStackable && to.quantity < to.item.maxStack)
            {
                int space = to.item.maxStack - to.quantity;
                int transfer = Mathf.Min(space, from.quantity);
                to.quantity += transfer;
                from.quantity -= transfer;
                if (from.quantity <= 0) from.Clear();
            }
            else
            {
                // Move to empty slot or swap
                InventoryItemData tempItem = to.item;
                int tempQty = to.quantity;

                to.item = from.item;
                to.quantity = from.quantity;

                from.item = tempItem;
                from.quantity = tempQty;
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        private void EnsureSlotCount()
        {
            while (slots.Count < slotCount)
            {
                slots.Add(new InventorySlotData());
            }
        }
    }
}
