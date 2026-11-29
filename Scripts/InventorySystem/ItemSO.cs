using UnityEngine;
using UnityEngine.Serialization;

namespace ThiccTapeman.Inventory
{
    /// <summary>
    /// Defines a single item type for inventory usage.
    /// </summary>
    public abstract class ItemSO : ScriptableObject
    {
        /// <summary>
        /// Display name for the item.
        /// </summary>
        [FormerlySerializedAs("name")]
        public string displayName;

        /// <summary>
        /// Max stack size when stackable.
        /// </summary>
        [Min(1)] public int maxStack = 1;
        /// <summary>
        /// True if this item can stack.
        /// </summary>
        [HideInInspector]
        public bool isStackable => maxStack > 1;

        /// <summary>
        /// Item icon sprite.
        /// </summary>
        public Sprite icon;

        /// <summary>
        /// Attempts to use the item and returns whether it succeeded.
        /// </summary>
        /// <param name="user">The object using the item.</param>
        /// <returns>True if the item was used.</returns>
        public virtual bool TryUseItem(GameObject user)
        {
            return false;
        }

        /// <summary>
        /// Attempts to use an item from a specific inventory slot.
        /// </summary>
        public virtual bool TryUseItem(Inventory inventory, int slotIndex, GameObject user)
        {
            return TryUseItem(user);
        }

        /// <summary>
        /// Returns a readable name for the item.
        /// </summary>
        /// <returns>Item name.</returns>
        public override string ToString()
        {
            return $"{displayName}";
        }
    }
}
