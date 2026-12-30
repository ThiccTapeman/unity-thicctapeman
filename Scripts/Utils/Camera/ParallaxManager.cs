using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.Utils.Camera
{
    public class ParallaxManager : MonoBehaviour
    {
        [System.Serializable]
        public class Layer
        {
            public GameObject tilePrefab;
            public Transform tileRoot;
            [Range(-2f, 2f)] public float parallax = 0f;
            public float yOffset;
            [Min(0f)] public float manualTileWidth;
            public Transform tileParent;
            [HideInInspector] public int layerId;
            [HideInInspector] public float tileWidth;
            [HideInInspector] public Vector3 baseLocalPosition;
            [HideInInspector] public List<Transform> tiles = new List<Transform>();
        }

        [Header("References")]
        [SerializeField] private UnityEngine.Camera targetCamera;

        [Header("Layers")]
        [SerializeField] private List<Layer> layers = new List<Layer>();
        [SerializeField] private float layerYOffsetStep = 0f;

        private float startCamX;
        private float camHalfWidth;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = UnityEngine.Camera.main;
            }

            InitializeFromCamera();
        }

        private void OnEnable()
        {
            InitializeFromCamera();
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                return;
            }

            camHalfWidth = GetCameraHalfWidth(targetCamera);

            Vector3 camPos = targetCamera.transform.position;
            for (int i = 0; i < layers.Count; i++)
            {
                Layer layer = layers[i];
                if (layer == null || layer.tileRoot == null)
                {
                    continue;
                }

                if (layer.tileWidth <= 0f)
                {
                    layer.tileWidth = CalculateTileWidth(layer.tileRoot);
                }

                if (layer.tileWidth <= 0f)
                {
                    continue;
                }

                EnsureTiles(layer);
                if (layer.tiles.Count == 0)
                {
                    continue;
                }

                float multiplier = GetParallaxMultiplier(layer.parallax);
                float layerCenterX = layer.baseLocalPosition.x + (camPos.x - startCamX) * multiplier;
                float leftBound = camPos.x - camHalfWidth;

                float startX = layerCenterX;
                float delta = leftBound - startX;
                startX += Mathf.Floor(delta / layer.tileWidth) * layer.tileWidth;

                float y = layer.baseLocalPosition.y + layer.yOffset + (layerYOffsetStep * i);
                for (int t = 0; t < layer.tiles.Count; t++)
                {
                    Transform tile = layer.tiles[t];
                    if (tile == null) continue;
                    tile.localPosition = new Vector3(startX + (layer.tileWidth * t), y, layer.baseLocalPosition.z);
                }
            }
        }

        private void InitializeLayers()
        {
            for (int i = 0; i < layers.Count; i++)
            {
                Layer layer = layers[i];
                if (layer == null)
                {
                    continue;
                }

                layer.layerId = i;
                Transform parent = GetLayerParent(layer);
                EnsureLayerRoot(layer, parent);
                if (layer.tileRoot == null)
                {
                    continue;
                }

                layer.baseLocalPosition = layer.tileRoot.localPosition;
                layer.tileWidth = GetLayerTileWidth(layer);
                EnsureTiles(layer);
            }
        }

        private void InitializeFromCamera()
        {
            if (targetCamera == null)
            {
                targetCamera = UnityEngine.Camera.main;
            }

            if (targetCamera != null)
            {
                startCamX = targetCamera.transform.position.x;
                camHalfWidth = GetCameraHalfWidth(targetCamera);
            }

            InitializeLayers();
        }

        private void EnsureTiles(Layer layer)
        {
            if (layer == null)
            {
                return;
            }

            Transform parent = GetLayerParent(layer);
            EnsureLayerRoot(layer, parent);
            if (layer.tileRoot == null)
            {
                return;
            }

            float halfWidth = targetCamera != null ? GetCameraHalfWidth(targetCamera) : 0f;
            if (layer.tileWidth <= 0f)
            {
                layer.tileWidth = GetLayerTileWidth(layer);
            }

            if (layer.tileWidth <= 0f)
            {
                return;
            }

            int needed = halfWidth > 0f
                ? Mathf.Max(3, Mathf.CeilToInt((halfWidth * 2f) / layer.tileWidth) + 2)
                : 3;

            RebuildTilesFromParent(layer, parent);

            while (layer.tiles.Count < needed)
            {
                Transform clone = Instantiate(layer.tileRoot, parent);
                clone.name = $"{layer.tileRoot.name}_Tile_{layer.tiles.Count}";
                clone.gameObject.SetActive(true);
                clone.localPosition = layer.tileRoot.localPosition;
                clone.localRotation = layer.tileRoot.localRotation;
                clone.localScale = layer.tileRoot.localScale;
                EnsureTileTag(clone, layer.layerId);
                layer.tiles.Add(clone);
            }

            for (int i = 0; i < layer.tiles.Count; i++)
            {
                Transform t = layer.tiles[i];
                if (t == null) continue;
                if (t == layer.tileRoot) continue;
                if (!t.name.StartsWith(layer.tileRoot.name))
                {
                    continue;
                }
                t.name = $"{layer.tileRoot.name}_Tile_{i}";
            }

            for (int i = layer.tiles.Count - 1; i >= needed; i--)
            {
                if (layer.tiles[i] != null && layer.tiles[i] != layer.tileRoot)
                {
                    Destroy(layer.tiles[i].gameObject);
                }
                layer.tiles.RemoveAt(i);
            }
        }

        private float CalculateTileWidth(Transform root)
        {
            var spriteRenderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            if (spriteRenderers != null && spriteRenderers.Length > 0)
            {
                Bounds bounds = spriteRenderers[0].bounds;
                for (int i = 1; i < spriteRenderers.Length; i++)
                {
                    if (spriteRenderers[i] == null) continue;
                    bounds.Encapsulate(spriteRenderers[i].bounds);
                }

                if (bounds.size.x > 0f)
                {
                    return bounds.size.x;
                }
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                UnityEngine.Debug.LogWarning("ParallaxManager: No SpriteRenderer or Renderer components found to calculate tile width.");
                return 0f;
            }

            Bounds rendererBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                rendererBounds.Encapsulate(renderers[i].bounds);
            }

            if (rendererBounds.size.x > 0f)
            {
                return rendererBounds.size.x;
            }

            float localWidth = 0f;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                float w = r.localBounds.size.x * r.transform.lossyScale.x;
                localWidth = Mathf.Max(localWidth, Mathf.Abs(w));
            }

            if (localWidth <= 0f)
            {
                UnityEngine.Debug.LogWarning($"ParallaxManager: Could not determine tile width for '{root.name}'. Set Manual Tile Width.");
            }

            return Mathf.Max(0f, localWidth);
        }

        private Transform GetLayerParent(Layer layer)
        {
            if (layer.tileParent != null)
            {
                return layer.tileParent;
            }

            if (layer.tileRoot != null && layer.tileRoot.parent != null)
            {
                return layer.tileRoot.parent;
            }

            return transform;
        }

        private void EnsureLayerRoot(Layer layer, Transform parent)
        {
            if (layer.tileRoot == null && layer.tilePrefab != null)
            {
                GameObject created = Instantiate(layer.tilePrefab, parent);
                created.name = layer.tilePrefab.name;
                layer.tileRoot = created.transform;
            }

            if (layer.tileRoot != null && layer.tileRoot.parent != parent)
            {
                layer.tileRoot.SetParent(parent, true);
            }

            if (layer.tileRoot != null)
            {
                EnsureTileTag(layer.tileRoot, layer.layerId);
            }
        }

        private void RebuildTilesFromParent(Layer layer, Transform parent)
        {
            var found = new List<Transform>();
            var tags = parent.GetComponentsInChildren<ParallaxTileTag>(true);
            for (int i = 0; i < tags.Length; i++)
            {
                ParallaxTileTag tag = tags[i];
                if (tag == null || tag.layerId != layer.layerId)
                {
                    continue;
                }
                found.Add(tag.transform);
            }

            if (layer.tileRoot != null && !found.Contains(layer.tileRoot))
            {
                found.Insert(0, layer.tileRoot);
            }

            layer.tiles = found;
        }

        private void EnsureTileTag(Transform tile, int layerId)
        {
            if (tile == null)
            {
                return;
            }

            var tag = tile.GetComponent<ParallaxTileTag>();
            if (tag == null)
            {
                tag = tile.gameObject.AddComponent<ParallaxTileTag>();
            }
            tag.layerId = layerId;
        }

        private float GetLayerTileWidth(Layer layer)
        {
            if (layer == null)
            {
                return 0f;
            }

            if (layer.manualTileWidth > 0f)
            {
                return layer.manualTileWidth;
            }

            return CalculateTileWidth(layer.tileRoot);
        }

        private float GetCameraHalfWidth(UnityEngine.Camera cam)
        {
            if (cam == null)
            {
                return 0f;
            }

            if (cam.orthographic)
            {
                return cam.orthographicSize * cam.aspect;
            }

            Vector3 left = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, cam.nearClipPlane));
            Vector3 right = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, cam.nearClipPlane));
            return Mathf.Abs(right.x - left.x) * 0.5f;
        }

        private float GetParallaxMultiplier(float parallax)
        {
            // -2 -> -2x, 0 -> 0x, 2 -> 2x
            return parallax;
        }
    }
}
