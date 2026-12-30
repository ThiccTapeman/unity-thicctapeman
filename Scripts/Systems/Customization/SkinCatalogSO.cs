using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.Customization
{
    [CreateAssetMenu(menuName = "ThiccTapeman/Customization/Skin Catalog")]
    public sealed class SkinCatalogSO : ScriptableObject
    {
        [SerializeField] private List<SkinItemSO> items = new();
        public IReadOnlyList<SkinItemSO> Items => items.AsReadOnly();
    }
}
