using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ThiccTapeman.LevelSystem
{
    /// <summary>
    /// MonoBehaviour wrapper for a level section that can be baked to data.
    /// </summary>
    [DisallowMultipleComponent]
    public partial class LevelSection : MonoBehaviour
    {
        // ------------------------------------ //
        // Placement Types And Configuration    //
        // ------------------------------------ //
        #region Placement Types And Configuration

        private struct PendingPlacement
        {
            public GameObject Instance;
            public LevelSectionSO.PrefabPlacement Placement;

            public PendingPlacement(GameObject instance, LevelSectionSO.PrefabPlacement placement)
            {
                Instance = instance;
                Placement = placement;
            }
        }

        private struct PendingTileRefresh
        {
            public Tilemap Tilemap;
            public LevelSectionSO.TilemapLayerData Layer;

            public PendingTileRefresh(Tilemap tilemap, LevelSectionSO.TilemapLayerData layer)
            {
                Tilemap = tilemap;
                Layer = layer;
            }
        }

        public LevelSectionSO sectionData;
        public Transform tilemapRoot;
        public Transform prefabRoot;
        public LevelSection needSectionAhead;
        public LevelSection needSectionBehind;

        public bool useSectionBounds = true;
        public bool useDataBounds = true;
        [SerializeField] private Bounds sectionBounds;
        [Header("Section Connections")]
        [FormerlySerializedAs("groundLevelLocalY")]
        [Tooltip("Entry height relative to this section's transform. Shown in green.")]
        [SerializeField] private float startLocalY = 0f;
        [Tooltip("Exit height relative to this section's transform. Shown in red.")]
        [SerializeField] private float endLocalY = 0f;
        [FormerlySerializedAs("groundGizmoWidth")]
        [SerializeField, Min(0f)] private float connectionGizmoWidth = 100f;

        private readonly List<PendingPlacement> pendingPlacements = new List<PendingPlacement>();
        private readonly List<PendingTileRefresh> pendingTileRefreshes = new List<PendingTileRefresh>();
        private readonly Dictionary<string, Transform> objectIdLookup = new Dictionary<string, Transform>();

        #endregion

        // ------------------------------------ //
        // Bounds And Connection Alignment      //
        // ------------------------------------ //
        #region Bounds And Connection Alignment

        public Bounds GetWorldBounds()
        {
            if (useSectionBounds && sectionBounds.size != Vector3.zero)
            {
                return sectionBounds;
            }

            if (useDataBounds && sectionData != null && sectionData.localBounds.size != Vector3.zero)
            {
                return TransformBounds(transform, sectionData.localBounds);
            }

            return CalculateSceneBounds();
        }

        public float StartLocalY => startLocalY;
        public float EndLocalY => endLocalY;
        public float StartWorldY => transform.TransformPoint(new Vector3(0f, startLocalY, 0f)).y;
        public float EndWorldY => transform.TransformPoint(new Vector3(0f, endLocalY, 0f)).y;

        public void SetConnectionHeights(float startY, float endY)
        {
            startLocalY = startY;
            endLocalY = endY;
        }

        public void AlignStartToWorldY(float worldY)
        {
            float delta = worldY - StartWorldY;
            if (Mathf.Abs(delta) > 0.0001f)
            {
                transform.position += new Vector3(0f, delta, 0f);
            }
        }

        // Keep existing callers of the single ground-height API working.
        public float GroundLevelLocalY => StartLocalY;
        public void AlignGroundToWorldY(float worldY) => AlignStartToWorldY(worldY);

        #endregion

        // ------------------------------------ //
        // Section Baking                       //
        // ------------------------------------ //
        #region Section Baking

        public void BakeToData()
        {
            if (sectionData == null)
            {
                return;
            }

            if (tilemapRoot == null)
            {
                tilemapRoot = GetOrCreateChild("Tilemaps");
            }

            EnsureGridComponent(tilemapRoot);

            if (prefabRoot == null)
            {
                prefabRoot = GetOrCreateChild("Prefabs");
            }

#if UNITY_EDITOR
            EnsureObjectIds(prefabRoot);
#endif

            sectionData.tilemapLayers.Clear();
            sectionData.prefabPlacements.Clear();

            Tilemap[] tilemaps = GetTilemapsForBake();
            foreach (Tilemap tilemap in tilemaps)
            {
                if (tilemap == null)
                {
                    continue;
                }

                tilemap.CompressBounds();

                if (tilemapRoot == null && prefabRoot != null && tilemap.transform.IsChildOf(prefabRoot))
                {
                    continue;
                }

                BoundsInt bounds = tilemap.cellBounds;
                TileBase[] tiles = tilemap.GetTilesBlock(bounds);
                Matrix4x4[] tileTransforms = new Matrix4x4[tiles.Length];
                TileFlags[] tileFlags = new TileFlags[tiles.Length];
                // Keep the same ordering as GetTilesBlock, including empty cells.
                foreach (Vector3Int cell in bounds.allPositionsWithin)
                {
                    int cellIndex = GetTileCellIndex(cell, bounds);
                    tileTransforms[cellIndex] = tilemap.GetTransformMatrix(cell);
                    tileFlags[cellIndex] = tilemap.GetTileFlags(cell);
                }
                TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
                bool hasTilemapCollider = tilemap.GetComponent<TilemapCollider2D>() != null;
                Transform referenceRoot = tilemapRoot != null ? tilemapRoot : transform;

                LevelSectionSO.TilemapLayerData layer = new LevelSectionSO.TilemapLayerData
                {
                    name = tilemap.gameObject.name,
                    origin = bounds.position,
                    size = bounds.size,
                    tiles = tiles,
                    tileTransforms = tileTransforms,
                    tileFlags = tileFlags,
                    localPosition = referenceRoot.InverseTransformPoint(tilemap.transform.position),
                    localEulerAngles = (Quaternion.Inverse(referenceRoot.rotation) * tilemap.transform.rotation).eulerAngles,
                    localScale = GetRelativeScale(tilemap.transform, referenceRoot),
                    color = tilemap.color,
                    tileAnchor = tilemap.tileAnchor,
                    unityLayer = tilemap.gameObject.layer,
                    sortingLayerId = renderer != null ? renderer.sortingLayerID : 0,
                    sortingOrder = renderer != null ? renderer.sortingOrder : 0,
                    hasTilemapCollider = hasTilemapCollider,
                    hasPhysicsSettings = hasTilemapCollider,
                    physics = CaptureTilemapPhysics(tilemap),
                    scripts = CaptureTilemapScripts(tilemap, tilemaps)
                };

                sectionData.tilemapLayers.Add(layer);
            }

            Transform[] prefabChildren = prefabRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < prefabChildren.Length; i++)
            {
                Transform child = prefabChildren[i];
                if (child == prefabRoot || !ShouldBakePrefabTransform(child))
                {
                    continue;
                }

                GameObject prefab = GetSourcePrefab(child.gameObject);
                if (prefab == null)
                {
                    continue;
                }

                Renderer renderer = child.GetComponent<Renderer>();
                LevelSectionSO.PrefabPlacement placement = new LevelSectionSO.PrefabPlacement
                {
                    prefab = prefab,
                    position = child.localPosition,
                    rotation = child.localRotation,
                    scale = child.localScale,
                    unityLayer = child.gameObject.layer,
                    sortingLayerId = renderer != null ? renderer.sortingLayerID : 0,
                    sortingOrder = renderer != null ? renderer.sortingOrder : 0,
                    properties = new List<LevelSectionSO.PrefabProperty>(),
                    objectIds = new List<LevelSectionSO.ObjectIdEntry>()
                };

                CacheObjectIds(child, placement.objectIds);
                AddOverrideProperties(child, prefabRoot, placement.properties);
                sectionData.prefabPlacements.Add(placement);
            }

            sectionBounds = CalculateSceneBounds();
            sectionData.localBounds = ToLocalBounds(sectionBounds);
            sectionData.startLocalY = startLocalY;
            sectionData.endLocalY = endLocalY;
        }

        #endregion

        // ------------------------------------ //
        // Section Loading And Activation       //
        // ------------------------------------ //
        #region Section Loading And Activation

        public void ApplyFromData(bool clearExisting = true)
        {
            if (sectionData == null)
            {
                return;
            }

            SetConnectionHeights(sectionData.startLocalY, sectionData.endLocalY);
            pendingTileRefreshes.Clear();

            if (tilemapRoot == null)
            {
                tilemapRoot = GetOrCreateChild("Tilemaps");
            }

            EnsureGridComponent(tilemapRoot);

            if (prefabRoot == null)
            {
                prefabRoot = GetOrCreateChild("Prefabs");
            }

            if (clearExisting)
            {
                ClearChildren(tilemapRoot);
                ClearChildren(prefabRoot);
            }

            var loadedTilemaps = new List<Tilemap>();
            var tilemapActiveStates = new List<bool>();
            for (int i = 0; i < sectionData.tilemapLayers.Count; i++)
            {
                LevelSectionSO.TilemapLayerData layer = sectionData.tilemapLayers[i];
                Tilemap tilemap = clearExisting
                    ? CreateTilemap(layer.name)
                    : GetOrCreateTilemap(layer.name);
                loadedTilemaps.Add(tilemap);
                tilemapActiveStates.Add(tilemap.gameObject.activeSelf);
                // Configure scripts and their references before Awake/OnEnable.
                if (layer.scripts != null && layer.scripts.Count > 0) tilemap.gameObject.SetActive(false);
                tilemap.transform.localPosition = layer.localPosition;
                tilemap.transform.localEulerAngles = layer.localEulerAngles;
                tilemap.transform.localScale = layer.localScale;
                tilemap.gameObject.layer = layer.unityLayer;
                tilemap.color = layer.color;
                tilemap.tileAnchor = layer.tileAnchor;

                TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
                if (renderer != null)
                {
                    renderer.sortingLayerID = layer.sortingLayerId;
                    renderer.sortingOrder = layer.sortingOrder;
                }

                BoundsInt bounds = new BoundsInt(layer.origin, layer.size);
                tilemap.ClearAllTiles();
                tilemap.SetTilesBlock(bounds, layer.tiles);
                RestoreTileCellState(tilemap, bounds, layer);
                if (Application.isPlaying && !tilemap.gameObject.activeInHierarchy)
                    pendingTileRefreshes.Add(new PendingTileRefresh(tilemap, layer));

                if (layer.hasTilemapCollider)
                {
                    RestoreTilemapPhysics(tilemap, layer.hasPhysicsSettings ? layer.physics : null);
                }
            }

            pendingPlacements.Clear();
            LevelManager levelManager = LevelManager.GetInstance();
            for (int i = 0; i < sectionData.prefabPlacements.Count; i++)
            {
                LevelSectionSO.PrefabPlacement placement = sectionData.prefabPlacements[i];
                if (placement.prefab == null)
                {
                    continue;
                }
                if (levelManager != null && levelManager.ShouldSkipSpawn(this, placement.unityLayer))
                {
                    continue;
                }

                GameObject instance = InstantiatePrefab(placement.prefab, prefabRoot);
                instance.transform.localPosition = placement.position;
                instance.transform.localRotation = placement.rotation;
                instance.transform.localScale = placement.scale;
                instance.gameObject.layer = placement.unityLayer;
                RestoreChildLayersFromPrefab(instance, placement.prefab);
                ApplySortingLayer(instance, placement.sortingLayerId, placement.sortingOrder);
                ApplyObjectIds(instance, placement.objectIds);
                pendingPlacements.Add(new PendingPlacement(instance, placement));
            }

            BuildIdLookup();
            RestoreTilemapScripts(loadedTilemaps);
            for (int i = 0; i < pendingPlacements.Count; i++)
            {
                PendingPlacement pending = pendingPlacements[i];
                ApplyProperties(pending.Instance, pending.Placement.properties);
            }

            for (int i = 0; i < loadedTilemaps.Count; i++)
                if (tilemapActiveStates[i]) loadedTilemaps[i].gameObject.SetActive(true);
            RefreshPendingTileObjects();
            foreach (var tilemap in loadedTilemaps) RefreshTilemapPhysics(tilemap);

            sectionBounds = CalculateSceneBounds();
        }

        public void SetSectionActive(bool active)
        {
            gameObject.SetActive(active);
            if (active) RefreshPendingTileObjects();
        }

        // Also handles direct SetActive calls and tilemap children enabled later.
        private void LateUpdate() => RefreshPendingTileObjects();

        private void RefreshPendingTileObjects()
        {
            for (int i = pendingTileRefreshes.Count - 1; i >= 0; i--)
            {
                var pending = pendingTileRefreshes[i];
                if (pending.Tilemap == null)
                {
                    pendingTileRefreshes.RemoveAt(i);
                    continue;
                }
                if (!pending.Tilemap.gameObject.activeInHierarchy) continue;

                // Unity evaluates inactive RuleTiles but skips their prefab
                // instances. Refresh once after activation to create those objects.
                pending.Tilemap.RefreshAllTiles();
                // Refreshing re-evaluates tile defaults; keep the saved flips/flags.
                RestoreTileCellState(pending.Tilemap,
                    new BoundsInt(pending.Layer.origin, pending.Layer.size), pending.Layer);
                RefreshTilemapPhysics(pending.Tilemap);
                pendingTileRefreshes.RemoveAt(i);
            }
        }

        public bool IsLoaded()
        {
            bool hasTilemaps = tilemapRoot != null && tilemapRoot.childCount > 0;
            bool hasPrefabs = prefabRoot != null && prefabRoot.childCount > 0;
            return hasTilemaps || hasPrefabs;
        }

        public void UnloadSectionContents()
        {
            pendingTileRefreshes.Clear();
            ClearChildren(tilemapRoot);
            ClearChildren(prefabRoot);
        }

        #endregion

        // ------------------------------------ //
        // Bounds Calculation                   //
        // ------------------------------------ //
        #region Bounds Calculation

        private Bounds CalculateSceneBounds()
        {
            bool hasBounds = false;
            Bounds result = new Bounds(transform.position, Vector3.zero);

            Tilemap[] tilemaps = GetTilemapsForBake();
            float largestArea = -1f;
            for (int i = 0; i < tilemaps.Length; i++)
            {
                Tilemap tilemap = tilemaps[i];
                if (tilemap == null)
                {
                    continue;
                }

                if (tilemapRoot == null && prefabRoot != null && tilemap.transform.IsChildOf(prefabRoot))
                {
                    continue;
                }

                tilemap.CompressBounds();
                Bounds localBounds = tilemap.localBounds;
                Bounds world = TransformBounds(tilemap.transform, localBounds);
                float area = world.size.x * world.size.y;
                if (area > largestArea)
                {
                    largestArea = area;
                    result = world;
                    hasBounds = true;
                }
            }

            if (!hasBounds && prefabRoot != null)
            {
                Renderer[] renderers = prefabRoot.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer renderer in renderers)
                {
                    if (!hasBounds)
                    {
                        result = renderer.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        result.Encapsulate(renderer.bounds);
                    }
                }
            }

            if (!hasBounds)
            {
                result = new Bounds(transform.position, Vector3.one);
            }

            return result;
        }

        private Bounds ToLocalBounds(Bounds worldBounds)
        {
            Vector3 localCenter = transform.InverseTransformPoint(worldBounds.center);
            Vector3 localExtents = worldBounds.extents;
            Vector3 axisX = transform.InverseTransformVector(localExtents.x, 0f, 0f);
            Vector3 axisY = transform.InverseTransformVector(0f, localExtents.y, 0f);
            Vector3 axisZ = transform.InverseTransformVector(0f, 0f, localExtents.z);

            localExtents.x = Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x);
            localExtents.y = Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y);
            localExtents.z = Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z);

            return new Bounds(localCenter, localExtents * 2f);
        }

        #endregion

        // ------------------------------------ //
        // Hierarchy And Tilemaps               //
        // ------------------------------------ //
        #region Hierarchy And Tilemaps

        private Transform GetOrCreateChild(string name)
        {
            Transform child = transform.Find(name);
            if (child != null)
            {
                return child;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        public Transform GetOrCreatePrefabRoot()
        {
            if (prefabRoot == null)
            {
                prefabRoot = GetOrCreateChild("Prefabs");
            }

            return prefabRoot;
        }

        private Tilemap GetOrCreateTilemap(string name)
        {
            Transform existing = tilemapRoot.Find(name);
            if (existing != null)
            {
                return existing.GetComponent<Tilemap>();
            }

            GameObject layer = new GameObject(name);
            layer.transform.SetParent(tilemapRoot, false);
            Tilemap tilemap = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>();
            return tilemap;
        }

        private Tilemap CreateTilemap(string name)
        {
            GameObject layer = new GameObject(name);
            layer.transform.SetParent(tilemapRoot, false);
            Tilemap tilemap = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>();
            return tilemap;
        }

        private static int GetTileCellIndex(Vector3Int cell, BoundsInt bounds)
        {
            // Tilemap blocks pack Z first, then X, then Y. BoundsInt's iterator
            // packs X first, so its iteration index differs for multi-Z tilemaps.
            Vector3Int offset = cell - bounds.position;
            return offset.z + bounds.size.z * (offset.x + bounds.size.x * offset.y);
        }

        private static void RestoreTileCellState(Tilemap tilemap, BoundsInt bounds, LevelSectionSO.TilemapLayerData layer)
        {
            // Sections baked before per-cell state was added still use tile defaults.
            if (layer.tileTransforms == null && layer.tileFlags == null) return;

            foreach (Vector3Int cell in bounds.allPositionsWithin)
            {
                int cellIndex = GetTileCellIndex(cell, bounds);
                if (layer.tiles[cellIndex] == null) continue;

                TileFlags flags = layer.tileFlags != null && cellIndex < layer.tileFlags.Length
                    ? layer.tileFlags[cellIndex]
                    : tilemap.GetTileFlags(cell);

                if (layer.tileTransforms != null && cellIndex < layer.tileTransforms.Length)
                {
                    // A Tile asset can lock transforms even when the saved cell was
                    // flipped. Unlock for the write, then restore the authored flags.
                    tilemap.SetTileFlags(cell, flags & ~TileFlags.LockTransform);
                    tilemap.SetTransformMatrix(cell, layer.tileTransforms[cellIndex]);
                }

                tilemap.SetTileFlags(cell, flags);
            }
        }

        private void EnsureCompositeTilemapCollider(Tilemap tilemap)
        {
            if (tilemap == null)
            {
                return;
            }

            TilemapCollider2D tilemapCollider = tilemap.GetComponent<TilemapCollider2D>();
            if (tilemapCollider == null)
            {
                tilemapCollider = tilemap.gameObject.AddComponent<TilemapCollider2D>();
            }

            CompositeCollider2D composite = tilemap.GetComponent<CompositeCollider2D>();
            if (composite == null)
            {
                composite = tilemap.gameObject.AddComponent<CompositeCollider2D>();
            }

            Rigidbody2D body = tilemap.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = tilemap.gameObject.AddComponent<Rigidbody2D>();
            }

            body.bodyType = RigidbodyType2D.Static;
            body.simulated = true;
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
        }

        private Tilemap[] GetTilemapsForBake()
        {
            HashSet<Tilemap> results = new HashSet<Tilemap>();

            if (tilemapRoot != null)
            {
                Tilemap[] rooted = tilemapRoot.GetComponentsInChildren<Tilemap>(true);
                for (int i = 0; i < rooted.Length; i++)
                {
                    results.Add(rooted[i]);
                }
            }

            Tilemap[] all = GetComponentsInChildren<Tilemap>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Tilemap tilemap = all[i];
                if (tilemap == null)
                {
                    continue;
                }

                if (prefabRoot != null && tilemap.transform.IsChildOf(prefabRoot))
                {
                    continue;
                }

                results.Add(tilemap);
            }

            Tilemap[] array = new Tilemap[results.Count];
            results.CopyTo(array);
            return array;
        }

        private Vector3 GetRelativeScale(Transform target, Transform referenceRoot)
        {
            if (referenceRoot == null)
            {
                return target.localScale;
            }

            Vector3 rootScale = referenceRoot.lossyScale;
            Vector3 worldScale = target.lossyScale;
            return new Vector3(
                SafeDiv(worldScale.x, rootScale.x),
                SafeDiv(worldScale.y, rootScale.y),
                SafeDiv(worldScale.z, rootScale.z));
        }

        private float SafeDiv(float numerator, float denominator)
        {
            return Mathf.Abs(denominator) < 0.0001f ? 0f : numerator / denominator;
        }

        private bool ShouldBakePrefabTransform(Transform transform)
        {
            if (transform == null)
            {
                return false;
            }

#if UNITY_EDITOR
            if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(transform.gameObject))
            {
                GameObject root = UnityEditor.PrefabUtility.GetNearestPrefabInstanceRoot(transform.gameObject);
                if (root != transform.gameObject)
                {
                    return false;
                }
            }
