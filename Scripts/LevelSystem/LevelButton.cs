using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>
    /// A reusable trigger button with configurable object filters and activation modes.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelButton : MonoBehaviour
    {
        // ------------------------------------ //
        // Interaction Types                    //
        // ------------------------------------ //
        #region Interaction Types

        public enum ActivationMode
        {
            Hold,
            ToggleOnEnter,
            ToggleOnEnterAndExit
        }

        [Serializable]
        public class InteractionRule
        {
            public LayerMask layers = ~0;
            [Tooltip("Leave empty to accept any tag on the selected layers.")]
            public string tag;
            public ActivationMode mode = ActivationMode.Hold;

            public bool Matches(GameObject target)
            {
                return target != null && (layers.value & (1 << target.layer)) != 0 &&
                       (string.IsNullOrWhiteSpace(tag) || target.CompareTag(tag));
            }
        }

        private class PressState
        {
            public ActivationMode Mode;
            public int OverlapCount;
        }

        #endregion

        // ------------------------------------ //
        // Configuration                        //
        // ------------------------------------ //
        #region Configuration

        [Header("Behavior")]
        [SerializeField] private bool onByDefault;
        [Tooltip("The first matching rule controls each entering object. Empty rules accept nothing.")]
        [SerializeField] private List<InteractionRule> interactionRules = new List<InteractionRule>
        {
            new InteractionRule()
        };

        [Header("Sprites")]
        [SerializeField] private SpriteRenderer[] targetRenderers;
        [SerializeField] private Sprite[] pressedSprites;
        [SerializeField] private Sprite[] depressedSprites;

        [Header("Events")]
        [SerializeField] private UnityEvent onTurnedOn;
        [SerializeField] private UnityEvent onTurnedOff;
        [SerializeField] private UnityEvent onToggled;

        [Header("Debug")]
        [SerializeField] private bool drawDebugGizmos = true;
        [SerializeField] private Color onGizmoColor = new Color(0.2f, 0.9f, 0.2f, 0.9f);
        [SerializeField] private Color offGizmoColor = new Color(0.9f, 0.2f, 0.2f, 0.9f);
        [SerializeField] private Color triggerGizmoColor = new Color(0.9f, 0.9f, 0.2f, 0.6f);

        #endregion

        // ------------------------------------ //
        // Runtime State                        //
        // ------------------------------------ //
        #region Runtime State

        private readonly Dictionary<int, PressState> pressers = new Dictionary<int, PressState>();
        private readonly Dictionary<int, int> colliderPressers = new Dictionary<int, int>();
        private int heldPressers;
        private bool isOn;
        private LevelManager levelManager;

        public bool IsOn => isOn;

        #endregion

        // ------------------------------------ //
        // Lifecycle                            //
        // ------------------------------------ //
        #region Lifecycle

        private void Awake()
        {
            isOn = onByDefault;
            ApplyVisuals();
        }

        private void OnEnable()
        {
            levelManager = LevelManager.GetInstance();
            if (levelManager != null)
            {
                levelManager.OnReset += HandleLevelReset;
            }
        }

        private void OnDisable()
        {
            if (levelManager != null)
            {
                levelManager.OnReset -= HandleLevelReset;
            }

            bool wasHeld = heldPressers > 0;
            ClearPressers();
            if (wasHeld)
            {
                SetState(onByDefault, true);
            }
        }

        #endregion

        // ------------------------------------ //
        // Trigger Callbacks                    //
        // ------------------------------------ //
        #region Trigger Callbacks

        private void OnTriggerEnter(Collider other)
        {
            HandleEnter(other);
        }

        private void OnTriggerExit(Collider other)
        {
            HandleExit(other);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleEnter(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            HandleExit(other);
        }

        #endregion

        // ------------------------------------ //
        // Button Controls                      //
        // ------------------------------------ //
        #region Button Controls

        public void Toggle()
        {
            SetState(!isOn, false);
        }

        public void SetOn(bool value)
        {
            SetState(value, false);
        }

        #endregion

        // ------------------------------------ //
        // Overlap Tracking                     //
        // ------------------------------------ //
        #region Overlap Tracking

        private void HandleEnter(Component collider)
        {
            int colliderId = collider.GetInstanceID();
            if (colliderPressers.ContainsKey(colliderId)) return;

            GameObject owner = GetPresserObject(collider);
            int presserId = owner.GetInstanceID();
            if (!pressers.TryGetValue(presserId, out PressState state))
            {
                if (!TryGetActivationMode(collider.gameObject, owner, out ActivationMode mode)) return;
                state = new PressState { Mode = mode };
                pressers.Add(presserId, state);
            }

            colliderPressers.Add(colliderId, presserId);
            state.OverlapCount++;
            if (state.OverlapCount > 1) return;

            if (state.Mode == ActivationMode.Hold)
            {
                heldPressers++;
                SetState(true, false);
            }
            else
            {
                Toggle();
            }
        }

        private void HandleExit(Component collider)
        {
            int colliderId = collider.GetInstanceID();
            if (!colliderPressers.TryGetValue(colliderId, out int presserId)) return;
            colliderPressers.Remove(colliderId);

            PressState state = pressers[presserId];
            state.OverlapCount--;
            if (state.OverlapCount > 0) return;
            pressers.Remove(presserId);

            if (state.Mode == ActivationMode.Hold)
            {
                heldPressers--;
                if (heldPressers == 0) SetState(false, false);
            }
            else if (state.Mode == ActivationMode.ToggleOnEnterAndExit)
            {
                Toggle();
            }
        }

        #endregion

        // ------------------------------------ //
        // Interaction Filtering                //
        // ------------------------------------ //
        #region Interaction Filtering

        private bool TryGetActivationMode(GameObject target, GameObject owner, out ActivationMode mode)
        {
            if (interactionRules != null)
            {
                foreach (InteractionRule rule in interactionRules)
                {
                    if (rule != null && (rule.Matches(target) || rule.Matches(owner)))
                    {
                        mode = rule.mode;
                        return true;
                    }
                }
            }

            mode = ActivationMode.Hold;
            return false;
        }

        private GameObject GetPresserObject(Component collider)
        {
            if (collider is Collider collider3D && collider3D.attachedRigidbody != null)
            {
                return collider3D.attachedRigidbody.gameObject;
            }

            if (collider is Collider2D collider2D && collider2D.attachedRigidbody != null)
            {
                return collider2D.attachedRigidbody.gameObject;
            }

            return collider.transform.root.gameObject;
        }

        #endregion

        // ------------------------------------ //
        // Reset Handling                       //
        // ------------------------------------ //
        #region Reset Handling

        private void ClearPressers()
        {
            colliderPressers.Clear();
            pressers.Clear();
            heldPressers = 0;
        }

        private void HandleLevelReset()
        {
            ClearPressers();
            isOn = onByDefault;
            ApplyVisuals();
        }

        #endregion

        // ------------------------------------ //
        // State And Events                     //
        // ------------------------------------ //
        #region State And Events

        private void SetState(bool newState, bool suppressEvents)
        {
            if (isOn == newState) return;
            isOn = newState;
            ApplyVisuals();
            if (suppressEvents) return;

            if (isOn) onTurnedOn?.Invoke();
            else onTurnedOff?.Invoke();
            onToggled?.Invoke();
        }

        #endregion

        // ------------------------------------ //
        // Sprite Updates                       //
        // ------------------------------------ //
        #region Sprite Updates

        private void ApplyVisuals()
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                return;
            }

            Sprite[] source = isOn ? pressedSprites : depressedSprites;
            if (source == null || source.Length == 0)
            {
                return;
            }

            bool singleSprite = source.Length == 1;
            for (int i = 0; i < targetRenderers.Length; i++)
            {
                SpriteRenderer renderer = targetRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                if (singleSprite)
                {
                    renderer.sprite = source[0];
                    continue;
                }

                if (i < source.Length)
                {
                    renderer.sprite = source[i];
                }
            }
        }

        #endregion

        // ------------------------------------ //
        // Debug Gizmos                         //
        // ------------------------------------ //
        #region Debug Gizmos

        private void OnDrawGizmosSelected()
        {
            if (!drawDebugGizmos)
            {
                return;
            }

            bool currentOn = Application.isPlaying ? isOn : onByDefault;
            Gizmos.color = currentOn ? onGizmoColor : offGizmoColor;
            Gizmos.DrawWireSphere(transform.position, 0.2f);

            Collider collider3D = GetComponent<Collider>();
            if (collider3D != null)
            {
                Gizmos.color = triggerGizmoColor;
                Bounds bounds = collider3D.bounds;
                Gizmos.DrawWireCube(bounds.center, bounds.size);
                return;
            }

            Collider2D collider2D = GetComponent<Collider2D>();
            if (collider2D != null)
            {
                Gizmos.color = triggerGizmoColor;
                Bounds bounds = collider2D.bounds;
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }
        }

        #endregion

    }
}
