using UnityEngine;
using UnityEngine.Serialization;

namespace ThiccTapeman.LevelSystem
{
    [DisallowMultipleComponent]
    public class Checkpoint : MonoBehaviour
    {
        [FormerlySerializedAs("playerTag")]
        [Tooltip("Leave empty to accept any tag on the selected layers.")]
        [SerializeField] private string activationTag;
        [SerializeField] private LayerMask activationLayers = ~0;

        private void OnTriggerEnter(Collider other)
        {
            TryActivate(other.gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryActivate(other.gameObject);
        }

        private void TryActivate(GameObject target)
        {
            if ((activationLayers.value & (1 << target.layer)) == 0) return;
            if (!string.IsNullOrWhiteSpace(activationTag) && !target.CompareTag(activationTag)) return;

            LevelManager manager = LevelManager.GetInstance();
            if (manager != null) manager.SetCheckpoint(this);
        }
    }
}
