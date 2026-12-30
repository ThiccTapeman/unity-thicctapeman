using UnityEngine;

namespace ThiccTapeman.Customization
{
    /// <summary>Reusable cosmetic definition. Runtime instances belong to a customization manager.</summary>
    [CreateAssetMenu(menuName = "ThiccTapeman/Customization/Skin Item")]
    public class SkinItemSO : ScriptableObject
    {
        [Tooltip("Stable, unique lookup/save ID, such as hat.wizard. Falls back to the asset name when empty.")]
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField] private SkinType type;
        [SerializeField] private Sprite icon;
        [Tooltip("Optional visual prefab. Takes precedence over Sprite. Its equipped colliders and rigidbodies are disabled automatically.")]
        [SerializeField] private GameObject prefab;
        [Tooltip("Used to create a SpriteRenderer when no prefab is assigned.")]
        [SerializeField] private Sprite sprite;
        [SerializeField] private Vector3 localPosition;
        [SerializeField] private Vector3 localEulerAngles;
        [SerializeField] private Vector3 localScale = Vector3.one;

        public string Id => string.IsNullOrWhiteSpace(itemId) ? name : itemId.Trim();
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public SkinType Type => type;
        public Sprite Icon => icon != null ? icon : sprite;
        public GameObject Prefab => prefab;
        public Sprite Sprite => sprite;
        public Vector3 LocalPosition => localPosition;
        public Quaternion LocalRotation => Quaternion.Euler(localEulerAngles);
        public Vector3 LocalScale => localScale;
    }
}