#endif

            return true;
        }

        private void EnsureGridComponent(Transform root)
        {
            if (root == null)
            {
                return;
            }

            if (root.GetComponent<UnityEngine.Grid>() == null)
            {
                root.gameObject.AddComponent<UnityEngine.Grid>();
            }
        }

        #endregion

        // ------------------------------------ //
        // Transforms And Object Lifetime       //
        // ------------------------------------ //
        #region Transforms And Object Lifetime

        private Bounds TransformBounds(Transform target, Bounds localBounds)
        {
            Vector3 center = target.TransformPoint(localBounds.center);
            Vector3 extents = localBounds.extents;
            Vector3 axisX = target.TransformVector(extents.x, 0f, 0f);
            Vector3 axisY = target.TransformVector(0f, extents.y, 0f);
            Vector3 axisZ = target.TransformVector(0f, 0f, extents.z);

            extents.x = Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x);
            extents.y = Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y);
            extents.z = Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z);

            return new Bounds(center, extents * 2f);
        }

        private void ClearChildren(Transform root)
        {
            if (root == null)
            {
                return;
            }

            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i);
                // Destroy is deferred during play. Remove old content immediately so a
                // same-frame unload/rebuild cannot see it or briefly reactivate its physics.
                child.gameObject.SetActive(false);
                child.SetParent(null, true);
                DestroyUnityObject(child.gameObject);
            }
        }

        private void DestroyUnityObject(Object obj)
        {
            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        private GameObject InstantiatePrefab(GameObject prefab, Transform parent)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                return (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
            }
#endif
            return Instantiate(prefab, parent);
        }

        private void ApplySortingLayer(GameObject instance, int sortingLayerId, int sortingOrder)
        {
            Renderer renderer = instance.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = sortingOrder;
        }

        #endregion

        // ------------------------------------ //
        // Unity Event Restoration              //
        // ------------------------------------ //
        #region Unity Event Restoration

        private void ApplyUnityEventOverrides(GameObject instance, Transform sectionPrefabRoot, LevelSectionSO.PrefabProperty property)
        {
            if (instance == null || property == null || property.unityEventCalls == null || property.unityEventCalls.Count == 0)
            {
                return;
            }

            Object targetObject = FindTargetObject(instance, property);
            if (targetObject == null)
            {
                return;
            }

            string eventPath = !string.IsNullOrEmpty(property.propertyPath) ? property.propertyPath : property.name;
            if (!TryGetValueByPath(targetObject, eventPath, out object eventValue))
            {
                return;
            }

            UnityEventBase unityEvent = eventValue as UnityEventBase;
            if (unityEvent == null)
            {
                return;
            }

            ClearPersistentCalls(unityEvent);
            AddPersistentCalls(instance, sectionPrefabRoot, unityEvent, property.unityEventCalls);
        }

        private Object ResolveObjectReference(GameObject instance, Transform sectionPrefabRoot, LevelSectionSO.PrefabProperty property)
        {
            if (instance == null || property == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(property.objectId))
            {
                Object resolved = ResolveObjectById(property.objectId, property.objectComponentTypeName, property.objectComponentIndex);
                if (resolved != null)
                {
                    return resolved;
                }
            }

            if (!string.IsNullOrEmpty(property.objectPath) || !string.IsNullOrEmpty(property.objectComponentTypeName))
            {
                Transform baseRoot = property.objectPathIsSectionRoot ? sectionPrefabRoot : instance.transform;
                Transform targetTransform = string.IsNullOrEmpty(property.objectPath)
                    ? baseRoot
                    : (baseRoot != null ? baseRoot.Find(property.objectPath) : null);
                if (targetTransform == null)
                {
                    return property.objectValue;
                }

                if (string.IsNullOrEmpty(property.objectComponentTypeName))
                {
                    return targetTransform.gameObject;
                }

                System.Type targetType = System.Type.GetType(property.objectComponentTypeName);
                if (targetType == typeof(GameObject))
                {
                    return targetTransform.gameObject;
                }

                if (targetType == typeof(Transform))
                {
                    return targetTransform;
                }

                if (targetType != null && typeof(Component).IsAssignableFrom(targetType))
                {
                    return targetTransform.GetComponent(targetType);
                }

                return targetTransform.gameObject;
            }

            return property.objectValue;
        }

        private void ClearPersistentCalls(UnityEventBase unityEvent)
        {
            if (unityEvent == null)
            {
                return;
            }

            var flags = System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic;

            System.Type baseType = typeof(UnityEventBase);
            var field = baseType.GetField("m_PersistentCalls", flags);
            if (field == null)
            {
                return;
            }

            object callGroup = field.GetValue(unityEvent);
            if (callGroup == null)
            {
                return;
            }

            var callsField = callGroup.GetType().GetField("m_Calls", flags);
            if (callsField == null)
            {
                return;
            }

            System.Type persistentCallType = baseType.Assembly.GetType("UnityEngine.Events.PersistentCall");
            if (persistentCallType == null)
            {
                return;
            }

            System.Type listType = typeof(List<>).MakeGenericType(persistentCallType);
            object emptyList = Activator.CreateInstance(listType);
            callsField.SetValue(callGroup, emptyList);

            var dirtyMethod = baseType.GetMethod("DirtyPersistentCalls", flags);
            if (dirtyMethod != null)
            {
                dirtyMethod.Invoke(unityEvent, null);
            }
        }

        private void AddPersistentCalls(GameObject instance, Transform sectionPrefabRoot, UnityEventBase unityEvent, List<LevelSectionSO.UnityEventCall> calls)
        {
            if (instance == null || unityEvent == null || calls == null || calls.Count == 0)
            {
                return;
            }

            var flags = System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic;

            System.Type baseType = typeof(UnityEventBase);
            var callGroupField = baseType.GetField("m_PersistentCalls", flags);
            if (callGroupField == null)
            {
                return;
            }

            object callGroup = callGroupField.GetValue(unityEvent);
            if (callGroup == null)
            {
                return;
            }

            System.Type persistentCallType = baseType.Assembly.GetType("UnityEngine.Events.PersistentCall");
            System.Type argumentCacheType = baseType.Assembly.GetType("UnityEngine.Events.ArgumentCache");
            if (persistentCallType == null || argumentCacheType == null)
            {
                return;
            }

            System.Type listType = typeof(List<>).MakeGenericType(persistentCallType);
            System.Collections.IList list = (System.Collections.IList)Activator.CreateInstance(listType);

            for (int i = 0; i < calls.Count; i++)
            {
                LevelSectionSO.UnityEventCall call = calls[i];
                if (call == null || string.IsNullOrEmpty(call.methodName))
                {
                    continue;
                }

                Object target = ResolveUnityEventTarget(instance, sectionPrefabRoot, call);
                if (target == null)
                {
                    continue;
                }

                Object objectArg = ResolveUnityEventObjectArgument(instance, sectionPrefabRoot, call);

                object persistentCall = Activator.CreateInstance(persistentCallType, true);
                object argumentCache = Activator.CreateInstance(argumentCacheType, true);

                SetMemberValue(argumentCache, argumentCacheType.GetField("m_ObjectArgument", flags), objectArg);
                SetMemberValue(argumentCache, argumentCacheType.GetField("m_ObjectArgumentAssemblyTypeName", flags), call.objectArgTypeName);
                SetMemberValue(argumentCache, argumentCacheType.GetField("m_IntArgument", flags), call.intArg);
                SetMemberValue(argumentCache, argumentCacheType.GetField("m_FloatArgument", flags), call.floatArg);
                SetMemberValue(argumentCache, argumentCacheType.GetField("m_StringArgument", flags), call.stringArg);
                SetMemberValue(argumentCache, argumentCacheType.GetField("m_BoolArgument", flags), call.boolArg);

                SetMemberValue(persistentCall, persistentCallType.GetField("m_Target", flags), target);
                SetMemberValue(persistentCall, persistentCallType.GetField("m_MethodName", flags), call.methodName);
                SetMemberValue(persistentCall, persistentCallType.GetField("m_Arguments", flags), argumentCache);

                var modeField = persistentCallType.GetField("m_Mode", flags);
                if (modeField != null)
                {
                    object modeValue = Enum.ToObject(modeField.FieldType, call.mode);
                    modeField.SetValue(persistentCall, modeValue);
                }

                var stateField = persistentCallType.GetField("m_CallState", flags);
                if (stateField != null)
                {
                    object stateValue = Enum.ToObject(stateField.FieldType, call.callState);
                    stateField.SetValue(persistentCall, stateValue);
                }

                list.Add(persistentCall);
            }

            var callsField = callGroup.GetType().GetField("m_Calls", flags);
            if (callsField != null)
            {
                callsField.SetValue(callGroup, list);
            }

            var dirtyMethod = baseType.GetMethod("DirtyPersistentCalls", flags);
            if (dirtyMethod != null)
            {
                dirtyMethod.Invoke(unityEvent, null);
            }
        }

        private Object ResolveUnityEventTarget(GameObject instance, Transform sectionPrefabRoot, LevelSectionSO.UnityEventCall call)
        {
            if (instance == null || call == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(call.targetObjectId))
            {
                Object resolved = ResolveObjectById(call.targetObjectId, call.targetComponentTypeName, call.targetComponentIndex);
                if (resolved != null)
                {
                    return resolved;
                }
            }

            if (call.targetPath != null || !string.IsNullOrEmpty(call.targetComponentTypeName))
            {
                Transform baseRoot = call.targetPathIsSectionRoot ? sectionPrefabRoot : instance.transform;
                Transform targetTransform = string.IsNullOrEmpty(call.targetPath)
                    ? baseRoot
                    : (baseRoot != null ? baseRoot.Find(call.targetPath) : null);
                if (targetTransform == null)
                {
                    return null;
                }

                if (string.IsNullOrEmpty(call.targetComponentTypeName))
                {
                    return targetTransform.gameObject;
                }

                System.Type targetType = System.Type.GetType(call.targetComponentTypeName);
                if (targetType == typeof(GameObject))
                {
                    return targetTransform.gameObject;
                }

                if (targetType == typeof(Transform))
                {
                    return targetTransform;
                }

                if (targetType != null && typeof(Component).IsAssignableFrom(targetType))
                {
                    return targetTransform.GetComponent(targetType);
                }
            }

            return call.targetObject;
        }

        private Object ResolveUnityEventObjectArgument(GameObject instance, Transform sectionPrefabRoot, LevelSectionSO.UnityEventCall call)
        {
            if (instance == null || call == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(call.objectArgObjectId))
            {
                Object resolved = ResolveObjectById(call.objectArgObjectId, call.objectArgComponentTypeName, call.objectArgComponentIndex);
                if (resolved != null)
                {
                    return resolved;
                }
            }

            if (call.objectArgPath != null || !string.IsNullOrEmpty(call.objectArgComponentTypeName))
            {
                Transform baseRoot = call.objectArgPathIsSectionRoot ? sectionPrefabRoot : instance.transform;
                Transform targetTransform = string.IsNullOrEmpty(call.objectArgPath)
                    ? baseRoot
                    : (baseRoot != null ? baseRoot.Find(call.objectArgPath) : null);
                if (targetTransform == null)
                {
                    return null;
                }

                if (string.IsNullOrEmpty(call.objectArgComponentTypeName))
                {
                    return targetTransform.gameObject;
                }

                System.Type targetType = System.Type.GetType(call.objectArgComponentTypeName);
                if (targetType == typeof(GameObject))
                {
                    return targetTransform.gameObject;
                }

                if (targetType == typeof(Transform))
                {
                    return targetTransform;
                }

                if (targetType != null && typeof(Component).IsAssignableFrom(targetType))
                {
                    return targetTransform.GetComponent(targetType);
                }
            }

            return call.objectArg;
        }

        #endregion

        // ------------------------------------ //
        // Prefab Property Restoration          //
        // ------------------------------------ //
        #region Prefab Property Restoration

        private void RestoreChildLayersFromPrefab(GameObject instance, GameObject prefab)
        {
#if UNITY_EDITOR
            if (instance == null || prefab == null)
            {
                return;
            }

            Transform[] instanceChildren = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < instanceChildren.Length; i++)
            {
                Transform child = instanceChildren[i];
                if (child == null || child == instance.transform)
                {
                    continue;
                }

                GameObject source = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                if (source != null)
                {
                    child.gameObject.layer = source.layer;
                }
            }
