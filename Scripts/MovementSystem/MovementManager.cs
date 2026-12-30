using ThiccTapeman.Input;
using UnityEngine;

namespace ThiccTapeman.Movement
{
    public class MovementManager : MonoBehaviour
    {
        /// <summary>Raised only after a normal/extra jump actually applies its launch, including buffered/coyote jumps.</summary>
        public event System.Action Jumped;
        /// <summary>Forwards enter/stay contacts after abilities have handled collision response.</summary>
        public event System.Action<Collision2D> BodyCollision2D;
        internal void NotifyJump() => Jumped?.Invoke();

        // ------------------------------------ //
        // Configuration And State              //
        // ------------------------------------ //
        #region Configuration And State

        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private Rigidbody rb3d;
        [SerializeField] private MovementAbility[] abilities = new MovementAbility[0];
        [SerializeField] private InputManager inputManager;
        [Tooltip("Scene Animator for locomotion. Assign the body Animator when the character has several Animators.")]
        [SerializeField] private Animator animator;
        [SerializeField] private string horizontalSpeedFloat = "HorizontalSpeed";
        [SerializeField] private string groundedBool = "Grounded";

        public Animator Animator => animator;
        public float HorizontalSpeed => rb != null ? Mathf.Abs(rb.linearVelocity.x)
            : rb3d != null ? Mathf.Abs(rb3d.linearVelocity.x) : 0f;
        public bool IsGrounded => inputHasLoaded && GetAbility<DefaultMovementAbility>() is { } movement
            && movement.currentlyActive && movement.IsOnGround;
        private RuntimeAnimatorController cachedController;
        private Animator cachedAnimator;
        private int speedHash, groundedHash;
        private bool hasSpeedParameter, hasGroundedParameter;

        private bool inputHasLoaded = false;

        #endregion

        // ------------------------------------ //
        // Initialization And Cleanup           //
        // ------------------------------------ //
        #region Initialization And Cleanup

        public void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (rb == null)
            {
                rb = GetComponent<Rigidbody2D>();
            }
            if (rb3d == null)
            {
                rb3d = GetComponent<Rigidbody>();
            }

            if (inputManager == null)
            {
                inputManager = InputManager.GetInstance();
            }

