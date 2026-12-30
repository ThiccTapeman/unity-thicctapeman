using UnityEngine;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>Calls LevelManager.ResetLevel when the player enters a 2D or 3D trigger.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Gameplay/Level Reset Trigger")]
    public sealed class LevelResetTrigger : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [Tooltip("Accepts this tag on the entering collider or any of its parents.")]
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private LayerMask activationLayers = ~0;
        [Tooltip("Unscaled seconds between resets. Multiple player colliders trigger only one reset per frame.")]
        [SerializeField, Min(0f)] private float resetCooldown = 0.25f;
        private float nextResetTime;
        private int lastResetFrame = -1;

        private void Reset()
        {
            foreach (Collider2D target in GetComponents<Collider2D>()) target.isTrigger = true;
            foreach (Collider target in GetComponents<Collider>()) target.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryReset(other.gameObject);
        private void OnTriggerEnter(Collider other) => TryReset(other.gameObject);

        private void TryReset(GameObject entrant)
        {
            if (!isActiveAndEnabled || lastResetFrame == Time.frameCount || Time.unscaledTime < nextResetTime
                || (activationLayers.value & (1 << entrant.layer)) == 0 || string.IsNullOrWhiteSpace(playerTag)) return;

            bool matches = false;
            for (Transform owner = entrant.transform; owner != null; owner = owner.parent)
            {
                if (!owner.CompareTag(playerTag)) continue;
                matches = true;
                break;
            }
            if (!matches) return;
            LevelManager manager = levelManager != null ? levelManager : LevelManager.GetInstance();
            if (manager == null)
            {
                Debug.LogWarning("LevelResetTrigger needs a LevelManager in the scene.", this);
                return;
            }
            lastResetFrame = Time.frameCount;
            nextResetTime = Time.unscaledTime + Mathf.Max(0f, resetCooldown);
            manager.ResetLevel();
        }
    }
}
