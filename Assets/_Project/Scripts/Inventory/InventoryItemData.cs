using UnityEngine;

namespace Rangabhoomi.Inventory
{
    public enum ItemCategory
    {
        Weapon,
        Ammo,
        Consumable,
        Material
    }

    /// <summary>
    /// ScriptableObject definition for an inventory item.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItem", menuName = "Rangabhoomi/Inventory Item")]
    public class InventoryItemData : ScriptableObject
    {
        public string itemName = "Item";
        [TextArea] public string description = "Item description.";
        public ItemCategory category = ItemCategory.Consumable;
        public Color badgeColor = new Color(0.85f, 0.47f, 0.02f, 1f);
        public string shortCode = "ITM";
        public bool isStackable = true;
        public int maxStack = 99;
    }
}
