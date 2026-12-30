using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>Requests a palette swap when an object with the selected tag enters.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ThiccTapeman/Colors/Color Swap Trigger")]
    public sealed class ColorSwapTrigger : MonoBehaviour
    {
        [SerializeField] private string activationTag = "Player";
        [SerializeField, Range(0, 2)] private int pairId = 1;
        [Tooltip("Pick a fresh muted color on entry instead of using Target Color.")]
        [SerializeField] private bool random;
        [SerializeField, ColorUsage(false)] private Color targetColor = Color.red;

        private void OnTriggerEnter2D(Collider2D other)
        {
            TrySwap(other.gameObject, other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : null);
        }

        private void OnTriggerEnter(Collider other)
        {
            TrySwap(other.gameObject, other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : null);
        }

        private void TrySwap(GameObject entrant, GameObject bodyOwner)
        {
            if (!isActiveAndEnabled || string.IsNullOrWhiteSpace(activationTag)) return;

            // Child colliders can use the tag on their owning Rigidbody instead.
            if (entrant.CompareTag(activationTag) || (bodyOwner != null && bodyOwner.CompareTag(activationTag)))
            {
                if (ColorManager.IsSwapping) return;

                // Low saturation and moderate brightness keep random swatches muted.
                Color color = random ? Random.ColorHSV(0f, 1f, 0.2f, 0.45f, 0.55f, 0.85f) : targetColor;
                ColorManager.Swap(pairId, color);
            }
        }
    }
}
