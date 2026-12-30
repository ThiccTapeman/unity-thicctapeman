using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>Toggles this object's colliders using a shared palette color condition.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ThiccTapeman/Colors/Color Collider Toggler")]
    public sealed class ColorColliderToggler : ColorToggler
    {
        private Collider2D[] colliders2D = System.Array.Empty<Collider2D>();
        private Collider[] colliders3D = System.Array.Empty<Collider>();

        protected override void CacheTargets()
        {
            colliders2D = GetComponents<Collider2D>();
            colliders3D = GetComponents<Collider>();
        }

        protected override void ApplyState(bool value)
        {
            foreach (Collider2D collider in colliders2D)
                if (collider != null && collider.enabled != value) collider.enabled = value;

            foreach (Collider collider in colliders3D)
                if (collider != null && collider.enabled != value) collider.enabled = value;
        }
    }
}
