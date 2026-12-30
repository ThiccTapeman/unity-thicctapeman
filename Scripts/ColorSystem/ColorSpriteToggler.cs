using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>Toggles SpriteRenderers without deactivating their GameObject or colliders.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ThiccTapeman/Colors/Color Sprite Toggler")]
    public sealed class ColorSpriteToggler : ColorToggler
    {
        private SpriteRenderer[] sprites = System.Array.Empty<SpriteRenderer>();

        protected override void CacheTargets() => sprites = GetComponents<SpriteRenderer>();

        protected override void ApplyState(bool value)
        {
            foreach (SpriteRenderer sprite in sprites)
                if (sprite != null && sprite.enabled != value) sprite.enabled = value;
        }
    }
}
