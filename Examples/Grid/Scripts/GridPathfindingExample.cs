using UnityEngine;
using ThiccTapeman.Grid;
using UnityEngine.Serialization;
using UnityEngine.InputSystem;
using ThiccTapeman.Grid.Pathfinding;
using System.Collections.Generic;

public class GridPathfindingExample : MonoBehaviour
{
    private GridXY grid;

    [FormerlySerializedAs("gameObject")]
    public GameObject tilePrefab;
    public Material occupiedMaterial;
    public Material pathHighlightedMaterial;

    public int gridSizeX = 20;
    public int gridSizeY = 20;
    public Vector3 position;
    public Vector3 rotation;
    public float tileSizeX;
    public float tileSizeY;

    public Transform projectionDebugObject;
    public bool projectionDebug = false;

    public bool Debug;


    private void Awake()
    {
        grid = new GridXY(gridSizeX, gridSizeY, tileSizeX, tileSizeY, position, rotation, (grid, x, y) =>
        {
            GameObject obj = Instantiate(tilePrefab);

            obj.name = $"grid_object ({x},{y})";
            obj.transform.SetParent(transform);
            obj.transform.position = grid.GridToWorldPosition(x, y, out Vector3 rotation);
            obj.transform.rotation = Quaternion.Euler(rotation);

            bool occupied = (x != 0 || y != 0) && Random.value < 0.2f;
            if (occupied) obj.GetComponent<Renderer>().sharedMaterial = occupiedMaterial;

            return new GridObject(grid, x, y, obj.transform, occupied);
        }, Debug);
    }

    private void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (Camera.main == null) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane plane = new Plane(Quaternion.Euler(rotation) * Vector3.forward, position);
        if (!plane.Raycast(ray, out float distance)) return;

        grid.WorldToGridPosition(ray.GetPoint(distance), out int x, out int y);
        List<GridPathfindingObject> path = GridPathfinding.AStar(grid, 0, 0, x, y,
            (map, column, row) => !((GridObject)map.GetGridObject(column, row)).occupied);
        if (path == null) return;

        foreach (GridObject tile in path)
        {
            tile.transform.GetComponent<Renderer>().sharedMaterial = pathHighlightedMaterial;
        }
    }

    private void OnValidate()
    {
        if (grid == null) return;

        grid.SetGridPosition(position);
        grid.SetGridRotation(rotation);
        grid.SetGridTileSize(tileSizeX, tileSizeY);
    }

    public class GridObject : GridObjectAbstract, GridPathfindingObject
    {
        public Transform transform;
        public bool occupied;

        public GridObject(GridXY grid, int x, int y, Transform transform, bool occupied) : base(grid, x, y)
        {
            this.transform = transform;
            this.occupied = occupied;

            xPos = x;
            yPos = y;
        }

        public override string ToString()
        {
            return $"({x},{y})";
        }

        public override void RelocatePositions()
        {
            if (transform == null) return;

            transform.position = grid.GridToWorldPosition(x, y, out Vector3 rotation);
            transform.rotation = Quaternion.Euler(rotation);
        }

        public int gCost { get; set; }
        public int hCost { get; set; }
        public int fCost { get; set; }
        public GridPathfindingObject cameFromNode { get; set; }
        public int xPos { get; set; }
        public int yPos { get; set; }

    }
}
