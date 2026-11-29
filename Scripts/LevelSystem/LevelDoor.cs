using UnityEngine;
using UnityEngine.Serialization;

namespace ThiccTapeman.LevelSystem
{
    [DisallowMultipleComponent]
    public class LevelDoor : MonoBehaviour
    {
        // ------------------------------------ //
        // Configuration                        //
        // ------------------------------------ //
        #region Configuration

        [Header("Animators")]
        [SerializeField] private Animator primaryAnimator;
        [SerializeField] private Animator secondaryAnimator;
        [FormerlySerializedAs("collider")]
        [SerializeField] private Collider2D blockingCollider;
        [SerializeField] private string openedBool = "Opened";

        #endregion

        // ------------------------------------ //
        // Door Controls                        //
        // ------------------------------------ //
        #region Door Controls

        public void OnOpen()
        {
            SetOpened(true);
            if (blockingCollider != null) blockingCollider.enabled = false;
        }

        public void OnClose()
        {
            SetOpened(false);
            if (blockingCollider != null) blockingCollider.enabled = true;
        }

        #endregion

        // ------------------------------------ //
        // Animator Updates                     //
        // ------------------------------------ //
        #region Animator Updates

        private void SetOpened(bool value)
        {
            if (string.IsNullOrWhiteSpace(openedBool))
            {
                return;
            }

            if (primaryAnimator != null)
            {
                primaryAnimator.SetBool(openedBool, value);
            }

            if (secondaryAnimator != null)
            {
                secondaryAnimator.SetBool(openedBool, value);
            }
        }

        #endregion

    }
}