#endif
        }

        private void ApplyProperties(GameObject instance, List<LevelSectionSO.PrefabProperty> properties)
        {
            if (properties == null || properties.Count == 0)
            {
                return;
            }

            for (int i = 0; i < properties.Count; i++)
            {
                LevelSectionSO.PrefabProperty property = properties[i];
                if (property == null || (string.IsNullOrEmpty(property.name) && string.IsNullOrEmpty(property.propertyPath)))
                {
                    continue;
                }

                if (property.unityEventCalls != null && property.unityEventCalls.Count > 0)
                {
                    ApplyUnityEventOverrides(instance, prefabRoot, property);
                    continue;
                }

                if (property.type == LevelSectionSO.PrefabPropertyType.UnityEvent)
                {
                    continue;
                }

                object value = GetPropertyValue(property);
                if (property.type == LevelSectionSO.PrefabPropertyType.Object)
                {
                    value = ResolveObjectReference(instance, prefabRoot, property);
                }

                Object target = FindTargetObject(instance, property);
                if (target == null)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(property.propertyPath))
                {
                    TrySetMemberByPath(target, property.propertyPath, value);
                }
                else
                {
                    TrySetMember(target, property.name, value);
                }
            }
        }

        #endregion

        // ------------------------------------ //
        // Object Lookup                        //
        // ------------------------------------ //
        #region Object Lookup

        private void BuildIdLookup()
        {
            objectIdLookup.Clear();
            if (prefabRoot == null)
            {
                return;
            }

            LevelSectionObjectId[] ids = prefabRoot.GetComponentsInChildren<LevelSectionObjectId>(true);
            for (int i = 0; i < ids.Length; i++)
            {
                LevelSectionObjectId id = ids[i];
                if (id == null || string.IsNullOrEmpty(id.Id))
                {
                    continue;
                }

                objectIdLookup[id.Id] = id.transform;
            }
        }

        private Object ResolveObjectById(string objectId, string componentTypeName, int componentIndex)
        {
            if (string.IsNullOrEmpty(objectId))
            {
                return null;
            }

            if (!objectIdLookup.TryGetValue(objectId, out Transform transform) || transform == null)
            {
                return null;
            }

            if (string.IsNullOrEmpty(componentTypeName))
            {
                return transform.gameObject;
            }

            System.Type targetType = System.Type.GetType(componentTypeName);
            if (targetType == typeof(GameObject))
            {
                return transform.gameObject;
            }

            if (targetType == typeof(Transform))
            {
                return transform;
            }

            if (targetType != null && typeof(Component).IsAssignableFrom(targetType))
            {
                Component[] components = transform.GetComponents(targetType);
                if (components.Length == 0)
                {
                    return null;
                }

                int index = componentIndex < 0 ? 0 : componentIndex;
                if (index >= components.Length)
                {
                    index = components.Length - 1;
                }

                return components[index];
            }

            return null;
        }

        #endregion

        // ------------------------------------ //
        // Property Values And Assignment       //
        // ------------------------------------ //
        #region Property Values And Assignment

        private object GetPropertyValue(LevelSectionSO.PrefabProperty property)
        {
            switch (property.type)
            {
                case LevelSectionSO.PrefabPropertyType.Float:
                    return property.floatValue;
                case LevelSectionSO.PrefabPropertyType.Bool:
                    return property.boolValue;
                case LevelSectionSO.PrefabPropertyType.String:
                    return property.stringValue;
                case LevelSectionSO.PrefabPropertyType.Object:
                    return property.objectValue;
                case LevelSectionSO.PrefabPropertyType.Vector2:
                    return property.vector2Value;
                case LevelSectionSO.PrefabPropertyType.Vector3:
                    return property.vector3Value;
                case LevelSectionSO.PrefabPropertyType.Vector4:
                    return property.vector4Value;
                case LevelSectionSO.PrefabPropertyType.Color:
                    return property.colorValue;
                case LevelSectionSO.PrefabPropertyType.Quaternion:
                    return property.quaternionValue;
                case LevelSectionSO.PrefabPropertyType.Vector2Int:
                    return property.vector2IntValue;
                case LevelSectionSO.PrefabPropertyType.Vector3Int:
                    return property.vector3IntValue;
                case LevelSectionSO.PrefabPropertyType.Rect:
                    return property.rectValue;
                case LevelSectionSO.PrefabPropertyType.RectInt:
                    return property.rectIntValue;
                case LevelSectionSO.PrefabPropertyType.Bounds:
                    return property.boundsValue;
                case LevelSectionSO.PrefabPropertyType.BoundsInt:
                    return property.boundsIntValue;
                case LevelSectionSO.PrefabPropertyType.AnimationCurve:
                    return property.animationCurveValue;
                case LevelSectionSO.PrefabPropertyType.Gradient:
                    return property.gradientValue;
                case LevelSectionSO.PrefabPropertyType.Enum:
                    return ResolveEnumValue(property);
                case LevelSectionSO.PrefabPropertyType.UnityEvent:
                    return null;
                default:
                    return property.intValue;
            }
        }

        private bool TrySetMember(object target, string memberName, object value)
        {
            var flags = System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic;

            if (target == null)
            {
                return false;
            }

            var type = target.GetType();
            var field = type.GetField(memberName, flags);
            if (field != null && CanAssignValue(field.FieldType, value))
            {
                field.SetValue(target, CoerceValue(field.FieldType, value));
                return true;
            }

            var property = type.GetProperty(memberName, flags);
            if (property != null && property.CanWrite && CanAssignValue(property.PropertyType, value))
            {
                property.SetValue(target, CoerceValue(property.PropertyType, value), null);
                return true;
            }

            if (memberName.StartsWith("m_"))
            {
                string trimmed = memberName.Substring(2);
                field = type.GetField(trimmed, flags);
                if (field != null && CanAssignValue(field.FieldType, value))
                {
                    field.SetValue(target, CoerceValue(field.FieldType, value));
                    return true;
                }

                var ignoreFlags = flags | System.Reflection.BindingFlags.IgnoreCase;
                property = type.GetProperty(trimmed, ignoreFlags);
                if (property != null && property.CanWrite && CanAssignValue(property.PropertyType, value))
                {
                    property.SetValue(target, CoerceValue(property.PropertyType, value), null);
                    return true;
                }

                if (trimmed.Length > 0)
                {
                    string lower = char.ToLowerInvariant(trimmed[0]) + trimmed.Substring(1);
                    property = type.GetProperty(lower, ignoreFlags);
                    if (property != null && property.CanWrite && CanAssignValue(property.PropertyType, value))
                    {
                        property.SetValue(target, CoerceValue(property.PropertyType, value), null);
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CanAssignValue(System.Type targetType, object value)
        {
            if (value == null)
            {
                return !targetType.IsValueType;
            }

            if (targetType.IsEnum && value is int)
            {
                return true;
            }

            if (targetType == typeof(LayerMask) && value is int)
            {
                return true;
            }

            return targetType.IsAssignableFrom(value.GetType());
        }

        private object CoerceValue(System.Type targetType, object value)
        {
            if (value == null)
            {
                return null;
            }

            if (targetType.IsEnum && value is int intValue)
            {
                return System.Enum.ToObject(targetType, intValue);
            }

            if (targetType == typeof(LayerMask) && value is int maskValue)
            {
                LayerMask mask = maskValue;
                return mask;
            }

            return value;
        }

        #endregion

        // ------------------------------------ //
        // Property Paths                       //
        // ------------------------------------ //
        #region Property Paths

        private struct PropertyPathToken
        {
            public string Name;
            public int Index;
            public bool IsIndex;
        }

        private bool TrySetMemberByPath(object target, string propertyPath, object value)
        {
            if (target == null || string.IsNullOrEmpty(propertyPath))
            {
                return false;
            }

            List<PropertyPathToken> tokens = ParsePropertyPath(propertyPath);
            if (tokens.Count == 0)
            {
                return false;
            }

            return TrySetValueByPath(target, tokens, 0, value);
        }

        private List<PropertyPathToken> ParsePropertyPath(string propertyPath)
        {
            List<PropertyPathToken> tokens = new List<PropertyPathToken>();
            if (string.IsNullOrEmpty(propertyPath))
            {
                return tokens;
            }

            string[] parts = propertyPath.Split('.');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part == "Array")
                {
                    continue;
                }

                if (part.StartsWith("data[") && part.EndsWith("]"))
                {
                    string number = part.Substring(5, part.Length - 6);
                    if (int.TryParse(number, out int index))
                    {
                        tokens.Add(new PropertyPathToken
                        {
                            IsIndex = true,
                            Index = index
                        });
                    }

                    continue;
                }

                tokens.Add(new PropertyPathToken
                {
                    Name = part,
                    IsIndex = false
                });
            }

            return tokens;
        }

        private bool TrySetValueByPath(object root, List<PropertyPathToken> tokens, int index, object value)
        {
            if (root == null || tokens == null || index >= tokens.Count)
            {
                return false;
            }

            PropertyPathToken token = tokens[index];
            bool isLeaf = index == tokens.Count - 1;

            if (token.IsIndex)
            {
                if (isLeaf)
                {
                    return TrySetIndexedValue(root, token.Index, value);
                }

                if (!TryGetIndexedValue(root, token.Index, out object child))
                {
                    return false;
                }

                if (child != null && child.GetType().IsValueType)
                {
                    object boxed = child;
                    if (!TrySetValueByPath(boxed, tokens, index + 1, value))
                    {
                        return false;
                    }

                    return TrySetIndexedValue(root, token.Index, boxed);
                }

                return TrySetValueByPath(child, tokens, index + 1, value);
            }

            if (!TryGetMemberValue(root, token.Name, out object memberValue, out System.Type memberType, out System.Reflection.MemberInfo member))
            {
                return false;
            }

            if (!isLeaf && index + 1 < tokens.Count && !tokens[index + 1].IsIndex &&
                tokens[index + 1].Name == "size" && index + 1 == tokens.Count - 1)
            {
                if (!(value is int sizeValue))
                {
                    return false;
                }

                return TryResizeCollection(root, member, memberType, memberValue, sizeValue);
            }

            if (memberValue == null)
            {
                object created = CreateDefaultValue(memberType);
                if (created != null)
                {
                    memberValue = created;
                    SetMemberValue(root, member, created);
                }
            }

            if (!isLeaf && index + 1 < tokens.Count && tokens[index + 1].IsIndex)
            {
                if (!EnsureCollectionSize(memberType, memberValue, tokens[index + 1].Index, out object resized))
                {
                    return false;
                }

                if (!ReferenceEquals(resized, memberValue))
                {
                    memberValue = resized;
                    SetMemberValue(root, member, resized);
                }
            }

            if (isLeaf)
            {
                return TrySetMember(root, token.Name, value);
            }

            if (memberValue == null)
            {
                return false;
            }

            if (memberType.IsValueType)
            {
                object boxed = memberValue;
                if (!TrySetValueByPath(boxed, tokens, index + 1, value))
                {
                    return false;
                }

                SetMemberValue(root, member, boxed);
                return true;
            }

            return TrySetValueByPath(memberValue, tokens, index + 1, value);
        }

        private bool TryGetMemberValue(object target, string memberName, out object value, out System.Type memberType, out System.Reflection.MemberInfo member)
        {
            value = null;
            memberType = null;
            member = null;
            if (target == null || string.IsNullOrEmpty(memberName))
            {
                return false;
            }

            var flags = System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic;

            System.Type type = target.GetType();
            var field = type.GetField(memberName, flags);
            if (field != null)
            {
                member = field;
                memberType = field.FieldType;
                value = field.GetValue(target);
                return true;
            }

            var property = type.GetProperty(memberName, flags);
            if (property != null && property.CanRead)
            {
                member = property;
                memberType = property.PropertyType;
                value = property.GetValue(target, null);
                return true;
            }

            if (memberName.StartsWith("m_"))
            {
                string trimmed = memberName.Substring(2);
                field = type.GetField(trimmed, flags);
                if (field != null)
                {
                    member = field;
                    memberType = field.FieldType;
                    value = field.GetValue(target);
                    return true;
                }

                var ignoreFlags = flags | System.Reflection.BindingFlags.IgnoreCase;
                property = type.GetProperty(trimmed, ignoreFlags);
                if (property != null && property.CanRead)
                {
                    member = property;
                    memberType = property.PropertyType;
                    value = property.GetValue(target, null);
                    return true;
                }

                if (trimmed.Length > 0)
                {
                    string lower = char.ToLowerInvariant(trimmed[0]) + trimmed.Substring(1);
                    property = type.GetProperty(lower, ignoreFlags);
                    if (property != null && property.CanRead)
                    {
                        member = property;
                        memberType = property.PropertyType;
                        value = property.GetValue(target, null);
                        return true;
                    }
                }
            }

            return false;
        }

        private bool TryGetValueByPath(object target, string propertyPath, out object value)
        {
            value = null;
            if (target == null || string.IsNullOrEmpty(propertyPath))
            {
                return false;
            }

            List<PropertyPathToken> tokens = ParsePropertyPath(propertyPath);
            if (tokens.Count == 0)
            {
                return false;
            }

            object current = target;
            for (int i = 0; i < tokens.Count; i++)
            {
                if (current == null)
                {
                    return false;
                }

                PropertyPathToken token = tokens[i];
                if (token.IsIndex)
                {
                    if (!TryGetIndexedValue(current, token.Index, out object indexed))
                    {
                        return false;
                    }

                    current = indexed;
                    continue;
                }

                if (!TryGetMemberValue(current, token.Name, out object memberValue, out _, out _))
                {
                    return false;
                }

                current = memberValue;
            }

            value = current;
            return true;
        }

        private void SetMemberValue(object target, System.Reflection.MemberInfo member, object value)
        {
            if (member is System.Reflection.FieldInfo field)
            {
                field.SetValue(target, CoerceValue(field.FieldType, value));
            }
            else if (member is System.Reflection.PropertyInfo property && property.CanWrite)
            {
                property.SetValue(target, CoerceValue(property.PropertyType, value), null);
            }
        }

        #endregion

        // ------------------------------------ //
        // Collection Handling                  //
        // ------------------------------------ //
        #region Collection Handling

        private bool EnsureCollectionSize(System.Type collectionType, object collection, int index, out object resized)
        {
            resized = collection;
            if (collectionType == null)
            {
                return false;
            }

            if (collectionType.IsArray)
            {
                System.Type elementType = collectionType.GetElementType();
                Array array = collection as Array;
                int length = array != null ? array.Length : 0;
                if (length <= index)
                {
                    Array newArray = Array.CreateInstance(elementType, index + 1);
                    if (array != null && length > 0)
                    {
                        Array.Copy(array, newArray, length);
                    }

                    resized = newArray;
                }

                return true;
            }

            if (typeof(System.Collections.IList).IsAssignableFrom(collectionType))
            {
                System.Collections.IList list = collection as System.Collections.IList;
                if (list == null)
                {
                    if (collectionType.IsInterface || collectionType.IsAbstract)
                    {
                        return false;
                    }

                    list = (System.Collections.IList)System.Activator.CreateInstance(collectionType);
                    resized = list;
                }

                System.Type elementType = GetListElementType(collectionType, list);
                while (list.Count <= index)
                {
                    list.Add(CreateDefaultValue(elementType));
                }

                return true;
            }

            return false;
        }

        private bool TryResizeCollection(object parent, System.Reflection.MemberInfo member, System.Type collectionType, object collection, int newSize)
        {
            if (collectionType == null)
            {
                return false;
            }

            if (collectionType.IsArray)
            {
                System.Type elementType = collectionType.GetElementType();
                Array array = collection as Array;
                int length = array != null ? array.Length : 0;
                Array newArray = Array.CreateInstance(elementType, Mathf.Max(0, newSize));
                if (array != null && length > 0)
                {
                    Array.Copy(array, newArray, Mathf.Min(length, newSize));
                }

                SetMemberValue(parent, member, newArray);
                return true;
            }

            if (typeof(System.Collections.IList).IsAssignableFrom(collectionType))
            {
                System.Collections.IList list = collection as System.Collections.IList;
                if (list == null)
                {
                    if (collectionType.IsInterface || collectionType.IsAbstract)
                    {
                        return false;
                    }

                    list = (System.Collections.IList)System.Activator.CreateInstance(collectionType);
                    SetMemberValue(parent, member, list);
                }

                System.Type elementType = GetListElementType(collectionType, list);
                while (list.Count < newSize)
                {
                    list.Add(CreateDefaultValue(elementType));
                }

                while (list.Count > newSize)
                {
                    list.RemoveAt(list.Count - 1);
                }

                return true;
            }

            return false;
        }

        private bool TryGetIndexedValue(object collection, int index, out object value)
        {
            value = null;
            if (collection is Array array)
            {
                if (index < 0 || index >= array.Length)
                {
                    return false;
                }

                value = array.GetValue(index);
                return true;
            }

            if (collection is System.Collections.IList list)
            {
                if (index < 0 || index >= list.Count)
                {
                    return false;
                }

                value = list[index];
                return true;
            }

            return false;
        }

        private bool TrySetIndexedValue(object collection, int index, object value)
        {
            if (collection is Array array)
            {
                if (index < 0 || index >= array.Length)
                {
                    return false;
                }

                System.Type elementType = array.GetType().GetElementType();
                array.SetValue(CoerceValue(elementType, value), index);
                return true;
            }

            if (collection is System.Collections.IList list)
            {
                if (index < 0 || index >= list.Count)
                {
                    return false;
                }

                System.Type elementType = GetListElementType(list.GetType(), list);
                list[index] = CoerceValue(elementType, value);
                return true;
            }

            return false;
        }

        private System.Type GetListElementType(System.Type listType, System.Collections.IList list)
        {
            if (listType != null && listType.IsGenericType)
            {
                System.Type[] args = listType.GetGenericArguments();
                if (args.Length == 1)
                {
                    return args[0];
                }
            }

            if (list != null)
            {
                System.Type instanceType = list.GetType();
                if (instanceType.IsGenericType)
                {
                    System.Type[] args = instanceType.GetGenericArguments();
                    if (args.Length == 1)
                    {
                        return args[0];
                    }
                }
            }

            return typeof(object);
        }

        private object CreateDefaultValue(System.Type type)
        {
            if (type == null)
            {
                return null;
            }

            if (type.IsValueType)
            {
                return System.Activator.CreateInstance(type);
            }

            if (type == typeof(string))
            {
                return string.Empty;
            }

            if (type.IsAbstract)
            {
                return null;
            }

            try
            {
                return System.Activator.CreateInstance(type);
            }
            catch
            {
                return null;
            }
        }

        #endregion

        // ------------------------------------ //
        // Enum And Component Resolution        //
        // ------------------------------------ //
        #region Enum And Component Resolution

        private object ResolveEnumValue(LevelSectionSO.PrefabProperty property)
        {
            if (string.IsNullOrEmpty(property.enumTypeName))
            {
                return property.enumIntValue;
            }

            System.Type enumType = System.Type.GetType(property.enumTypeName);
            if (enumType == null || !enumType.IsEnum)
            {
                return property.enumIntValue;
            }

            return System.Enum.ToObject(enumType, property.enumIntValue);
        }

        private Object FindTargetObject(GameObject instance, LevelSectionSO.PrefabProperty property)
        {
            System.Type targetType = null;
            if (!string.IsNullOrEmpty(property.componentTypeName))
            {
                targetType = System.Type.GetType(property.componentTypeName);
            }

            Transform targetTransform = instance.transform;
            if (!string.IsNullOrEmpty(property.componentPath))
            {
                targetTransform = instance.transform.Find(property.componentPath);
                if (targetTransform == null)
                {
                    return null;
                }
            }

            if (targetType == typeof(GameObject))
            {
                return targetTransform != null ? targetTransform.gameObject : instance;
            }

            if (targetType == typeof(Transform))
            {
                return targetTransform != null ? targetTransform : instance.transform;
            }

            if (targetTransform != null && targetType != null && typeof(Component).IsAssignableFrom(targetType))
            {
                return targetTransform.GetComponent(targetType);
            }

            if (targetTransform != null)
            {
                Component[] comps = targetTransform.GetComponents<Component>();
                return FindComponentByName(comps, property.componentTypeName);
            }

            Component[] components = instance.GetComponentsInChildren<Component>(true);
            return FindComponentByName(components, property.componentTypeName);
        }

        private Component FindComponentByName(Component[] components, string typeName)
        {
            if (components == null || string.IsNullOrEmpty(typeName))
            {
                return null;
            }

            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null)
                {
                    continue;
                }

                var type = component.GetType();
                if (type.FullName == typeName || type.Name == typeName)
                {
                    return component;
                }
            }

            return null;
        }

        #endregion

        // ------------------------------------ //
        // Bounds Refresh And Prefab Sources    //
        // ------------------------------------ //
        #region Bounds Refresh And Prefab Sources

        public void RecalculateBounds()
        {
            sectionBounds = CalculateSceneBounds();
        }

        public Bounds GetLocalBounds()
        {
            if (IsLoaded())
            {
                return ToLocalBounds(CalculateSceneBounds());
            }

            if (sectionData != null && sectionData.localBounds.size != Vector3.zero)
            {
                return sectionData.localBounds;
            }

            return ToLocalBounds(CalculateSceneBounds());
        }

        private GameObject GetSourcePrefab(GameObject instance)
        {
#if UNITY_EDITOR
            return UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(instance);
#else
            return instance;
#endif
        }

        #endregion

        // ------------------------------------ //
        // Editor Property Capture              //
        // ------------------------------------ //
        #region Editor Property Capture

