# Inventory System

## Scope

This document covers the runtime inventory data model, manager, and UI integration.

## Core Types

- `Inventory` is the data container and API for item operations.
- `InventorySlot` stores one item type and its amount.
- `ItemSO` defines a single item type (stacking, icon, display name).
- `BasicItemSO` is the default concrete item asset.
- `InventoryLootSO` defines randomized loot tables.
- `InventoryManager` creates inventories and registers UIs by key.
- `InventoryUI` renders an `Inventory` into UI slots.
- `InventorySlotPrefab` drives per-slot UI and drag interactions.

## Inventory Data Model

`Inventory` is a plain C# class with a fixed-size `InventorySlot[]` array.

### Events

- `SlotChanged(index, slot)` fires after a specific slot changed.
- `InventoryChanged()` fires after any inventory change.
- `ItemDropped(item, amount)` fires when items are dropped via `DropFromSlot`.
- `ItemStartDrag(item, amount)` fires when a slot starts dragging an item.
- `ItemEndDrag(item, amount)` fires once when the drag finishes or is cancelled.

Drag events report the original item and the dragged amount, including half-stack drags. They fire on the source inventory, even when a drop moves the entire stack out of that inventory.

### Common Operations

- `AddItem(item, amount)` and `AddItemReturnRemaining(item, amount)`.
- `RemoveItem(item, amount)` and `RemoveAt(slotIndex, amount)`.
- `MoveSlot(fromIndex, toIndex)` swaps or stacks when possible.
- `SplitStack(fromIndex, toIndex, splitAmount)`.
- `TransferToInventory(target, fromIndex, toIndex)`.
- `TransferAmountToInventory(target, fromIndex, toIndex, amount)`.
- `QuickMoveToInventory(target, fromIndex)`.
- `SplitStackToInventory(target, fromIndex)`.
- `PopulateInventory(amount, lootTable)`.
- `SetItemAt(slotIndex, item, amount)` replaces a slot and emits change events.
- `TryUseItem(slotIndex, user)` invokes the item's custom use behavior.
- `Clear()`.

### Slot Behavior

`InventorySlot` supports:

- Stack checks via `CanStack(item)`.
- Adds via `Add(item, amount)`.
- Removes via `Remove(amount)`.
- `IsEmpty` when no item or amount is zero.

## InventoryManager

`InventoryManager` is a scene singleton for creating inventories and binding UI.

- `CreateInventory(slotCount)` returns a new `Inventory` and stores it as active.
- `RegisterUI(key, ui)` registers a UI instance for lookup.
- `GetUI(key)` returns a registered UI.
- `ItemStartDrag(inventory, slotIndex, item, amount)` and `ItemEndDrag(...)` report drags across all inventories.
- `HoveredSlot`, `HoveredInventory`, `HoveredSlotIndex`, `HoveredItem`, and `HoveredAmount` expose current pointer hover state.
- `HoveredItemChanged(slotUI, item)` fires when the hovered slot or its contents change, including changes while the pointer stays still. On exit, both arguments are null. Hovering an empty slot provides its UI slot and a null item.
- `Clicked(slotUI, eventData)` fires before selection or Shift-click quick moves. Call `eventData.Use()` in a handler to skip default click behavior.
- `SelectedSlot`, `SelectedInventory`, `SelectedSlotIndex`, `SelectedItem`, and `SelectedAmount` expose the current selection.
- `SelectedItemChanged(slotUI, item)` fires after selection or its contents change. `ClearSelection()` clears it and reports null arguments.

## InventoryUI

`InventoryUI` renders an inventory into slot prefab instances.

Key behavior:

- `Bind(inventory)` attaches the UI and subscribes to inventory events.
- `Unbind()` detaches and removes event subscriptions.
- `ResizeSlots(count)` creates or removes slot instances.
- `GetOtherInventory(current)` returns another visible inventory for quick moves.

## InventorySlotPrefab (UI + Input)

`InventorySlotPrefab` handles interaction and drag/drop. It uses `InputManager` temp actions for shift and mouse state.

Interaction rules:

- Clicking selects one slot across all inventories, including empty slots. Repeated clicks still fire `Clicked`.
- Left click with Shift quick-moves the slot to another open inventory.
- Hover with Shift + left mouse also quick-moves.
- Left-drag moves the entire stack.
- Right-drag moves half the stack.
- Drop onto another slot moves or merges the stack.

Drag icon details:

- A runtime icon is created under the parent `Canvas`.
- The icon copies the amount text styling from the slot prefab when possible.

Disabling or rebinding a slot cancels its drag and clears its hover and selection states. Unbinding an inventory UI also unbinds its slots.

### Custom clicks and selection

Read `IsSelected` on `InventorySlotPrefab` or its `InventorySlot`. Selection stays with the slot when contents change. Bound UI slots update through `SelectedChanged(bool)`. Assign the optional `selectedImage` for selection visuals, or let auto-find locate a child image containing "select" in its name.

```csharp
private void HandleClicked(InventorySlotPrefab slotUI, PointerEventData eventData)
{
    // The previous selection is still available here.
    if (eventData.button == PointerEventData.InputButton.Right)
    {
        OpenItemMenu(slotUI);
        eventData.Use();
    }
}
```

Subscribe with `manager.Clicked += HandleClicked` and unsubscribe when your component is disabled. Use `SelectedItemChanged` for behavior that needs the updated selection.

### Custom hover and highlighting

