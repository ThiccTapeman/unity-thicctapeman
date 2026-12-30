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
        [Tooltip("Input action map containing this ability's action names, normally Player.")]
        public string actionMap = "Player";
        [Tooltip("Enable this ability's per-player runtime clone when the movement manager initializes.")]
        public bool activeByDefault;
        [Tooltip("While performing, suspend abilities of equal/lower priority so they do not overwrite this ability's velocity or gravity. Keep enabled for dash/bounce bursts.")]
        public bool lockOthersWhilePerforming = true;

        [HideInInspector] public bool currentlyActive;
        [HideInInspector] public bool isPerforming;

        /// <summary>The owning manager and its per-player runtime abilities.</summary>
        public MovementManager Owner { get; internal set; }
        public virtual int Priority => 0;

        /// <summary>Restores charges. Individual abilities may also call this when configured.</summary>
        public virtual void Replenish() { }

        /// <summary>Clears pending input and restores temporary physics when interrupted.</summary>
        public virtual void Suspend() { isPerforming = false; }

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
        /// Updates physics at Unity's fixed timestep, after Inputs has collected frame input.
        /// </summary>
        public virtual void FixedTick() { }

        /// <summary>Called after all abilities have applied velocity, before the physics simulation.</summary>
        public virtual void AfterFixedTick() { }

        /// <summary>Forwards solid 2D collision enter/stay contacts from the player body.</summary>
        public virtual void OnBodyCollision2D(Collision2D collision) { }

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

        /// <summary>Provides an editor preview body without initializing or mutating the shared ability asset.</summary>
        public virtual void DrawBodyGizmos(Rigidbody2D previewBody, bool selected)
        {
            if (selected) DrawGizmosSelected();
            else DrawGizmos();
        }

        #endregion

    }

}