#if UNITY_EDITOR
        private bool TryCreatePropertyFromSerializedProperty(
            SerializedProperty prop,
            string componentPath,
            string componentTypeName,
            Transform instanceRoot,
            Transform sectionPrefabRoot,
            out LevelSectionSO.PrefabProperty property)
        {
            property = null;
            if (prop == null)
            {
                return false;
            }

            property = new LevelSectionSO.PrefabProperty
            {
                name = prop.name,
                componentTypeName = componentTypeName,
                componentPath = componentPath,
                propertyPath = prop.propertyPath
            };

            switch (prop.propertyType)
            {
                case SerializedPropertyType.Integer:
                    property.type = LevelSectionSO.PrefabPropertyType.Int;
                    property.intValue = prop.intValue;
                    return true;
                case SerializedPropertyType.Boolean:
                    property.type = LevelSectionSO.PrefabPropertyType.Bool;
                    property.boolValue = prop.boolValue;
                    return true;
                case SerializedPropertyType.Float:
                    property.type = LevelSectionSO.PrefabPropertyType.Float;
                    property.floatValue = prop.floatValue;
                    return true;
                case SerializedPropertyType.String:
                    property.type = LevelSectionSO.PrefabPropertyType.String;
                    property.stringValue = prop.stringValue;
                    return true;
                case SerializedPropertyType.Color:
                    property.type = LevelSectionSO.PrefabPropertyType.Color;
                    property.colorValue = prop.colorValue;
                    return true;
                case SerializedPropertyType.ObjectReference:
                    property.type = LevelSectionSO.PrefabPropertyType.Object;
                    return TryCaptureObjectReference(instanceRoot, sectionPrefabRoot, prop.objectReferenceValue, property);
                case SerializedPropertyType.LayerMask:
                    property.type = LevelSectionSO.PrefabPropertyType.Int;
                    property.intValue = prop.intValue;
                    return true;
                case SerializedPropertyType.Enum:
                    property.type = LevelSectionSO.PrefabPropertyType.Enum;
                    property.enumIntValue = prop.intValue;
                    if (TryGetMemberTypeByPath(prop.serializedObject.targetObject.GetType(), prop.propertyPath, out System.Type enumType) &&
                        enumType != null && enumType.IsEnum)
                    {
                        property.enumTypeName = enumType.AssemblyQualifiedName;
                    }
                    return true;
                case SerializedPropertyType.Vector2:
                    property.type = LevelSectionSO.PrefabPropertyType.Vector2;
                    property.vector2Value = prop.vector2Value;
                    return true;
                case SerializedPropertyType.Vector3:
                    property.type = LevelSectionSO.PrefabPropertyType.Vector3;
                    property.vector3Value = prop.vector3Value;
                    return true;
                case SerializedPropertyType.Vector4:
                    property.type = LevelSectionSO.PrefabPropertyType.Vector4;
                    property.vector4Value = prop.vector4Value;
                    return true;
                case SerializedPropertyType.Quaternion:
                    property.type = LevelSectionSO.PrefabPropertyType.Quaternion;
                    property.quaternionValue = prop.quaternionValue;
                    return true;
                case SerializedPropertyType.Vector2Int:
                    property.type = LevelSectionSO.PrefabPropertyType.Vector2Int;
                    property.vector2IntValue = prop.vector2IntValue;
                    return true;
                case SerializedPropertyType.Vector3Int:
                    property.type = LevelSectionSO.PrefabPropertyType.Vector3Int;
                    property.vector3IntValue = prop.vector3IntValue;
                    return true;
                case SerializedPropertyType.Rect:
                    property.type = LevelSectionSO.PrefabPropertyType.Rect;
                    property.rectValue = prop.rectValue;
                    return true;
                case SerializedPropertyType.RectInt:
                    property.type = LevelSectionSO.PrefabPropertyType.RectInt;
                    property.rectIntValue = prop.rectIntValue;
                    return true;
                case SerializedPropertyType.Bounds:
                    property.type = LevelSectionSO.PrefabPropertyType.Bounds;
                    property.boundsValue = prop.boundsValue;
                    return true;
                case SerializedPropertyType.BoundsInt:
                    property.type = LevelSectionSO.PrefabPropertyType.BoundsInt;
                    property.boundsIntValue = prop.boundsIntValue;
                    return true;
                case SerializedPropertyType.AnimationCurve:
                    property.type = LevelSectionSO.PrefabPropertyType.AnimationCurve;
                    property.animationCurveValue = prop.animationCurveValue;
                    return true;
                case SerializedPropertyType.Gradient:
                    property.type = LevelSectionSO.PrefabPropertyType.Gradient;
                    property.gradientValue = prop.gradientValue;
                    return true;
                case SerializedPropertyType.ExposedReference:
                    property.type = LevelSectionSO.PrefabPropertyType.Object;
                    return TryCaptureObjectReference(instanceRoot, sectionPrefabRoot, prop.exposedReferenceValue, property);
                case SerializedPropertyType.ArraySize:
                    property.type = LevelSectionSO.PrefabPropertyType.Int;
                    property.intValue = prop.intValue;
                    return true;
                case SerializedPropertyType.Generic:
                    if (TryCreateUnityEventProperty(prop, componentPath, componentTypeName, instanceRoot, sectionPrefabRoot, property))
                    {
                        property.type = LevelSectionSO.PrefabPropertyType.UnityEvent;
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }

        private bool TryCreateUnityEventProperty(
            SerializedProperty prop,
            string componentPath,
            string componentTypeName,
            Transform instanceRoot,
            Transform sectionPrefabRoot,
            LevelSectionSO.PrefabProperty property)
        {
            if (prop == null || property == null)
            {
                return false;
            }

            if (!TryGetMemberTypeByPath(prop.serializedObject.targetObject.GetType(), prop.propertyPath, out System.Type memberType))
            {
                return false;
            }

            if (memberType == null || !typeof(UnityEventBase).IsAssignableFrom(memberType))
            {
                return false;
            }

            SerializedProperty callsProp = prop.FindPropertyRelative("m_PersistentCalls.m_Calls");
            if (callsProp == null || !callsProp.isArray)
            {
                return false;
            }

            for (int i = 0; i < callsProp.arraySize; i++)
            {
                SerializedProperty callProp = callsProp.GetArrayElementAtIndex(i);
                if (callProp == null)
                {
                    continue;
                }

                SerializedProperty targetProp = callProp.FindPropertyRelative("m_Target");
                SerializedProperty methodProp = callProp.FindPropertyRelative("m_MethodName");
                SerializedProperty modeProp = callProp.FindPropertyRelative("m_Mode");
                SerializedProperty stateProp = callProp.FindPropertyRelative("m_CallState");
                SerializedProperty argumentsProp = callProp.FindPropertyRelative("m_Arguments");

                Object targetObj = targetProp != null ? targetProp.objectReferenceValue : null;
                string methodName = methodProp != null ? methodProp.stringValue : null;
                if (string.IsNullOrEmpty(methodName))
                {
                    continue;
                }

                LevelSectionSO.UnityEventCall call = new LevelSectionSO.UnityEventCall
                {
                    methodName = methodName,
                    mode = modeProp != null ? modeProp.enumValueIndex : 0,
                    callState = stateProp != null ? stateProp.enumValueIndex : 0
                };

                if (targetObj is Component targetComponent)
                {
                    call.targetComponentTypeName = targetComponent.GetType().AssemblyQualifiedName;
                    call.targetComponentIndex = GetComponentTypeIndex(targetComponent);
                    call.targetObjectId = GetObjectId(targetComponent.transform);

                    if (instanceRoot != null && TryGetTransformPathIfChild(instanceRoot, targetComponent.transform, out string targetPath))
                    {
                        call.targetPath = targetPath;
                    }
                    else if (sectionPrefabRoot != null && TryGetTransformPathIfChild(sectionPrefabRoot, targetComponent.transform, out string sectionPath))
                    {
                        call.targetPath = sectionPath;
                        call.targetPathIsSectionRoot = true;
                    }
#if UNITY_EDITOR
                    else if (EditorUtility.IsPersistent(targetComponent))
                    {
                        call.targetObject = targetComponent;
                    }
#endif
                }
                else if (targetObj is GameObject targetGameObject)
                {
                    call.targetObjectId = GetObjectId(targetGameObject.transform);
                    if (instanceRoot != null && TryGetTransformPathIfChild(instanceRoot, targetGameObject.transform, out string targetPath))
                    {
                        call.targetPath = targetPath;
                    }
                    else if (sectionPrefabRoot != null && TryGetTransformPathIfChild(sectionPrefabRoot, targetGameObject.transform, out string sectionPath))
                    {
                        call.targetPath = sectionPath;
                        call.targetPathIsSectionRoot = true;
                    }
#if UNITY_EDITOR
                    else if (EditorUtility.IsPersistent(targetGameObject))
                    {
                        call.targetObject = targetGameObject;
                    }
#endif
                }
                else if (targetObj != null)
                {
#if UNITY_EDITOR
                    if (EditorUtility.IsPersistent(targetObj))
                    {
                        call.targetObject = targetObj;
                    }
#else
                    call.targetObject = targetObj;
#endif
                }

                if (argumentsProp != null)
                {
                    SerializedProperty objectArg = argumentsProp.FindPropertyRelative("m_ObjectArgument");
                    SerializedProperty objectArgType = argumentsProp.FindPropertyRelative("m_ObjectArgumentAssemblyTypeName");
                    SerializedProperty intArg = argumentsProp.FindPropertyRelative("m_IntArgument");
                    SerializedProperty floatArg = argumentsProp.FindPropertyRelative("m_FloatArgument");
                    SerializedProperty stringArg = argumentsProp.FindPropertyRelative("m_StringArgument");
                    SerializedProperty boolArg = argumentsProp.FindPropertyRelative("m_BoolArgument");

                    if (objectArg != null)
                    {
                        Object argObj = objectArg.objectReferenceValue;
                        if (argObj is Component argComponent)
                        {
                            call.objectArgComponentTypeName = argComponent.GetType().AssemblyQualifiedName;
                            call.objectArgComponentIndex = GetComponentTypeIndex(argComponent);
                            call.objectArgObjectId = GetObjectId(argComponent.transform);

                            if (instanceRoot != null && TryGetTransformPathIfChild(instanceRoot, argComponent.transform, out string argPath))
                            {
                                call.objectArgPath = argPath;
                            }
                            else if (sectionPrefabRoot != null && TryGetTransformPathIfChild(sectionPrefabRoot, argComponent.transform, out string sectionArgPath))
                            {
                                call.objectArgPath = sectionArgPath;
                                call.objectArgPathIsSectionRoot = true;
                            }
#if UNITY_EDITOR
                            else if (EditorUtility.IsPersistent(argComponent))
                            {
                                call.objectArg = argComponent;
                            }
#endif
                        }
                        else if (argObj is GameObject argGameObject)
                        {
                            call.objectArgObjectId = GetObjectId(argGameObject.transform);
                            if (instanceRoot != null && TryGetTransformPathIfChild(instanceRoot, argGameObject.transform, out string argPath))
                            {
                                call.objectArgPath = argPath;
                            }
                            else if (sectionPrefabRoot != null && TryGetTransformPathIfChild(sectionPrefabRoot, argGameObject.transform, out string sectionArgPath))
                            {
                                call.objectArgPath = sectionArgPath;
                                call.objectArgPathIsSectionRoot = true;
                            }
#if UNITY_EDITOR
                            else if (EditorUtility.IsPersistent(argGameObject))
                            {
                                call.objectArg = argGameObject;
                            }
#endif
                        }
                        else if (argObj != null)
                        {
#if UNITY_EDITOR
                            if (EditorUtility.IsPersistent(argObj))
                            {
                                call.objectArg = argObj;
                            }
#else
                            call.objectArg = argObj;
#endif
                        }
                    }

                    call.objectArgTypeName = objectArgType != null ? objectArgType.stringValue : null;
                    call.intArg = intArg != null ? intArg.intValue : 0;
                    call.floatArg = floatArg != null ? floatArg.floatValue : 0f;
                    call.stringArg = stringArg != null ? stringArg.stringValue : null;
                    call.boolArg = boolArg != null && boolArg.boolValue;
                }

                property.unityEventCalls.Add(call);
            }

            return property.unityEventCalls.Count > 0;
        }

        private bool TryCaptureObjectReference(Transform instanceRoot, Transform sectionPrefabRoot, Object reference, LevelSectionSO.PrefabProperty property)
        {
            if (property == null)
            {
                return false;
            }

            property.objectValue = null;
            property.objectPath = null;
            property.objectComponentTypeName = null;
            property.objectPathIsSectionRoot = false;
            property.objectId = null;
            property.objectComponentIndex = -1;

            if (reference == null)
            {
                return true;
            }

            if (reference is Component component)
            {
                if (instanceRoot != null && TryGetTransformPathIfChild(instanceRoot, component.transform, out string path))
                {
                    property.objectPath = path;
                    property.objectComponentTypeName = component.GetType().AssemblyQualifiedName;
                    property.objectComponentIndex = GetComponentTypeIndex(component);
                    property.objectId = GetObjectId(component.transform);
                    return true;
                }

                if (sectionPrefabRoot != null && TryGetTransformPathIfChild(sectionPrefabRoot, component.transform, out string sectionPath))
                {
                    property.objectPath = sectionPath;
                    property.objectComponentTypeName = component.GetType().AssemblyQualifiedName;
                    property.objectPathIsSectionRoot = true;
                    property.objectComponentIndex = GetComponentTypeIndex(component);
                    property.objectId = GetObjectId(component.transform);
                    return true;
                }
#if UNITY_EDITOR
                if (EditorUtility.IsPersistent(component))
                {
                    property.objectValue = component;
                    return true;
                }
#endif
                return false;
            }

            if (reference is GameObject gameObject)
            {
                if (instanceRoot != null && TryGetTransformPathIfChild(instanceRoot, gameObject.transform, out string path))
                {
                    property.objectPath = path;
                    property.objectComponentTypeName = typeof(GameObject).AssemblyQualifiedName;
                    property.objectComponentIndex = -1;
                    property.objectId = GetObjectId(gameObject.transform);
                    return true;
                }

                if (sectionPrefabRoot != null && TryGetTransformPathIfChild(sectionPrefabRoot, gameObject.transform, out string sectionPath))
                {
                    property.objectPath = sectionPath;
                    property.objectComponentTypeName = typeof(GameObject).AssemblyQualifiedName;
                    property.objectPathIsSectionRoot = true;
                    property.objectComponentIndex = -1;
                    property.objectId = GetObjectId(gameObject.transform);
                    return true;
                }
#if UNITY_EDITOR
                if (EditorUtility.IsPersistent(gameObject))
                {
                    property.objectValue = gameObject;
                    return true;
                }
#endif
                return false;
            }

#if UNITY_EDITOR
            if (EditorUtility.IsPersistent(reference))
            {
                property.objectValue = reference;
                return true;
            }
#endif

            return false;
        }

        private string GetUnityEventRootPath(System.Type targetType, string propertyPath)
        {
            if (targetType == null || string.IsNullOrEmpty(propertyPath))
            {
                return null;
            }

            string[] parts = propertyPath.Split('.');
            string current = string.Empty;
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part == "Array" || (part.StartsWith("data[") && part.EndsWith("]")))
                {
                    continue;
                }

                current = string.IsNullOrEmpty(current) ? part : $"{current}.{part}";
                if (TryGetMemberTypeByPath(targetType, current, out System.Type memberType) &&
                    memberType != null &&
                    typeof(UnityEventBase).IsAssignableFrom(memberType))
                {
                    return current;
                }
            }

            return null;
        }