            if (abilities == null) abilities = new MovementAbility[0];
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] == null) continue;
                abilities[i] = Instantiate(abilities[i]);
                abilities[i].Owner = this;
            }

            SortAbilitiesByPriority();
            if (inputManager != null) inputManager.OnLoad += OnInputLoad;
        }

        // Abilities with the same priority keep their order from the Inspector.
        private void SortAbilitiesByPriority()
        {
            for (int i = 1; i < abilities.Length; i++)
            {
                MovementAbility item = abilities[i];
                int j = i - 1;
                while (j >= 0 && (abilities[j] == null || (item != null && abilities[j].Priority < item.Priority)))
                {
                    abilities[j + 1] = abilities[j];
                    j--;
                }
                abilities[j + 1] = item;
            }
        }

        private void OnDestroy()
        {
            if (inputManager != null) inputManager.OnLoad -= OnInputLoad;
            if (abilities == null) return;
            foreach (MovementAbility ability in abilities)
            {
                if (ability == null) continue;
                ability.Suspend();
                Destroy(ability);
            }
        }

        private void OnDisable()
        {
            if (!inputHasLoaded || abilities == null) return;
            foreach (MovementAbility ability in abilities)
                if (ability != null) ability.Suspend();
        }

        #endregion

        // ------------------------------------ //
        // Ability Lookup                       //
        // ------------------------------------ //
        #region Ability Lookup

        public T GetAbility<T>() where T : MovementAbility
        {
            if (abilities == null) return null;
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] is T typed)
                {
                    return typed;
                }
            }
            return null;
        }

        #endregion

        // ------------------------------------ //
        // Input Initialization                 //
        // ------------------------------------ //
        #region Input Initialization

        private void OnInputLoad()
        {
            if (inputHasLoaded) return;
            inputHasLoaded = true;
            inputManager.OnLoad -= OnInputLoad;

            foreach (var ability in abilities)
            {
                if (ability == null) continue;
                if (rb != null)
                {
                    ability.Initialize(inputManager, rb);
                }
                else
                {
                    ability.Initialize(inputManager, rb3d);
                }
                ability.currentlyActive = ability.activeByDefault;
            }
            foreach (var ability in abilities)
                if (ability != null) ability.Awake();
        }

        #endregion

        // ------------------------------------ //
        // Ability Updates                      //
        // ------------------------------------ //
        #region Ability Updates

        private MovementAbility LockOwner()
        {
            foreach (var ability in abilities)
                if (ability != null && ability.currentlyActive && ability.isPerforming && ability.lockOthersWhilePerforming)
                    return ability;
            return null;
        }

        private bool CanUpdate(MovementAbility ability)
        {
            if (ability == null) return false;
            MovementAbility locking = LockOwner();
            // Higher priority abilities can interrupt a burst, such as a bounce during a dash.
            if (ability.currentlyActive && (locking == null || locking == ability || ability.Priority > locking.Priority))
                return true;
            ability.Suspend();
            return false;
        }

        /// <summary>Interrupts other abilities after a burst successfully starts.</summary>
        public void InterruptOthers(MovementAbility performer)
        {
            if (abilities == null || performer == null || !performer.lockOthersWhilePerforming) return;
            foreach (var ability in abilities)
                if (ability != null && ability != performer && ability.Priority <= performer.Priority)
                    ability.Suspend();
        }

        /// <summary>UnityEvent target. Only an explicit call restores ability charges.</summary>
        public void ReplenishAbilities()
        {
            if (!inputHasLoaded || abilities == null) return;
            foreach (var ability in abilities)
                if (ability != null) ability.Replenish();
        }

        private void Update()
        {
            UpdateAnimation();
            if (!inputHasLoaded || abilities == null) return;
            foreach (var ability in abilities)
            {
                if (!CanUpdate(ability)) continue;
                ability.Inputs();
                ability.Tick();
            }
        }

        private void UpdateAnimation()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            int speed = string.IsNullOrWhiteSpace(horizontalSpeedFloat) ? 0 : UnityEngine.Animator.StringToHash(horizontalSpeedFloat);
            int grounded = string.IsNullOrWhiteSpace(groundedBool) ? 0 : UnityEngine.Animator.StringToHash(groundedBool);
            if (cachedAnimator != animator || cachedController != animator.runtimeAnimatorController
                || speedHash != speed || groundedHash != grounded)
            {
                cachedAnimator = animator;
                cachedController = animator.runtimeAnimatorController;
                speedHash = speed; groundedHash = grounded;
                hasSpeedParameter = hasGroundedParameter = false;
                foreach (var parameter in animator.parameters)
                {
                    hasSpeedParameter |= speed != 0 && parameter.nameHash == speed && parameter.type == AnimatorControllerParameterType.Float;
                    hasGroundedParameter |= grounded != 0 && parameter.nameHash == grounded && parameter.type == AnimatorControllerParameterType.Bool;
                }
            }
            if (hasSpeedParameter) animator.SetFloat(speedHash, HorizontalSpeed);
            if (hasGroundedParameter) animator.SetBool(groundedHash, IsGrounded);
        }

        private void FixedUpdate()
        {
            if (!inputHasLoaded || abilities == null) return;
            foreach (var ability in abilities)
                if (CanUpdate(ability)) ability.FixedTick();
            foreach (var ability in abilities)
                if (ability != null && ability.currentlyActive) ability.AfterFixedTick();
        }

        private void OnCollisionEnter2D(Collision2D collision) => ForwardCollision(collision);
        private void OnCollisionStay2D(Collision2D collision) => ForwardCollision(collision);

        private void ForwardCollision(Collision2D collision)
        {
            if (!inputHasLoaded || !isActiveAndEnabled || abilities == null) return;
            foreach (var ability in abilities)
                if (ability != null && ability.currentlyActive) ability.OnBodyCollision2D(collision);
            BodyCollision2D?.Invoke(collision);
        }

        private void LateUpdate()
        {
            if (!inputHasLoaded || abilities == null) return;
            foreach (var ability in abilities)
                if (CanUpdate(ability)) ability.LateTick();
        }

        #endregion

        // ------------------------------------ //
        // Debug Gizmos                         //
        // ------------------------------------ //
        #region Debug Gizmos

        /// <summary>
        /// Draws the gizmos for all abilities
        /// </summary>
        private void OnDrawGizmos()
        {
            if (abilities == null) return;
            foreach (var ability in abilities)
            {
                if (ability == null) continue;

                Color previousColor = Gizmos.color;
                Gizmos.color = Color.red;
                ability.DrawBodyGizmos(rb != null ? rb : GetComponent<Rigidbody2D>(), false);
                Gizmos.color = previousColor;
            }
        }

        /// <summary>
        /// Draws the gizmos for all abilities when selected
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            if (abilities == null) return;
            foreach (var ability in abilities)
            {
                if (ability == null) continue;

                Color previousColor = Gizmos.color;
                Gizmos.color = Color.red;
                ability.DrawBodyGizmos(rb != null ? rb : GetComponent<Rigidbody2D>(), true);
                Gizmos.color = previousColor;
            }
        }

        #endregion

    }
}