Each slot exposes `BoundInventory`, `SlotIndex`, `Slot`, `Item`, and `IsHovered`. Call `SetHighlighted(bool)` to control a slot's highlight from another script. External highlighting and pointer hover both keep the highlight visible; clearing one does not clear the other.

You can also highlight directly through the data slot with `inventory.GetSlot(index).SetHighlighted(true)` and read `slot.IsHighlighted`. Bound UI slots update immediately through `HighlightChanged(bool)`, including for empty slots. The state is retained before a UI is bound and stays with the slot when items move or are cleared. Data-slot highlighting, UI-component highlighting, and pointer hover each keep the highlight visible independently.

```csharp
for (int i = 0; i < inventory.SlotCount; i++)
{
    var slot = inventory.GetSlot(i);
    slot.SetHighlighted(!slot.IsEmpty && slot.item == watchedItem);
}
```

For example, a component can highlight a related slot whenever a particular item is hovered:

```csharp
private InventoryManager manager;
[SerializeField] private InventorySlotPrefab relatedSlot;
[SerializeField] private ItemSO watchedItem;

private void OnEnable()
{
    manager = InventoryManager.GetInstance();
    manager.HoveredItemChanged += HandleHoveredItemChanged;
    HandleHoveredItemChanged(manager.HoveredSlot, manager.HoveredItem);
}

private void OnDisable()
{
    if (manager != null)
        manager.HoveredItemChanged -= HandleHoveredItemChanged;
    if (relatedSlot != null)
        relatedSlot.SetHighlighted(false);
}

private void HandleHoveredItemChanged(InventorySlotPrefab slotUI, ItemSO item)
{
    if (relatedSlot != null)
        relatedSlot.SetHighlighted(item != null && item == watchedItem);
}
```

## ItemSO

`ItemSO` defines the data for a single item type:

- It is abstract. Create ordinary assets through **ThiccTapeman > Inventory > Item**, which creates a `BasicItemSO`.
- `displayName`, `icon`, `isStackable`, `maxStack`.
- `TryUseItem(user)` can be overridden to implement item use.
- Override `TryUseItem(inventory, slotIndex, user)` when behavior needs the source inventory or slot. The default implementation forwards to `TryUseItem(user)`.

For custom items, inherit from `ItemSO` and add a `CreateAssetMenu` attribute to the concrete class. Inventories and loot tables accept all item subclasses.

Item assets hold shared definitions. Store cooldowns, remaining uses, and other per-instance state in runtime data rather than changing the asset.

## InventoryLootSO

`InventoryLootSO` defines randomized loot draws:

- Each entry has `item`, `probability`, `minAmount`, `maxAmount`.
- `TryGetItem(out item, out amount)` attempts one draw. It chooses an entry uniformly, checks its probability, and chooses an inclusive amount range. A failed probability check returns false.
- Inherit from `InventoryLootSO` and override `TryGetItem` for custom loot rules. An override does not need to populate `entries`.
- `Inventory.PopulateInventory` draws items until the target count or attempts are exhausted.

## Merge Example

The merge-specific classes live in `Examples/Inventory/Scripts/Merge`:

- `MergeStackItemSO` is the abstract base for mergeable items. It exposes `mergeStack`, `NextItem`, and `IsMaxed`, and sets the stack capacity to two in the editor.
- `MergeItemSO` is an ordinary mergeable item.
- `MergeStackSO.items` defines the ordered progression. The final item has no next item. Assign the stack asset to every item in that progression.
- `LootTableSO` is a concrete example loot table derived from `InventoryLootSO`. Chests and generators also accept other `InventoryLootSO` subclasses.
- `MergeGeneratorSO` draws loot into the same inventory when used. It remains in its slot; a full inventory adds nothing. If only part of a reward fits, it adds the portion that fits.
- `MergeChestSO` replaces itself with one loot draw when used. If the draw fails or its amount exceeds the reward's slot capacity, the chest stays intact.

`MergeInventory` upgrades a stack of exactly two matching merge items through `NextItem`. Maxed items stop upgrading. Selecting an item and clicking it again invokes `Inventory.TryUseItem`. Chests and generators can appear at any level of a merge progression and override the same use method.

Create these assets through **ThiccTapeman > Examples > Merge**. The existing ItemA–ItemD assets are wired to `Data/MergeStack.asset`, independently of the loot table.

## Example Usage

```csharp
var manager = InventoryManager.GetInstance();
var inventory = manager.CreateInventory(20);

inventory.AddItem(healthPotion, 3);

var ui = manager.GetUI("PlayerInventory");
inventory.AttachUI(ui);
```

## Common Pitfalls

- `InventoryUI` needs a valid `slotPrefab` and `slotsParent` reference.
- `InventorySlotPrefab` expects `Image` and `TMP_Text` components for icon/name/amount.
- `GetOtherInventory` returns the first other bound UI, so keep only the inventories you want open.

## File References

- `Assets/ThiccTapeman/Scripts/InventorySystem/Inventory.cs`
- `Assets/ThiccTapeman/Scripts/InventorySystem/InventorySlot.cs`
- `Assets/ThiccTapeman/Scripts/InventorySystem/ItemSO.cs`
- `Assets/ThiccTapeman/Scripts/InventorySystem/InventoryLootSO.cs`
- `Assets/ThiccTapeman/Scripts/InventorySystem/InventoryManager.cs`
- `Assets/ThiccTapeman/Scripts/InventorySystem/InventoryUI.cs`
- `Assets/ThiccTapeman/Scripts/InventorySystem/InventorySlotPrefab.cs`
