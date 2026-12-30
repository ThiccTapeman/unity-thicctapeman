# Movement

Add the abilities to `MovementManager`. Each player gets their own copy, so they can use the same dash asset without sharing a cooldown

`Inputs` reads the controls each frame. `FixedTick` handles physics and `AfterFixedTick` runs once the other abilities have had their turn
