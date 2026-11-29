using UnityEngine;
using ThiccTapeman.Input;

namespace ThiccTapeman.Movement
{
    public abstract class MovementAbility : ScriptableObject
    {
        // ------------------------------------ //
        // Ability Configuration And State      //
        // ------------------------------------ //
        #region Ability Configuration And State

        [Header("Default")]
        public string actionMap = "Player";
        public bool activeByDefault;
        public bool lockOthersWhilePerforming;

        [HideInInspector] public bool currentlyActive;
        [HideInInspector] public bool isPerforming;

        #endregion

        // ------------------------------------ //
        // Initialization                       //
        // ------------------------------------ //
        #region Initialization

        /// <summary>
        /// Initializes the ability with input and a 2D rigidbody.
        /// </summary>
        /// <param name="inputManager">The input manager that will be used</param>
        /// <param name="rb">The rigidbody controlled by this ability</param>
        public virtual void Initialize(InputManager inputManager, Rigidbody2D rb) { }

        /// <summary>
        /// Initializes the ability with input and a 3D rigidbody.
        /// </summary>
        /// <param name="inputManager">The input manager that will be used</param>
        /// <param name="rb">The rigidbody controlled by this ability</param>
        public virtual void Initialize(InputManager inputManager, Rigidbody rb) { }

        /// <summary>
        /// Called after the input manager has loaded and the ability has initialized.
        /// </summary>
        public virtual void Awake() { }

        #endregion

        // ------------------------------------ //
        // Input And Updates                    //
        // ------------------------------------ //
        #region Input And Updates

        /// <summary>
        /// Updates the ability when it is active and no other ability locks it.
        /// </summary>
        public virtual void Tick() { }

        /// <summary>
        /// Reads input before the ability updates.
        /// </summary>
        public virtual void Inputs() { }

        /// <summary>
        /// Updates the ability during LateUpdate.
        /// </summary>
        public virtual void LateTick() { }

        #endregion

        // ------------------------------------ //
        // Debug Gizmos                         //
        // ------------------------------------ //
        #region Debug Gizmos

        /// <summary>
        /// Draws the ability's debug gizmos.
        /// </summary>
        public virtual void DrawGizmos() { }

        /// <summary>
        /// Draws debug gizmos when the owning object is selected.
        /// </summary>
        public virtual void DrawGizmosSelected() { }

        #endregion

    }

}