#endif

        #endregion

        // ------------------------------------ //
        // Prefab Override Capture              //
        // ------------------------------------ //
        #region Prefab Override Capture

        private void AddOverrideProperties(Transform instanceRoot, Transform sectionPrefabRoot, List<LevelSectionSO.PrefabProperty> properties)
        {
#if UNITY_EDITOR
            if (instanceRoot == null)
            {
                return;
            }

            PrefabValueOverrides[] overrideSources = instanceRoot.GetComponentsInChildren<PrefabValueOverrides>(true);
            if (overrideSources == null || overrideSources.Length == 0)
            {
                return;
            }

            HashSet<string> dedupe = new HashSet<string>();
            HashSet<Component> seenComponents = new HashSet<Component>();

            for (int s = 0; s < overrideSources.Length; s++)
            {
                PrefabValueOverrides overrides = overrideSources[s];
                if (overrides == null)
                {
                    continue;
                }

                CollectOverrideTargets(overrides, seenComponents);
            }

            foreach (Component target in seenComponents)
            {
                if (target == null || target is Transform || target is PrefabValueOverrides)
                {
                    continue;
                }

                Transform targetTransform = target.transform;
                if (targetTransform == null)
                {
                    continue;
                }

                string componentPath = GetTransformPath(instanceRoot, targetTransform);
                string componentTypeName = target.GetType().AssemblyQualifiedName;

                SerializedObject serialized = new SerializedObject(target);
                SerializedProperty iterator = serialized.GetIterator();
                while (iterator.Next(true))
                {
                    if (iterator.propertyPath == "m_Script")
                    {
                        continue;
                    }

                    if (!iterator.prefabOverride)
                    {
                        continue;
                    }

                    string propertyPath = iterator.propertyPath;
                    string eventRootPath = GetUnityEventRootPath(target.GetType(), propertyPath);
                    if (!string.IsNullOrEmpty(eventRootPath))
                    {
                        propertyPath = eventRootPath;
                    }

                    string arraySizePath = GetArraySizePath(propertyPath);
                    if (!string.IsNullOrEmpty(arraySizePath))
                    {
                        TryAddSerializedPropertyOverride(serialized, arraySizePath, componentPath, componentTypeName, instanceRoot, sectionPrefabRoot, properties, dedupe);
                    }

                    TryAddSerializedPropertyOverride(serialized, propertyPath, componentPath, componentTypeName, instanceRoot, sectionPrefabRoot, properties, dedupe);
                }
            }
#endif
        }

