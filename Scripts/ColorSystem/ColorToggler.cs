using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>Shared palette matching and inversion for component togglers.</summary>
    public abstract class ColorToggler : MonoBehaviour
    {
        // Keep these names so existing collider components retain their saved settings.
        [SerializeField, Range(0, 2)] private int targetId;
        [SerializeField, ColorUsage(false)] private Color targetColor = Color.red;
        [Tooltip("Maximum 8-bit RGB difference per channel. 1 accepts nearly identical swatches; 0 requires an exact match.")]
        [SerializeField, Range(0, 255)] private int colorTolerance = 1;
        [Tooltip("When to turn on during a swap. 0 shows/enables immediately when the swap starts.")]
        [SerializeField, Range(0f, 1f)] private float enableProgress = 0f;
        [Tooltip("When to turn off during a swap. 1 keeps it visible/enabled until the animation finishes.")]
        [SerializeField, Range(0f, 1f)] private float disableProgress = 1f;
        [Tooltip("Off: enabled when the color matches. On: enabled when it does not match.")]
        [SerializeField] private bool invert;

        protected virtual void OnEnable()
        {
            CacheTargets();
            RefreshState();
        }

        // Run after ColorManager.Update so the swap threshold is current this frame.
        protected virtual void LateUpdate() => RefreshState();
        protected virtual void OnDisable() => ApplyState(true);

        protected abstract void CacheTargets();
        protected abstract void ApplyState(bool enabled);

        private void RefreshState()
        {
            bool matches = false;
            if (ColorManager.TryGetCurrentColor(targetId, out Color incomingColor, 0f))
            {
                // Choose timing from the final enabled state, including inversion.
                // Showing and hiding must not use the same transition threshold.
                bool willEnable = IsMatch(incomingColor) != invert;
                float switchProgress = willEnable ? enableProgress : disableProgress;
                if (ColorManager.TryGetCurrentColor(targetId, out Color currentColor, switchProgress))
                    matches = IsMatch(currentColor);
            }

            ApplyState(invert ? !matches : matches);
        }

        private bool IsMatch(Color color)
        {
            Color32 current = color;
            Color32 target = targetColor;
            int tolerance = Mathf.Clamp(colorTolerance, 0, 255);
            return Mathf.Abs(current.r - target.r) <= tolerance
                && Mathf.Abs(current.g - target.g) <= tolerance
                && Mathf.Abs(current.b - target.b) <= tolerance;
        }
    }
}
