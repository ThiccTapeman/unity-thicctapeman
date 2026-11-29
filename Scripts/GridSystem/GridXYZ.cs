using System;
using TMPro;
using UnityEngine;
using ThiccTapeman.Utils;

namespace ThiccTapeman.Grid
{
    /// <summary>A three-dimensional grid whose local axes can be positioned and rotated in world space.</summary>
    public class GridXYZ
    {
        public sealed class OnGridObjectChangedEventArgs : EventArgs
        {
            public int x;
            public int y;
            public int z;
            public GridObjectAbstractXYZ gridObject;
        }

        public event EventHandler<OnGridObjectChangedEventArgs> OnGridObjectChanged;
        public event Action<Vector3> OnGridPositionChanged;
        public event Action<Vector3> OnGridRotationChanged;
        public event Action<Vector3> OnGridTileSizeChanged;

        private Vector3 gridPosition;
        private Vector3 gridRotation;
        private readonly int gridWidth;
        private readonly int gridHeight;
        private readonly int gridDepth;
        private float gridTileSizeX;
        private float gridTileSizeY;
        private float gridTileSizeZ;
        private readonly Func<GridXYZ, int, int, int, GridObjectAbstractXYZ> createDefaultType;
        private readonly GridObjectAbstractXYZ[,,] grid;
        private readonly bool debug;
        private TextMeshPro[,,] debugTextMeshes;

        public GridXYZ(int gridWidth, int gridHeight, int gridDepth, float gridTileSize,
            Func<GridXYZ, int, int, int, GridObjectAbstractXYZ> createDefaultType)
            : this(gridWidth, gridHeight, gridDepth, gridTileSize, gridTileSize, gridTileSize,
                Vector3.zero, Vector3.zero, createDefaultType, false)
        { }

        public GridXYZ(int gridWidth, int gridHeight, int gridDepth, float gridTileSize,
            Func<GridXYZ, int, int, int, GridObjectAbstractXYZ> createDefaultType, bool debug)
            : this(gridWidth, gridHeight, gridDepth, gridTileSize, gridTileSize, gridTileSize,
                Vector3.zero, Vector3.zero, createDefaultType, debug)
        { }

        public GridXYZ(int gridWidth, int gridHeight, int gridDepth, float gridTileSize,
            Vector3 gridPosition, Vector3 gridRotation,
            Func<GridXYZ, int, int, int, GridObjectAbstractXYZ> createDefaultType, bool debug = false)
            : this(gridWidth, gridHeight, gridDepth, gridTileSize, gridTileSize, gridTileSize,
                gridPosition, gridRotation, createDefaultType, debug)
        { }

        public GridXYZ(int gridWidth, int gridHeight, int gridDepth,
            float gridTileSizeX, float gridTileSizeY, float gridTileSizeZ,
            Vector3 gridPosition, Vector3 gridRotation,
            Func<GridXYZ, int, int, int, GridObjectAbstractXYZ> createDefaultType, bool debug = false)
        {
            if (gridWidth <= 0 || gridHeight <= 0 || gridDepth <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridWidth), "Grid dimensions must be greater than zero.");
            if (gridTileSizeX <= 0 || gridTileSizeY <= 0 || gridTileSizeZ <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridTileSizeX), "Grid tile sizes must be greater than zero.");

            this.gridWidth = gridWidth;
            this.gridHeight = gridHeight;
            this.gridDepth = gridDepth;
            this.gridTileSizeX = gridTileSizeX;
            this.gridTileSizeY = gridTileSizeY;
            this.gridTileSizeZ = gridTileSizeZ;
            this.gridPosition = gridPosition;
            this.gridRotation = gridRotation;
            this.createDefaultType = createDefaultType ?? throw new ArgumentNullException(nameof(createDefaultType));
            this.debug = debug;

            grid = new GridObjectAbstractXYZ[gridWidth, gridHeight, gridDepth];
            for (int x = 0; x < gridWidth; x++)
                for (int y = 0; y < gridHeight; y++)
                    for (int z = 0; z < gridDepth; z++)
                        grid[x, y, z] = createDefaultType(this, x, y, z);

