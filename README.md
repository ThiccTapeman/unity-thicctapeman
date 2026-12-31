# ThiccTapeman Unity

A collection of scripts I use in Unity. You can use the inventory without the UI, for example, or just grab a couple of the helpers in [Utils](Scripts/Utils).

## Adding it to a project

I use Unity 6000.3. With Git installed, open **Window → Package Manager**, click **+**, choose **Install package from Git URL** and paste

```text
https://github.com/ThiccTapeman/unity-thicctapeman.git
```

## Trying it out

For a quick example, create an empty GameObject and add [GridExample](Examples/Grid/Scripts/GridExample.cs). Assign a cube prefab to Tile Prefab and set both tile sizes to 1. Drag a second empty object into Highlight and assign a different material to Highlight Material. Hit Play and move the highlight around the grid. Have a look at Awake if you're curious how each tile gets its position.

For something a bit more practical, say you press jump just before you land. I'd still want the character to jump. With a Player action map and a Jump action set up in the [input system](Docs/InputSystem.md), you can check for that in your movement script.

```csharp
var jump = ThiccTapeman.Input.InputManager.GetInstance().GetAction("Player", "Jump");
if (isGrounded && jump != null && jump.BufferedTriggered(0.12f)) Jump();
```

The order matters here. Checking the buffer consumes the press, so I check if I'm on the ground first.

There's more on [movement](Scripts/MovementSystem), [inventory](Docs/InventorySystem.md), [UI](Docs/UISystem.md), [levels](Scripts/LevelSystem) and [swapping colors](Docs/ThreeColors.md). The [examples](Examples) also cover pathfinding and merging items.
