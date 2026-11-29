using UnityEngine;
using UnityEngine.Serialization;

namespace ThiccTapeman.LevelSystem
{
    [DisallowMultipleComponent]
    public class Checkpoint : MonoBehaviour
    {
        // ------------------------------------ //
        // Configuration And State              //
        // ------------------------------------ //
        #region Configuration And State

        [FormerlySerializedAs("playerTag")]
        [Tooltip("Leave empty to accept any tag on the selected layers.")]
        [SerializeField] private string activationTag;
        [SerializeField] private LayerMask activationLayers = ~0;
        [Header("Audio")]
        [SerializeField] private string checkpointSfxName;
        [SerializeField, Min(0f)] private float checkpointSfxVolume = 1f;
        [FormerlySerializedAs("followPlayer")]
        [SerializeField] private bool followActivator = false;
        [SerializeField] private bool playOnlyOnFirstSet = true;

        private bool wasTriggered;

        #endregion

        // ------------------------------------ //
        // Trigger Callbacks                    //
        // ------------------------------------ //
        #region Trigger Callbacks

        private void OnTriggerEnter(Collider other)
        {
            if (!CanActivate(other.gameObject))
            {
                return;
            }

            LevelManager manager = LevelManager.GetInstance();
            if (manager == null)
            {
                return;
            }

            bool isNew = manager.CurrentCheckpoint != this;
            manager.SetCheckpoint(this);
            TryPlaySfx(other.transform, isNew);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!CanActivate(other.gameObject))
            {
                return;
            }

            LevelManager manager = LevelManager.GetInstance();
            if (manager == null)
            {
                return;
            }

            bool isNew = manager.CurrentCheckpoint != this;
            manager.SetCheckpoint(this);
            TryPlaySfx(other.transform, isNew);
        }

        #endregion

        // ------------------------------------ //
        // Activation Filtering                 //
        // ------------------------------------ //
        #region Activation Filtering

        private bool CanActivate(GameObject target)
        {
            return (activationLayers.value & (1 << target.layer)) != 0 &&
                   (string.IsNullOrWhiteSpace(activationTag) || target.CompareTag(activationTag));
        }

        #endregion

        // ------------------------------------ //
        // Audio Playback                       //
        // ------------------------------------ //
        #region Audio Playback

        private void TryPlaySfx(Transform activatorTransform, bool isNew)
        {
            if (playOnlyOnFirstSet && wasTriggered) return;
            if (playOnlyOnFirstSet && !isNew) return;
            if (string.IsNullOrWhiteSpace(checkpointSfxName)) return;
            if (SoundManager.Instance == null) return;

            Transform follow = followActivator ? activatorTransform : null;
            Vector3 pos = followActivator && activatorTransform != null ? activatorTransform.position : transform.position;
            SoundManager.Instance.PlaySfx(checkpointSfxName, pos, follow, Mathf.Max(0f, checkpointSfxVolume));
            wasTriggered = true;
        }

        #endregion

    }
}
