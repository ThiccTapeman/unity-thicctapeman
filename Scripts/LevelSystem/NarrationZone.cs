using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;

namespace ThiccTapeman.LevelSystem
{
    [DisallowMultipleComponent]
    public class NarrationZone : MonoBehaviour
    {
        // ------------------------------------ //
        // Configuration And State              //
        // ------------------------------------ //
        #region Configuration And State

        [FormerlySerializedAs("playerTag")]
        [Tooltip("Leave empty to accept any tag on the selected layers.")]
        [SerializeField] private string activationTag;
        [SerializeField] private LayerMask activationLayers = ~0;
        [SerializeField] private List<string> narrationNames = new List<string>();
        [SerializeField] private bool allowMultipleEntries = false;
        [FormerlySerializedAs("followPlayer")]
        [SerializeField] private bool followActivator = true;
        [Range(0f, 2f)][SerializeField] private float volumeMultiplier = 1f;
        [SerializeField] private UnityEvent onCompleted;

        private int nextIndex;
        private bool consumed;
        private Transform lastActivatorTransform;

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

            lastActivatorTransform = other.transform;
            TryPlay();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!CanActivate(other.gameObject))
            {
                return;
            }

            lastActivatorTransform = other.transform;
            TryPlay();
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
        // Narration Sequence                   //
        // ------------------------------------ //
        #region Narration Sequence

        private void TryPlay()
        {
            if (SoundManager.Instance == null)
            {
                Debug.LogWarning("NarrationZone: No SoundManager instance in scene.");
                return;
            }

            if (narrationNames == null || narrationNames.Count == 0)
            {
                return;
            }

            if (!allowMultipleEntries)
            {
                if (consumed)
                {
                    return;
                }

                consumed = true;
                PlayNarration(narrationNames[0]);
                onCompleted?.Invoke();
                return;
            }

            if (nextIndex >= narrationNames.Count)
            {
                return;
            }

            PlayNarration(narrationNames[nextIndex]);
            nextIndex++;
            if (nextIndex >= narrationNames.Count)
            {
                onCompleted?.Invoke();
            }
        }

        #endregion

        // ------------------------------------ //
        // Audio Playback                       //
        // ------------------------------------ //
        #region Audio Playback

        private void PlayNarration(string narrationName)
        {
            if (string.IsNullOrWhiteSpace(narrationName))
            {
                return;
            }

            Transform origin = followActivator && lastActivatorTransform != null ? lastActivatorTransform : transform;
            SoundManager.Instance.PlayNarration(
                narrationName,
                origin.position,
                followActivator ? origin : null,
                volumeMultiplier
            );
        }

        #endregion

    }
}