            RefreshDebug();
        }

        public void SetGridPosition(Vector3 position)
        {
            if (gridPosition == position) return;
            gridPosition = position;
            RelocatePositions();
            OnGridPositionChanged?.Invoke(gridPosition);
        }

        public void SetGridRotation(Vector3 rotation)
        {
            if (gridRotation == rotation) return;
            gridRotation = rotation;
            RelocatePositions();
            OnGridRotationChanged?.Invoke(gridRotation);
        }

        public void SetGridTileSize(float tileSize) => SetGridTileSize(tileSize, tileSize, tileSize);
        public void SetGridTileSize(float tileSizeX, float tileSizeY, float tileSizeZ)
        {
            if (tileSizeX <= 0 || tileSizeY <= 0 || tileSizeZ <= 0)
                throw new ArgumentOutOfRangeException(nameof(tileSizeX), "Grid tile sizes must be greater than zero.");
            if (Mathf.Approximately(gridTileSizeX, tileSizeX) &&
                Mathf.Approximately(gridTileSizeY, tileSizeY) &&
                Mathf.Approximately(gridTileSizeZ, tileSizeZ)) return;

            gridTileSizeX = tileSizeX;
            gridTileSizeY = tileSizeY;
            gridTileSizeZ = tileSizeZ;
            RelocatePositions();
            OnGridTileSizeChanged?.Invoke(new Vector3(gridTileSizeX, gridTileSizeY, gridTileSizeZ));
        }

        public void GetGridSize(out int width, out int height, out int depth)
        { width = gridWidth; height = gridHeight; depth = gridDepth; }
        public int GetGridWidth() => gridWidth;
        public int GetGridHeight() => gridHeight;
        public int GetGridDepth() => gridDepth;
        public void GetGridWidth(out int width) => width = gridWidth;
        public void GetGridHeight(out int height) => height = gridHeight;
        public void GetGridDepth(out int depth) => depth = gridDepth;
        public void GetTileSize(out float x, out float y, out float z)
        { x = gridTileSizeX; y = gridTileSizeY; z = gridTileSizeZ; }
        public void GetTileSizeX(out float tileSizeX) => tileSizeX = gridTileSizeX;
        public void GetTileSizeY(out float tileSizeY) => tileSizeY = gridTileSizeY;
        public void GetTileSizeZ(out float tileSizeZ) => tileSizeZ = gridTileSizeZ;
        public void GetGridPosition(out Vector3 position) => position = gridPosition;
        public void GetGridRotation(out Vector3 rotation) => rotation = gridRotation;

        public Vector3 GridToWorldPosition(int x, int y, int z) => GridToWorldPosition(x, y, z, out _);
        public Vector3 GridToWorldPosition(Vector3Int position) => GridToWorldPosition(position.x, position.y, position.z);
        public Vector3 GridToWorldPosition(int x, int y, int z, out Vector3 rotation)
        {
            Vector3 localPosition = new Vector3(x * gridTileSizeX, y * gridTileSizeY, z * gridTileSizeZ);
            rotation = gridRotation;
            return Quaternion.Euler(gridRotation) * localPosition + gridPosition;
        }

        public void WorldToGridPosition(Vector3 worldPosition, out int x, out int y, out int z)
        {
            Vector3 localPosition = Quaternion.Inverse(Quaternion.Euler(gridRotation)) * (worldPosition - gridPosition);
            x = Mathf.FloorToInt((localPosition.x + gridTileSizeX / 2f) / gridTileSizeX);
            y = Mathf.FloorToInt((localPosition.y + gridTileSizeY / 2f) / gridTileSizeY);
            z = Mathf.FloorToInt((localPosition.z + gridTileSizeZ / 2f) / gridTileSizeZ);
        }

        public Vector3 SnapWorldPositionToGrid(Vector3 position)
        {
            WorldToGridPosition(position, out int x, out int y, out int z);
            return GridToWorldPosition(x, y, z);
        }

        public GridObjectAbstractXYZ GetGridObject(Vector3 worldPosition)
        { WorldToGridPosition(worldPosition, out int x, out int y, out int z); return GetGridObject(x, y, z); }
        public GridObjectAbstractXYZ GetGridObject(Vector3Int position) => GetGridObject(position.x, position.y, position.z);
        public GridObjectAbstractXYZ GetGridObject(int x, int y, int z)
            => PositionIsInsideGrid(x, y, z) ? grid[x, y, z] : null;

        public GridObjectAbstractXYZ SetGridObject(Vector3 worldPosition, GridObjectAbstractXYZ gridObject = null)
        { WorldToGridPosition(worldPosition, out int x, out int y, out int z); return SetGridObject(x, y, z, gridObject); }
        public GridObjectAbstractXYZ SetGridObject(int x, int y, int z, GridObjectAbstractXYZ gridObject = null)
        {
            if (!PositionIsInsideGrid(x, y, z)) return null;
            grid[x, y, z] = gridObject ?? createDefaultType(this, x, y, z);
            TriggerGridObjectChanged(x, y, z);
            return grid[x, y, z];
        }

        /// <summary>
        /// Notifies listeners that the object at the supplied coordinates changed internally.
        /// SetGridObject calls this automatically when replacing an object.
        /// </summary>
        public void TriggerGridObjectChanged(int x, int y, int z)
        {
            if (!PositionIsInsideGrid(x, y, z)) return;

            OnGridObjectChanged?.Invoke(this, new OnGridObjectChangedEventArgs
            {
                x = x,
                y = y,
                z = z,
                gridObject = grid[x, y, z]
            });
        }

        public void RelocatePositions()
        {
            ForEachGridObject(gridObject => gridObject.RelocatePositions());
            RefreshDebug();
        }

        public void UpdateAllGridObjects() => ForEachGridObject(gridObject => gridObject.Update());

        public void UpdateGridObjectsArea(int x, int y, int z, int size)
            => UpdateGridObjectsArea(x, y, z, size, size, size);

        public void UpdateGridObjectsArea(int x, int y, int z, int width, int height, int depth)
        {
            int startX = x - Mathf.Max(width / 2, 0);
            int startY = y - Mathf.Max(height / 2, 0);
            int startZ = z - Mathf.Max(depth / 2, 0);
            int endX = startX + Mathf.Max(width, 1);
            int endY = startY + Mathf.Max(height, 1);
            int endZ = startZ + Mathf.Max(depth, 1);

            for (int currentX = Mathf.Max(startX, 0); currentX < Mathf.Min(endX, gridWidth); currentX++)
                for (int currentY = Mathf.Max(startY, 0); currentY < Mathf.Min(endY, gridHeight); currentY++)
                    for (int currentZ = Mathf.Max(startZ, 0); currentZ < Mathf.Min(endZ, gridDepth); currentZ++)
                        grid[currentX, currentY, currentZ].Update();
        }

        public bool PositionIsInsideGrid(int x, int y, int z)
            => x >= 0 && x < gridWidth && y >= 0 && y < gridHeight && z >= 0 && z < gridDepth;
        public bool PositionIsInsideGrid(Vector3 worldPosition)
        { WorldToGridPosition(worldPosition, out int x, out int y, out int z); return PositionIsInsideGrid(x, y, z); }

        private void ForEachGridObject(Action<GridObjectAbstractXYZ> action)
        {
            for (int x = 0; x < gridWidth; x++)
                for (int y = 0; y < gridHeight; y++)
                    for (int z = 0; z < gridDepth; z++)
                        action(grid[x, y, z]);
        }

        private void RefreshDebug()
        {
            if (!debug) return;
            if (debugTextMeshes == null) debugTextMeshes = new TextMeshPro[gridWidth, gridHeight, gridDepth];
            for (int x = 0; x < gridWidth; x++)
                for (int y = 0; y < gridHeight; y++)
                    for (int z = 0; z < gridDepth; z++)
                    {
                        Vector3 position = GridToWorldPosition(x, y, z);
                        string value = grid[x, y, z].ToString();
                        if (debugTextMeshes[x, y, z] == null)
                            debugTextMeshes[x, y, z] = Text.CreateWorldText(value, position);
                        else
                        {
                            debugTextMeshes[x, y, z].transform.position = position;
                            debugTextMeshes[x, y, z].text = value;
                        }
                    }
        }
    }

    /// <summary>Base object stored by <see cref="GridXYZ"/>.</summary>
    public abstract class GridObjectAbstractXYZ
    {
        protected GridXYZ grid;
        public int x;
        public int y;
        public int z;

        protected GridObjectAbstractXYZ(GridXYZ grid, int x, int y, int z)
        { this.grid = grid; this.x = x; this.y = y; this.z = z; }

        public virtual void Update() { }

        /// <summary>Notifies the owning grid that this object's state changed.</summary>
        public void TriggerGridObjectChanged()
        {
            grid.TriggerGridObjectChanged(x, y, z);
        }

        public virtual void RelocatePositions() { }
    }
}
