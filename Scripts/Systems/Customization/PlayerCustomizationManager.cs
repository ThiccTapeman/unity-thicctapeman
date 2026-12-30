using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ThiccTapeman.Customization
{
    /// <summary>Generic per-character cosmetic catalog and equipment API, independent of death/game rules.</summary>
    [DisallowMultipleComponent, AddComponentMenu("ThiccTapeman/Systems/Player Customization Manager")]
    public sealed class PlayerCustomizationManager : MonoBehaviour
    {
        [Serializable]
        public sealed class Slot
        {
            public SkinType type;
            [Tooltip("Mount on the character. Item offsets are relative to this transform.")]
            public Transform mount;
            public SkinItemSO defaultItem;
            [Tooltip("Optional sprite to copy sorting layer/order from. The cosmetic adds Sorting Order Offset.")]
            public SpriteRenderer sortingReference;
            public int sortingOrderOffset = 1;
        }

        [SerializeField] private SkinCatalogSO catalog;
        [Tooltip("Additional items, including assets outside Resources. Defaults are included automatically.")]
        [SerializeField] private List<SkinItemSO> availableItems = new();
        [Tooltip("Optional Resources folder to discover SkinItemSO assets from. Empty disables discovery.")]
        [SerializeField] private string resourcesPath = "Customization/Items";
        [SerializeField] private Slot[] slots = {
            new() { type = SkinType.Hat }, new() { type = SkinType.Shirt }, new() { type = SkinType.Shoes } };
        [SerializeField] private UnityEvent onSkinChanged = new();

        public static PlayerCustomizationManager Instance { get; private set; }
        public event Action<SkinType, SkinItemSO> SkinChanged;
        private readonly List<SkinItemSO> items = new();
        private readonly Dictionary<SkinType, IReadOnlyList<SkinItemSO>> byType = new();
        private readonly Dictionary<string, SkinItemSO> byId = new(StringComparer.Ordinal);
        private readonly Dictionary<SkinType, SkinItemSO> equipped = new();
        private readonly Dictionary<SkinType, GameObject> instances = new();
        private IReadOnlyList<SkinItemSO> allItems;
        private bool initialized;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            RefreshCatalog();
            initialized = true;
            ApplyDefaults();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var visual in instances.Values) if (visual != null) Destroy(visual);
        }

        /// <summary>Rebuild available-item lookups after changing a catalog at runtime.</summary>
        public void RefreshCatalog()
        {
            items.Clear(); byId.Clear(); byType.Clear();
            void Add(SkinItemSO item)
            {
                if (item == null || items.Contains(item)) return;
                items.Add(item);
                if (!byId.TryAdd(item.Id, item)) Debug.LogWarning("Duplicate cosmetic ID: " + item.Id, this);
            }
            if (catalog != null) foreach (var item in catalog.Items) Add(item);
            if (availableItems != null) foreach (var item in availableItems) Add(item);
            if (!string.IsNullOrWhiteSpace(resourcesPath))
                foreach (var item in Resources.LoadAll<SkinItemSO>(resourcesPath)) Add(item);
            if (slots != null) foreach (var slot in slots) if (slot != null) Add(slot.defaultItem);
            foreach (SkinType type in Enum.GetValues(typeof(SkinType)))
                byType[type] = items.FindAll(item => item.Type == type).AsReadOnly();
            allItems = items.AsReadOnly();
        }

        public IReadOnlyList<SkinItemSO> GetAllItems()
        {
            if (allItems == null) RefreshCatalog();
            return allItems;
        }

        public IReadOnlyList<SkinItemSO> GetItems(SkinType type)
        {
            if (allItems == null) RefreshCatalog();
            return byType.TryGetValue(type, out var result) ? result : Array.Empty<SkinItemSO>();
        }

        public bool TryGetItem(string id, out SkinItemSO item)
        {
            if (allItems == null) RefreshCatalog();
            item = null;
            return id != null && byId.TryGetValue(id, out item);
        }

        public SkinItemSO GetEquippedSkin(SkinType type) => equipped.TryGetValue(type, out var item) ? item : null;
        public GameObject GetEquippedObject(SkinType type) => instances.TryGetValue(type, out var visual) ? visual : null;
        public Transform GetMount(SkinType type) => FindSlot(type)?.mount;
        public bool ApplySkin(SkinItemSO item) => item != null && ApplySkin(item.Type, item);
        public bool ApplySkinById(string id) => TryGetItem(id, out var item) && ApplySkin(item);
        public bool ClearSkin(SkinType type) => ApplySkin(type, null);

        /// <summary>Validates the slot/type, replaces its visual, and emits SkinChanged. Null unequips.</summary>
        public bool ApplySkin(SkinType type, SkinItemSO newObject)
        {
            Slot slot = FindSlot(type);
            if (slot == null || slot.mount == null || (newObject != null && (newObject.Type != type
                || (newObject.Prefab == null && newObject.Sprite == null)))) return false;
            if (GetEquippedSkin(type) == newObject && (newObject == null || GetEquippedObject(type) != null)) return true;
            GameObject visual = null;
            if (newObject != null)
            {
                visual = newObject.Prefab != null ? Instantiate(newObject.Prefab, slot.mount, false)
                    : new GameObject(newObject.DisplayName, typeof(SpriteRenderer));
                visual.transform.SetParent(slot.mount, false);
                visual.transform.SetLocalPositionAndRotation(newObject.LocalPosition, newObject.LocalRotation);
                visual.transform.localScale = newObject.LocalScale;
                if (newObject.Prefab == null) visual.GetComponent<SpriteRenderer>().sprite = newObject.Sprite;
                DisableEquippedPhysics(visual);
                if (slot.sortingReference != null)
                    foreach (var renderer in visual.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        renderer.sortingLayerID = slot.sortingReference.sortingLayerID;
                        renderer.sortingOrder += slot.sortingReference.sortingOrder + slot.sortingOrderOffset;
                    }
                visual.SetActive(true);
            }
            if (instances.TryGetValue(type, out var previous) && previous != null)
            {
                previous.SetActive(false);
                Destroy(previous);
            }
            instances[type] = visual;
            equipped[type] = newObject;
            SkinChanged?.Invoke(type, newObject);
            onSkinChanged.Invoke();
            return true;
        }

        public void ApplyDefaults()
        {
            if (!initialized || slots == null) return;
            foreach (var slot in slots) if (slot != null) ApplySkin(slot.type, slot.defaultItem);
        }

        private Slot FindSlot(SkinType type)
        {
            if (slots != null) foreach (var slot in slots) if (slot != null && slot.type == type) return slot;
            return null;
        }

        public static void DisableEquippedPhysics(GameObject visual)
        {
            foreach (var collider in visual.GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
            foreach (var body in visual.GetComponentsInChildren<Rigidbody2D>(true)) body.simulated = false;
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in visual.GetComponentsInChildren<Rigidbody>(true)) { body.detectCollisions = false; body.isKinematic = true; }
        }
    }
}
