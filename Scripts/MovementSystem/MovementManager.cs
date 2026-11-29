using ThiccTapeman.Input;
using UnityEngine;

namespace ThiccTapeman.Movement
{
    public class MovementManager : MonoBehaviour
    {
        // ------------------------------------ //
        // Configuration And State              //
        // ------------------------------------ //
        #region Configuration And State

        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private Rigidbody rb3d;
        [SerializeField] private MovementAbility[] abilities = new MovementAbility[0];
        [SerializeField] private InputManager inputManager;

        private bool inputHasLoaded = false;

        #endregion

        // ------------------------------------ //
        // Initialization And Cleanup           //
        // ------------------------------------ //
        #region Initialization And Cleanup

        public void Awake()
        {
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
            }

            if (inputManager != null) inputManager.OnLoad += OnInputLoad;
        }

        private void OnDestroy()
        {
            if (inputManager != null) inputManager.OnLoad -= OnInputLoad;
            if (abilities == null) return;
            foreach (MovementAbility ability in abilities)
            {
                if (ability != null) Destroy(ability);
            }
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
                ability.Awake();
                ability.currentlyActive = ability.activeByDefault;
            }
        }

        #endregion

        // ------------------------------------ //
        // Ability Updates                      //
        // ------------------------------------ //
        #region Ability Updates

        private void Update()
        {
            if (!inputHasLoaded || abilities == null) return;
            bool hasLockingAbility = false;

            foreach (var ability in abilities)
            {
                if (ability == null) continue;
                if (!ability.currentlyActive) continue;
                if (ability.isPerforming && ability.lockOthersWhilePerforming)
                {
                    hasLockingAbility = true;
                    break;
                }
            }

            foreach (var ability in abilities)
            {
                if (ability == null) continue;
                if (!ability.currentlyActive) continue;
                if (hasLockingAbility && !(ability.isPerforming && ability.lockOthersWhilePerforming)) continue;
                ability.Inputs();
                ability.Tick();
            }
        }

        private void LateUpdate()
        {
            if (!inputHasLoaded || abilities == null) return;
            bool hasLockingAbility = false;

            foreach (var ability in abilities)
            {
                if (ability == null) continue;
                if (!ability.currentlyActive) continue;
                if (ability.isPerforming && ability.lockOthersWhilePerforming)
                {
                    hasLockingAbility = true;
                    break;
                }
            }

            foreach (var ability in abilities)
            {
                if (ability == null) continue;
                if (!ability.currentlyActive) continue;
                if (hasLockingAbility && !(ability.isPerforming && ability.lockOthersWhilePerforming)) continue;
                ability.LateTick();
            }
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
                ability.DrawGizmos();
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
                ability.DrawGizmosSelected();
                Gizmos.color = previousColor;
            }
        }

        #endregion

    }
}
