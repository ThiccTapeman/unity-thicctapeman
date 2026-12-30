using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>Draws a sprite's alpha silhouette in a color that bypasses the camera palette.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("ThiccTapeman/Colors/Color Override")]
    public sealed class ColorOverride : MonoBehaviour
    {
        [SerializeField, ColorUsage(false)] private Color overrideColor = Color.white;
        [SerializeField, HideInInspector] private Material originalMaterial;
        [SerializeField, HideInInspector] private bool hasOriginalMaterial;

        private static readonly HashSet<ColorOverride> active = new HashSet<ColorOverride>();
        private static readonly int EnabledId = Shader.PropertyToID("_JamObjectOverrideEnabled");
        private static readonly int ColorId = Shader.PropertyToID("_JamObjectOverrideColor");
        private static readonly int ActiveId = Shader.PropertyToID("_JamColorOverridesActive");
        private SpriteRenderer sprite;
        private Material overrideMaterial;
        private MaterialPropertyBlock originalProperties;
        private MaterialPropertyBlock properties;

        public static bool HasActiveOverrides => active.Count > 0;
        public Color OverrideColor
        {
            get => overrideColor;
            set { overrideColor = value; if (isActiveAndEnabled) ApplyColor(); }
        }

        private void OnEnable()
        {
            sprite = GetComponent<SpriteRenderer>();
            overrideMaterial = Resources.Load<Material>("ColorOverrides/SpriteOverride");
            if (overrideMaterial == null)
            {
                Debug.LogError("ColorOverride requires Resources/ColorOverrides/SpriteOverride.mat.", this);
                return;
            }

            if (!hasOriginalMaterial || sprite.sharedMaterial != overrideMaterial)
            {
                originalMaterial = sprite.sharedMaterial;
                hasOriginalMaterial = true;
            }
            originalProperties = new MaterialPropertyBlock();
            properties = new MaterialPropertyBlock();
            sprite.GetPropertyBlock(originalProperties);
            sprite.sharedMaterial = overrideMaterial;
            active.Add(this);
            ApplyColor();
        }

        private void LateUpdate() => ApplyColor();

        private void OnDisable()
        {
            active.Remove(this);
            if (!HasActiveOverrides) Shader.SetGlobalFloat(ActiveId, 0f);
            if (sprite == null || !hasOriginalMaterial) return;
            sprite.sharedMaterial = originalMaterial;
            sprite.SetPropertyBlock(originalProperties);
            hasOriginalMaterial = false;
        }

        private void ApplyColor()
        {
            if (sprite == null || overrideMaterial == null || properties == null) return;
            Color color = (Color32)overrideColor;
            color.a = 1f;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            sprite.GetPropertyBlock(properties);
            properties.SetFloat(EnabledId, 1f);
            properties.SetVector(ColorId, color);
            sprite.SetPropertyBlock(properties);
        }
    }
}
