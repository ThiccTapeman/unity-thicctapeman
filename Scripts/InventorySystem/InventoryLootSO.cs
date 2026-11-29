using UnityEngine;

namespace ThiccTapeman.Inventory
{
    /// <summary>
    /// Loot table definition for inventory population.
    /// </summary>
    [CreateAssetMenu(menuName = "ThiccTapeman/Inventory/Loot Table", fileName = "InventoryLoot")]
    public class InventoryLootSO : ScriptableObject
    {
        /// <summary>
        /// Single loot entry with draw probability and amount range.
        /// </summary>
        [System.Serializable]
        public class InventoryLootEntry
        {
            /// <summary>
            /// Item to draw.
            /// </summary>
            public ItemSO item;
            /// <summary>
            /// Probability for this entry to be selected.
            /// </summary>
            [Range(0f, 1f)] public float probability = 1f;
            /// <summary>
            /// Minimum stack amount when drawn.
            /// </summary>
            [Min(1)] public int minAmount = 1;
            /// <summary>
            /// Maximum stack amount when drawn.
            /// </summary>
            [Min(1)] public int maxAmount = 1;
        }

        /// <summary>
        /// Loot entries for this table.
        /// </summary>
        public InventoryLootEntry[] entries;

        /// <summary>
        /// Attempts one random draw. Override to provide custom loot behavior.
        /// </summary>
        public virtual bool TryGetItem(out ItemSO item, out int amount)
        {
            item = null;
            amount = 0;
            if (entries == null || entries.Length == 0) return false;

            var entry = entries[Random.Range(0, entries.Length)];
            if (entry == null || entry.item == null) return false;
            if (entry.probability <= 0f || Random.value > entry.probability) return false;

            int min = Mathf.Max(1, entry.minAmount);
            int max = Mathf.Max(min, entry.maxAmount);
            item = entry.item;
            amount = item.isStackable ? Random.Range(min, max + 1) : 1;
            return true;
        }
    }
}
