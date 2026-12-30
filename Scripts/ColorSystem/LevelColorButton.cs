using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>Alternates a palette pair between two colors on each matching entry or Trigger call.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ThiccTapeman/Colors/Level Color Button")]
    public sealed class LevelColorButton : MonoBehaviour
    {
        [SerializeField] private string activationTag = "Player";
        [SerializeField, Range(0, 2)] private int targetId = 1;
        [SerializeField, ColorUsage(false)] private Color firstColor = new Color(0.64f, 0.4f, 0.4f);
        [SerializeField, ColorUsage(false)] private Color secondColor = new Color(0.4f, 0.5f, 0.64f);

        /// <summary>UnityEvent-friendly entry point. Busy or missing managers leave the palette unchanged.</summary>
        public void Trigger()
        {
            if (!isActiveAndEnabled || ColorManager.IsSwapping
                || !ColorManager.TryGetCurrentColor(targetId, out Color currentColor)) return;

            Color32 current = currentColor;
            Color32 first = firstColor;
            bool isFirst = current.r == first.r && current.g == first.g && current.b == first.b;
            ColorManager.Swap(targetId, isFirst ? secondColor : firstColor);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleEntry(other.gameObject, other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : null);
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleEntry(other.gameObject, other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : null);
        }

        private void HandleEntry(GameObject entrant, GameObject bodyOwner)
        {
            if (string.IsNullOrWhiteSpace(activationTag)) return;
            if (entrant.CompareTag(activationTag) || (bodyOwner != null && bodyOwner.CompareTag(activationTag)))
                Trigger();
        }
    }
}
