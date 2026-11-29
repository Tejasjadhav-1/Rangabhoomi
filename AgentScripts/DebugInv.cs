using UnityEngine;
using Rangabhoomi.Inventory;

public static class DebugInv
{
    public static string Check()
    {
        var sys = Object.FindAnyObjectByType<InventorySystem>();
        var ctrl = Object.FindAnyObjectByType<InventoryUIController>();
        var s0 = sys.GetSlot(0);
        var loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<InventoryItemData>("Assets/_Project/Data/Items/DhanushBow.asset");
        return $"slots={sys.SlotCount}, s0Item={(s0?.item != null ? s0.item.itemName : "NULL")}, s0Qty={s0?.quantity}, loaded={(loaded != null ? loaded.itemName : "NULL")}";
    }
}
