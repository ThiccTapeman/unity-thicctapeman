using ThiccTapeman.Inventory;
using UnityEngine;

/// <summary>
/// Mergeable chest that is replaced by one loot draw when opened.
/// </summary>
[CreateAssetMenu(menuName = "ThiccTapeman/Examples/Merge/Chest", fileName = "MergeChest")]
public class MergeChestSO : MergeStackItemSO
{
    public InventoryLootSO lootTable;

    public override bool TryUseItem(Inventory inventory, int slotIndex, GameObject user)
    {
        var slot = inventory != null ? inventory.GetSlot(slotIndex) : null;
        if (slot == null || slot.item != this || slot.amount != 1 || lootTable == null) return false;
        if (!lootTable.TryGetItem(out var item, out int amount)) return false;

        return inventory.SetItemAt(slotIndex, item, amount);
    }
}
