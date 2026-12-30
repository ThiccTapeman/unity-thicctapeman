using System;
using System.Collections.Generic;

namespace ThiccTapeman.Grid.Pathfinding
{
    public interface GridPathfindingObject
    {
        int gCost { get; set; }
        int hCost { get; set; }
        int fCost { get; set; }
        int xPos { get; set; }
        int yPos { get; set; }
        GridPathfindingObject cameFromNode { get; set; }

        public void CalculateFCost()
        {
            fCost = gCost + hCost;
        }
    }

    public static class GridPathfinding
    {
        private const int MOVE_STRAIGHT_COST = 10;

        /// <summary>Finds a shortest path using the four neighbouring tiles.</summary>
        /// <param name="grid">The grid containing the pathfinding objects.</param>
        /// <param name="startX">Starting column.</param>
        /// <param name="startY">Starting row.</param>
        /// <param name="endX">Destination column.</param>
        /// <param name="endY">Destination row.</param>
        /// <param name="tileReachable">Checks whether a tile inside the grid can be entered.</param>
        /// <returns>Both endpoints and the tiles between them, or null if there is no path.</returns>
        /// <example><code>
        /// var path = GridPathfinding.AStar(grid, 0, 0, 4, 2, (map, x, y) => true);
        /// </code></example>
        public static List<GridPathfindingObject> AStar(GridXY grid, int startX, int startY, int endX, int endY,
            Func<GridXY, int, int, bool> tileReachable)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (tileReachable == null) throw new ArgumentNullException(nameof(tileReachable));
            if (!(grid.GetGridObject(startX, startY) is GridPathfindingObject start)) return null;
            if (!(grid.GetGridObject(endX, endY) is GridPathfindingObject end)) return null;

            start.gCost = 0;
            start.hCost = CalculateDistanceCost(start, end);
            start.CalculateFCost();
            start.cameFromNode = null;

            List<GridPathfindingObject> open = new List<GridPathfindingObject> { start };
            HashSet<GridPathfindingObject> closed = new HashSet<GridPathfindingObject>();

            while (open.Count > 0)
            {
                GridPathfindingObject current = GetLowestFCostObject(open);
                if (current == end) return CalculatePath(end);

                open.Remove(current);
                closed.Add(current);

                CheckNeighbour(current.xPos + 1, current.yPos);
                CheckNeighbour(current.xPos - 1, current.yPos);
                CheckNeighbour(current.xPos, current.yPos + 1);
                CheckNeighbour(current.xPos, current.yPos - 1);

                void CheckNeighbour(int x, int y)
                {
                    if (!(grid.GetGridObject(x, y) is GridPathfindingObject neighbour)) return;
                    if (closed.Contains(neighbour) || !tileReachable(grid, x, y)) return;

                    int cost = current.gCost + MOVE_STRAIGHT_COST;
                    bool inOpen = open.Contains(neighbour);
                    if (inOpen && cost >= neighbour.gCost) return;

                    neighbour.cameFromNode = current;
                    neighbour.gCost = cost;
                    neighbour.hCost = CalculateDistanceCost(neighbour, end);
                    neighbour.CalculateFCost();
                    if (!inOpen) open.Add(neighbour);
                }
            }

            return null;
        }

        private static List<GridPathfindingObject> CalculatePath(GridPathfindingObject endObject)
        {
            List<GridPathfindingObject> path = new List<GridPathfindingObject>() { endObject };

            GridPathfindingObject currentObject = endObject;
            while (currentObject.cameFromNode != null)
            {
                path.Add(currentObject.cameFromNode);
                currentObject = currentObject.cameFromNode;
            }

            path.Reverse();

            return path;
        }

        private static GridPathfindingObject GetLowestFCostObject(List<GridPathfindingObject> gridObjectList)
        {
            GridPathfindingObject lowestFCostObject = gridObjectList[0];

            for (int i = 1; i < gridObjectList.Count; i++)
            {
                if (gridObjectList[i].fCost < lowestFCostObject.fCost)
                {
                    lowestFCostObject = gridObjectList[i];
                }
            }

            return lowestFCostObject;
        }

        private static int CalculateDistanceCost(GridPathfindingObject a, GridPathfindingObject b)
        {
            int xDistance = Math.Abs(a.xPos - b.xPos);
            int yDistance = Math.Abs(a.yPos - b.yPos);
            return MOVE_STRAIGHT_COST * (xDistance + yDistance);
        }
    }
}