#if UNITY_EDITOR
        private void TryAddSerializedPropertyOverride(
            SerializedObject serialized,
            string propertyPath,
            string componentPath,
            string componentTypeName,
            Transform instanceRoot,
            Transform sectionPrefabRoot,
            List<LevelSectionSO.PrefabProperty> properties,
            HashSet<string> dedupe)
        {
            if (serialized == null || string.IsNullOrEmpty(propertyPath))
            {
                return;
            }

            string key = $"{componentPath}|{componentTypeName}|{propertyPath}";
            if (dedupe != null && !dedupe.Add(key))
            {
                return;
            }

            SerializedProperty prop = serialized.FindProperty(propertyPath);
            if (prop == null)
            {
                return;
            }

            if (TryCreatePropertyFromSerializedProperty(prop, componentPath, componentTypeName, instanceRoot, sectionPrefabRoot, out LevelSectionSO.PrefabProperty property))
            {
                properties.Add(property);
            }
        }
#endif

        #endregion

        // ------------------------------------ //
        // Override Targets And Object IDs      //
        // ------------------------------------ //
        #region Override Targets And Object IDs

        private void CollectOverrideTargets(PrefabValueOverrides overrides, HashSet<Component> results)
        {
            if (overrides == null || results == null)
            {
                return;
            }

            Component[] localComponents = overrides.includeChildren
                ? overrides.GetComponentsInChildren<Component>(true)
                : overrides.GetComponents<Component>();
            for (int i = 0; i < localComponents.Length; i++)
            {
                if (localComponents[i] != null)
                {
                    results.Add(localComponents[i]);
                }
            }
        }

