
# UI System

`Assets/ThiccTapeman/Scripts/UISystem` now contains the shared UI runtime for ThiccTapeman.

It gives you:

- A central `UIManager` singleton and `UIManager.Instance` / `UIManager.GetInstance()`
- A common `UIElement` base class
- Registration and lookup by ID or by type
- `Show`, `Hide`, `Toggle`, and `Refresh`
- A screen stack via `PushScreen` / `PopScreen`
- A popup queue via `ShowPopup` / `ShowConfirm`
- Input mode state via `SetInputMode`
- Optional pause handling for visible UI elements

## Folder Layout

- `UIManager.cs`
- `UIElement.cs`
- `UIInputMode.cs`
- `UIScreen.cs`
- `UIPanel.cs`
- `UIPopup.cs`
- `UITooltip.cs`
- `UIToast.cs`
- `UIWindow.cs`
- `UIHudElement.cs`
- `UIPopupRequest.cs`

## Core Types

### UIManager

`UIManager` is the central registry and control API for gameplay UI.

Main entry points:

```csharp
var ui = UIManager.Instance;
// or
var ui = UIManager.GetInstance();
```

Supported calls:

```csharp
UIManager.Instance.Show("Inventory");
UIManager.Instance.Hide("Inventory");
UIManager.Instance.Toggle("PauseMenu");

UIManager.Instance.Get("Inventory");
UIManager.Instance.Get<InventoryUI>();
UIManager.Instance.Get<InventoryUI>("Inventory.Player");
UIManager.Instance.GetAll<InventoryUI>();

UIManager.Instance.Register("Inventory.Player", inventoryPanel);
UIManager.Instance.Unregister("Inventory.Player");

UIManager.Instance.PushScreen("MainMenu");
UIManager.Instance.PopScreen();

UIManager.Instance.ShowPopup("Item picked up");
UIManager.Instance.ShowConfirm("Delete save?", OnYes, OnNo);

UIManager.Instance.SetInputMode(UIInputMode.Game);
UIManager.Instance.SetInputMode(UIInputMode.UI);
UIManager.Instance.SetInputMode(UIInputMode.GameAndUI);
```

### UIElement

All managed UI pieces inherit from `UIElement`.

Implemented API:

```csharp
public abstract class UIElement : MonoBehaviour
{
    public string Id { get; }
    public bool IsVisible { get; }
    public bool PauseGameWhenVisible { get; }

    public virtual void Show() {}
    public virtual void Hide() {}
    public virtual void Toggle() {}
    public virtual void Refresh() {}
}
```

Important serialized fields on `UIElement`:

- `id`: stable manager key; falls back to the GameObject name when empty
- `registerWithManager`: auto-registers in `Awake`
- `pauseGameWhenVisible`: pauses the game by setting `Time.timeScale = 0` while visible

### Subclasses

These subclasses exist and are ready to extend:

- `UIScreen`
- `UIPanel`
- `UIPopup`
- `UITooltip`
- `UIToast`
- `UIWindow`
- `UIHudElement`

Right now they are lightweight type markers except `UIPopup`, which also handles popup request lifecycle.

## Screen Stack

`PushScreen` hides the current top screen, shows the new one, and makes it the active stack entry.

```csharp
UIManager.Instance.PushScreen("PauseMenu");
```

`PopScreen` hides the top screen and re-shows the previous one if it exists.

```csharp
UIManager.Instance.PopScreen();
```

Use `UIScreen` for menus, pause screens, and other full-screen flows.

## Popups

`ShowPopup` and `ShowConfirm` enqueue popup requests inside `UIManager`.

```csharp
UIManager.Instance.ShowPopup("Saved game");
UIManager.Instance.ShowConfirm("Delete save?", DeleteSave, CancelDelete);
```

`UIPopup` exposes:

- `CurrentRequest`
- `Present(request)`
- `Confirm()`
- `Cancel()`
- `Dismiss()`

The manager handles queueing. A concrete popup prefab or presenter can subclass `UIPopup` and render `CurrentRequest.Message` however you want.

## Input Mode

`UIManager.SetInputMode` tracks whether the game is in gameplay input, UI input, or both.

Current behavior:

- `Game`: hides cursor and locks it
- `UI`: shows cursor and unlocks it
- `GameAndUI`: shows cursor and confines it

The manager also exposes `InputMode` and `InputModeChanged`.

## Pause Handling

Any `UIElement` can pause the game while visible by enabling `pauseGameWhenVisible`.

That is useful for:

- pause menus
- confirm dialogs
- modal settings windows

The manager caches the previous `Time.timeScale` and restores it when pausing UI closes.

## Inventory Integration

The inventory system now uses the shared UI system instead of its own UI registry.

Key changes:

- `InventoryUI` now inherits from `UIPanel`
- `Inventory.AttachUI(string uiKey)` resolves through `UIManager`
- `InventoryManager.RegisterUI` forwards registration into `UIManager`
- `InventoryUI.GetOtherInventory` now finds other visible inventories via `UIManager.GetAll<InventoryUI>()`

Example:

```csharp
var inventory = InventoryManager.GetInstance().CreateInventory(20);

UIManager.Instance.Register("Inventory.Player", inventoryUI);
inventory.AttachUI("Inventory.Player");
UIManager.Instance.Show("Inventory.Player");
```

You can still attach directly by reference:

```csharp
inventory.AttachUI(inventoryUI);
```

## Minimum Working Pattern

For a new gameplay panel:

1. Inherit from `UIPanel`, `UIScreen`, or another UI base type.
2. Set the element ID in the inspector or register it with `UIManager.Register`.
3. Use `UIManager.Instance.Show`, `Hide`, `Toggle`, `Get`, or `PushScreen`.
4. Override `Refresh()` when the element needs to redraw runtime data.

Minimal example:

```csharp
using ThiccTapeman.UI;

public class InventoryPanel : UIPanel
{
    public override void Refresh()
    {
        // Redraw runtime state here.
    }
}
```

## Current Scope

Implemented now:

- UI manager singleton
- UI base classes
- registration and lookup
- show/hide/toggle
- screen stack
- popup queue core
- input mode state
- pause handling
- inventory integration

Not implemented as finished widgets yet:

- visual popup presenter
- tooltip presenter
- toast presenter
- transition animation system
- explicit focus navigation layer

Those pieces should be built on top of the current `UIManager` and `UIElement` API instead of bypassing it.
