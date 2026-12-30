using System;
using System.Collections.Generic;
using ThiccTapeman.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ThiccTapeman.Inventory
{
    /// <summary>
    /// Singleton manager for creating inventories and registering UIs.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        private static InventoryManager instance;
        private Inventory activeInventory;
        private readonly Dictionary<string, InventoryUI> inventoryUIs = new();

        public static bool HasInstance => instance != null;

        /// <summary>Drag notifications across inventories: source inventory, slot index, item, dragged amount.</summary>
        public event Action<Inventory, int, ItemSO, int> ItemStartDrag;
        public event Action<Inventory, int, ItemSO, int> ItemEndDrag;

        /// <summary>
        /// Fired when the hovered slot or its contents change. Both arguments are null on exit;
        /// an empty hovered slot has a non-null slot and a null item.
        /// </summary>
        public event Action<InventorySlotPrefab, ItemSO> HoveredItemChanged;

        /// <summary>
        /// Fired when the selected item slot, or its contents change.
        /// </summary>
        public event Action<InventorySlotPrefab, ItemSO> SelectedItemChanged;

        /// <summary>
        /// Fired before selection changes. Use the pointer event to skip default click behavior.
        /// </summary>
        public event Action<InventorySlotPrefab, PointerEventData> Clicked;

        public InventorySlotPrefab HoveredSlot { get; private set; }
        public InventorySlotPrefab SelectedSlot { get; private set; }
        public Inventory HoveredInventory => HoveredSlot != null ? HoveredSlot.BoundInventory : null;
        public Inventory SelectedInventory => SelectedSlot != null ? SelectedSlot.BoundInventory : null;
        public int HoveredSlotIndex => HoveredSlot != null ? HoveredSlot.SlotIndex : -1;
        public int SelectedSlotIndex => SelectedSlot != null ? SelectedSlot.SlotIndex : -1;
        public ItemSO HoveredItem { get; private set; }
        public ItemSO SelectedItem { get; private set; }
        public int HoveredAmount { get; private set; }
        public int SelectedAmount { get; private set; }

        /// <summary>
        /// Gets or creates the singleton instance.
        /// </summary>
        /// <returns>InventoryManager instance.</returns>
        public static InventoryManager GetInstance()
        {
            if (instance != null) return instance;
            instance = FindFirstObjectByType<InventoryManager>();
            if (instance != null) return instance;

            var go = new GameObject("InventoryManager");
            instance = go.AddComponent<InventoryManager>();
            return instance;
        }

        /// <summary>
        /// Enforces the singleton instance on awake.
        /// </summary>
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            SetHoveredSlot(null);
            ClearSelection();
            instance = null;
        }

        #region ItemDragRelays
        internal void NotifyItemStartDrag(Inventory inventory, int index, ItemSO item, int amount)
        {
            ItemStartDrag?.Invoke(inventory, index, item, amount);
        }

        internal void NotifyItemEndDrag(Inventory inventory, int index, ItemSO item, int amount)
        {
            ItemEndDrag?.Invoke(inventory, index, item, amount);
        }
        #endregion

        #region Hovering 
        internal void SetHoveredSlot(InventorySlotPrefab slotUI)
        {
            InventorySlot slot = slotUI != null ? slotUI.Slot : null;
            ItemSO item = slot != null && !slot.IsEmpty ? slot.item : null;
            int amount = item != null ? slot.amount : 0;
            if (HoveredSlot == slotUI && HoveredItem == item && HoveredAmount == amount) return;

            Inventory previousInventory = HoveredInventory;
            if (previousInventory != null) previousInventory.SlotChanged -= HandleHoveredSlotChanged;
            HoveredSlot = slotUI;
            HoveredItem = item;
            HoveredAmount = amount;
            if (HoveredInventory != null) HoveredInventory.SlotChanged += HandleHoveredSlotChanged;
            HoveredItemChanged?.Invoke(slotUI, item);
        }

        internal void ClearHoveredSlot(InventorySlotPrefab slotUI)
        {
            // A delayed exit from one slot must not clear a newer hovered slot.
            if (HoveredSlot == slotUI) SetHoveredSlot(null);
        }

        private void HandleHoveredSlotChanged(int index, InventorySlot slot)
        {
            if (index == HoveredSlotIndex) SetHoveredSlot(HoveredSlot);
        }
        #endregion

        #region Selecting
        internal void NotifyClicked(InventorySlotPrefab slotUI, PointerEventData eventData)
        {
            Clicked?.Invoke(slotUI, eventData);
        }

        /// <summary>
        /// Clears the currently selected slot.
        /// </summary>
        public void ClearSelection()
        {
            SetSelectedSlot(null);
        }

        internal void SetSelectedSlot(InventorySlotPrefab slotUI)
        {
            InventorySlot slot = slotUI != null ? slotUI.Slot : null;
            ItemSO item = slot != null && !slot.IsEmpty ? slot.item : null;
            int amount = item != null ? slot.amount : 0;

            if (SelectedSlot == slotUI && SelectedItem == item && SelectedAmount == amount) return;

            Inventory previousInventory = SelectedInventory;
            InventorySlot previousSlot = SelectedSlot != null ? SelectedSlot.Slot : null;
            if (previousInventory != null) previousInventory.SlotChanged -= HandleSelectedSlotChanged;

            SelectedSlot = slotUI;
            SelectedItem = item;
            SelectedAmount = amount;

            Inventory inventory = SelectedInventory;
            if (inventory != null) inventory.SlotChanged += HandleSelectedSlotChanged;

            if (previousSlot != slot) previousSlot?.SetSelected(false);
            slot?.SetSelected(true);

            if (previousInventory != inventory) previousInventory?.NotifySelectedSlotChanged(null, 0);
            inventory?.NotifySelectedSlotChanged(item, amount);
            SelectedItemChanged?.Invoke(slotUI, item);
        }

        private void HandleSelectedSlotChanged(int index, InventorySlot slot)
        {
            if (index == SelectedSlotIndex) SetSelectedSlot(SelectedSlot);
        }
        #endregion

        /// <summary>
        /// Creates a new active inventory.
        /// </summary>
        /// <param name="slotCount">Number of slots.</param>
        /// <returns>The created inventory.</returns>
        public Inventory CreateInventory(int slotCount = 20)
        {
            activeInventory = new Inventory(slotCount);
            return activeInventory;
        }

        /// <summary>
        /// Registers a UI instance under a key.
        /// </summary>
        /// <param name="key">UI key.</param>
        /// <param name="ui">UI instance.</param>
        public void RegisterUI(string key, InventoryUI ui)
        {
            if (string.IsNullOrWhiteSpace(key) || ui == null) return;
            inventoryUIs[key] = ui;
            UIManager.GetInstance().Register(key, ui);
        }

        /// <summary>
        /// Gets a registered UI by key.
        /// </summary>
        /// <param name="key">UI key.</param>
        /// <returns>Registered UI or null.</returns>
        public InventoryUI GetUI(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;

            var ui = UIManager.GetInstance().Get<InventoryUI>(key);
            if (ui != null) return ui;

            inventoryUIs.TryGetValue(key, out ui);
            return ui;
        }
    }
}