#if UNITY_EDITOR
        private void EnsureObjectIds(Transform root)
        {
            if (root == null)
            {
                return;
            }

            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform current = transforms[i];
                if (current == null)
                {
                    continue;
                }

                LevelSectionObjectId id = current.GetComponent<LevelSectionObjectId>();
                if (id == null)
                {
                    id = current.gameObject.AddComponent<LevelSectionObjectId>();
                }

                id.EnsureId();
            }
        }
#endif

        private void CacheObjectIds(Transform root, List<LevelSectionSO.ObjectIdEntry> list)
        {
            if (root == null || list == null)
            {
                return;
            }

            list.Clear();
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform current = transforms[i];
                if (current == null)
                {
                    continue;
                }

                LevelSectionObjectId id = current.GetComponent<LevelSectionObjectId>();
                if (id == null || string.IsNullOrEmpty(id.Id))
                {
                    continue;
                }

                list.Add(new LevelSectionSO.ObjectIdEntry
                {
                    path = GetTransformPath(root, current),
                    indexPath = GetTransformIndexPath(root, current),
                    id = id.Id
                });
            }
        }

        private void ApplyObjectIds(GameObject instance, List<LevelSectionSO.ObjectIdEntry> list)
        {
            if (instance == null || list == null || list.Count == 0)
            {
                return;
            }

            Transform root = instance.transform;
            for (int i = 0; i < list.Count; i++)
            {
                LevelSectionSO.ObjectIdEntry entry = list[i];
                if (entry == null || string.IsNullOrEmpty(entry.id))
                {
                    continue;
                }

                Transform target = null;
                if (!string.IsNullOrEmpty(entry.indexPath))
                {
                    target = FindTransformByIndexPath(root, entry.indexPath);
                }

                if (target == null)
                {
                    target = string.IsNullOrEmpty(entry.path) ? root : root.Find(entry.path);
                }

                if (target == null)
                {
                    continue;
                }

                LevelSectionObjectId id = target.GetComponent<LevelSectionObjectId>();
                if (id == null)
                {
                    id = target.gameObject.AddComponent<LevelSectionObjectId>();
                }

                id.SetId(entry.id);
            }
        }

        #endregion

        // ------------------------------------ //
        // Transform Paths And Component Indices//
        // ------------------------------------ //
        #region Transform Paths And Component Indices

        private string GetTransformIndexPath(Transform root, Transform target)
        {
            if (root == null || target == null)
            {
                return null;
            }

            if (root == target)
            {
                return string.Empty;
            }

            List<string> parts = new List<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                parts.Add(current.GetSiblingIndex().ToString());
                current = current.parent;
            }

            if (current != root)
            {
                return null;
            }

            parts.Reverse();
            return string.Join("/", parts);
        }

        private Transform FindTransformByIndexPath(Transform root, string indexPath)
        {
            if (root == null)
            {
                return null;
            }

            if (string.IsNullOrEmpty(indexPath))
            {
                return root;
            }

            string[] parts = indexPath.Split('/');
            Transform current = root;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], out int index))
                {
                    return null;
                }

                if (index < 0 || index >= current.childCount)
                {
                    return null;
                }

                current = current.GetChild(index);
                if (current == null)
                {
                    return null;
                }
            }

            return current;
        }

        private string GetObjectId(Transform target)
        {
            if (target == null)
            {
                return null;
            }

            LevelSectionObjectId id = target.GetComponent<LevelSectionObjectId>();
            return id != null ? id.Id : null;
        }

        private int GetComponentTypeIndex(Component component)
        {
            if (component == null)
            {
                return -1;
            }

            Component[] components = component.GetComponents(component.GetType());
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == component)
                {
                    return i;
                }
            }

            return -1;
        }

        #endregion

        // ------------------------------------ //
        // Property Type And Path Helpers       //
        // ------------------------------------ //
        #region Property Type And Path Helpers

        private bool TryGetMemberTypeByPath(System.Type rootType, string propertyPath, out System.Type leafType)
        {
            leafType = null;
            if (rootType == null || string.IsNullOrEmpty(propertyPath))
            {
                return false;
            }

            List<PropertyPathToken> tokens = ParsePropertyPath(propertyPath);
            if (tokens.Count == 0)
            {
                return false;
            }

            System.Type currentType = rootType;
            for (int i = 0; i < tokens.Count; i++)
            {
                PropertyPathToken token = tokens[i];
                if (token.IsIndex)
                {
                    if (currentType.IsArray)
                    {
                        currentType = currentType.GetElementType();
                    }
                    else if (typeof(System.Collections.IList).IsAssignableFrom(currentType))
                    {
                        currentType = GetListElementType(currentType, null);
                    }
                    else
                    {
                        return false;
                    }

                    continue;
                }

                if (token.Name == "size" && typeof(System.Collections.IList).IsAssignableFrom(currentType))
                {
                    currentType = typeof(int);
                    continue;
                }

                var flags = System.Reflection.BindingFlags.Instance |
                            System.Reflection.BindingFlags.Public |
                            System.Reflection.BindingFlags.NonPublic;
                var field = currentType.GetField(token.Name, flags);
                if (field != null)
                {
                    currentType = field.FieldType;
                    continue;
                }

                var property = currentType.GetProperty(token.Name, flags);
                if (property != null)
                {
                    currentType = property.PropertyType;
                    continue;
                }

                if (token.Name.StartsWith("m_"))
                {
                    string trimmed = token.Name.Substring(2);
                    field = currentType.GetField(trimmed, flags);
                    if (field != null)
                    {
                        currentType = field.FieldType;
                        continue;
                    }

                    var ignoreFlags = flags | System.Reflection.BindingFlags.IgnoreCase;
                    property = currentType.GetProperty(trimmed, ignoreFlags);
                    if (property != null)
                    {
                        currentType = property.PropertyType;
                        continue;
                    }

                    if (trimmed.Length > 0)
                    {
                        string lower = char.ToLowerInvariant(trimmed[0]) + trimmed.Substring(1);
                        property = currentType.GetProperty(lower, ignoreFlags);
                        if (property != null)
                        {
                            currentType = property.PropertyType;
                            continue;
                        }
                    }
                }

                return false;
            }

            leafType = currentType;
            return leafType != null;
        }

        private bool TryGetTransformPathIfChild(Transform root, Transform target, out string path)
        {
            path = null;
            if (root == null || target == null)
            {
                return false;
            }

            if (!target.IsChildOf(root))
            {
                return false;
            }

            path = GetTransformPath(root, target);
            return true;
        }

        private string GetArraySizePath(string propertyPath)
        {
            if (string.IsNullOrEmpty(propertyPath))
            {
                return null;
            }

            int dataIndex = propertyPath.IndexOf(".Array.data[", StringComparison.Ordinal);
            if (dataIndex < 0)
            {
                return null;
            }

            string prefix = propertyPath.Substring(0, dataIndex);
            return $"{prefix}.Array.size";
        }


        private bool ValuesEqual(object a, object b)
        {
            if (a is UnityEngine.Object unityA && b is UnityEngine.Object unityB)
            {
                return unityA == unityB;
            }

            return Equals(a, b);
        }

        private string GetTransformPath(Transform root, Transform target)
        {
            if (root == target)
            {
                return string.Empty;
            }

            List<string> parts = new List<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                parts.Add(current.name);
                current = current.parent;
            }

            parts.Reverse();
            return string.Join("/", parts);
        }

        #endregion

        // ------------------------------------ //
        // Debug Gizmos                         //
        // ------------------------------------ //
        #region Debug Gizmos

        private void OnDrawGizmos()
        {
            float width = Mathf.Max(0f, connectionGizmoWidth);
            if (width <= 0f)
            {
                return;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            // Separate halves keep both guides visible when entry and exit are level.
            Gizmos.color = Color.green;
            Gizmos.DrawLine(new Vector3(-width * 0.5f, startLocalY, 0f), new Vector3(0f, startLocalY, 0f));
            Gizmos.color = Color.red;
            Gizmos.DrawLine(new Vector3(0f, endLocalY, 0f), new Vector3(width * 0.5f, endLocalY, 0f));
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }

        #endregion

    }
}
