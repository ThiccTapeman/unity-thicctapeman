# Levels

I use `LevelSectionSO` for one part of a level and `LevelSectionsSO` for the order they go in. That way I can reuse a section in a couple of levels

`LoadLevel` can start a transition. If you need the new sections to be there already, wait for `OnLevelBuilt`

Checkpoints work with both 2D and 3D triggers. `OnCheckpoint` fires when the active checkpoint changes
