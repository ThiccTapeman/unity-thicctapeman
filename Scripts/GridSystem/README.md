# GridXY

I use `GridXY` when I want to work with tiles without having to keep track of their world positions. Each tile gets its own `GridObjectAbstract`

For pathfinding, implement `GridPathfindingObject` on the tile and pass `AStar` a function that checks if you can enter it. The path includes both ends. If you can't get there it returns `null`
