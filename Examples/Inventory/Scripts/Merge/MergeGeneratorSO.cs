using ThiccTapeman.Inventory;
using UnityEngine;

/// <summary>
/// Mergeable generator that produces one loot draw when used.
/// </summary>
[CreateAssetMenu(menuName = "ThiccTapeman/Examples/Merge/Generator", fileName = "MergeGenerator")]
public class MergeGeneratorSO : MergeStackItemSO
{
    public InventoryLootSO lootTable;

    public override bool TryUseItem(Inventory inventory, int slotIndex, GameObject user)
    {
        var slot = inventory != null ? inventory.GetSlot(slotIndex) : null;
        if (slot == null || slot.item != this || slot.amount != 1 || lootTable == null) return false;
        if (!lootTable.TryGetItem(out var item, out int amount)) return false;
        if (item == null || amount <= 0) return false;

        return inventory.AddItemReturnRemaining(item, amount) < amount;
    }
}
