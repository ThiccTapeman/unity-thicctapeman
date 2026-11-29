using ThiccTapeman.Input;
using UnityEngine;
using UnityEngine.Serialization;

namespace ThiccTapeman.Movement
{
    [CreateAssetMenu(menuName = "ThiccTapeman/Movement/Default Movement Ability")]
    public class DefaultMovementAbility : MovementAbility
    {
        // ------------------------------------ //
        // Ground Check Type                    //
        // ------------------------------------ //
        #region Ground Check Type

        [System.Serializable]
        private class CheckArea
        {
            public Vector2 offset;
            public Vector2 scale = Vector2.one;

            public void DrawGizmos(Vector2 origin)
            {
                Gizmos.DrawWireCube(origin + offset, scale);
            }
        }

        #endregion

        // ------------------------------------ //
        // Input Configuration                  //
        // ------------------------------------ //
        #region Input Configuration

        [Header("Actions")]
        [SerializeField] private string moveAction = "Move";
        [SerializeField] private string jumpAction = "Jump";

        #endregion

        // ------------------------------------ //
        // Movement And Ground Checks           //
        // ------------------------------------ //
        #region Movement And Ground Checks

        [Header("Movement Settings")]
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float groundDecel = 5f;
        [SerializeField] private float airDecel = 5f;

        [Header("Jump settings")]
        [SerializeField] private float jumpPower = 10f;
        [FormerlySerializedAs("cayoteTime")]
        [SerializeField] private float coyoteTime = 0.2f;

        [Header("Checks")]
        [SerializeField] private CheckArea groundCheck;

        #endregion

        // ------------------------------------ //
        // Animation And Debug Settings         //
        // ------------------------------------ //
        #region Animation And Debug Settings

        [Header("Animation")]
        [SerializeField] private Animator animatorOverride;
        [SerializeField] private string horizontalSpeedFloat = "HorizontalSpeed";

        [Header("Debug")]
        [SerializeField] private bool drawDebugGizmos = true;
        [SerializeField] private Color groundedColor = Color.green;
        [SerializeField] private Color notGroundedColor = Color.red;
        [SerializeField] private Color velocityColor = Color.cyan;

        #endregion

        // ------------------------------------ //
        // Runtime State                        //
        // ------------------------------------ //
        #region Runtime State

        private InputItem moveInput;
        private InputItem jumpInput;
        private Rigidbody2D rb;
        private Collider2D rbCollider;
        private Animator animator;
        private Vector2 moveVector;
        private bool jumpPressed;
        private float lastGroundedTime = float.NegativeInfinity;

        #endregion

        // ------------------------------------ //
        // Initialization                       //
        // ------------------------------------ //
        #region Initialization

        public override void Initialize(InputManager inputManager, Rigidbody2D rb)
        {
            this.rb = rb;
            if (rb != null)
            {
                rbCollider = rb.GetComponent<Collider2D>();
                animator = animatorOverride != null ? animatorOverride : rb.GetComponentInChildren<Animator>();
            }
            if (inputManager != null)
            {
                moveInput = inputManager.GetAction(actionMap, moveAction);
                jumpInput = inputManager.GetAction(actionMap, jumpAction);
            }
        }

        #endregion

        // ------------------------------------ //
        // Input And Movement                   //
        // ------------------------------------ //
        #region Input And Movement

        public override void Inputs()
        {
            if (moveInput == null) return;
            moveVector = moveInput.ReadValue<Vector2>();
            jumpPressed = jumpInput != null && jumpInput.Triggered();
        }

        public override void Tick()
        {
            if (rb == null) return;
            Vector2 velocity = rb.linearVelocity;
            float targetSpeed = moveVector.x * moveSpeed;
            bool isGrounded = false;

            if (rbCollider != null)
            {
                if (groundCheck != null)
                {
                    Vector2 boxCenter = rb.position + groundCheck.offset;
                    Vector2 boxSize = groundCheck.scale;
                    isGrounded = Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
                }
            }

            if (Mathf.Abs(moveVector.x) > 0.01f)
            {
                velocity.x = targetSpeed;
            }
            else
            {
                float decel = isGrounded ? groundDecel : airDecel;
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, decel * Time.deltaTime);
            }

            if (isGrounded)
            {
                lastGroundedTime = Time.time;
            }

            if (jumpPressed && Time.time - lastGroundedTime <= coyoteTime)
            {
                velocity.y = jumpPower;
                lastGroundedTime = -999f;
            }

            rb.linearVelocity = velocity;

            if (animator != null && !string.IsNullOrWhiteSpace(horizontalSpeedFloat))
            {
                animator.SetFloat(horizontalSpeedFloat, Mathf.Abs(velocity.x));
            }
        }

        #endregion

        // ------------------------------------ //
        // Debug Gizmos                         //
        // ------------------------------------ //
        #region Debug Gizmos

        public override void DrawGizmos()
        {
            base.DrawGizmos();
            if (!drawDebugGizmos || rb == null || groundCheck == null) return;

            bool isGrounded = false;
            if (rbCollider != null)
            {
                Vector2 boxCenter = rb.position + groundCheck.offset;
                Vector2 boxSize = groundCheck.scale;
                isGrounded = Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundLayer) != null;
            }

            Gizmos.color = isGrounded ? groundedColor : notGroundedColor;
            groundCheck.DrawGizmos(rb.position);

            Gizmos.color = velocityColor;
            Vector3 vel = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y, 0f);
            Gizmos.DrawLine(rb.position, rb.position + (Vector2)(vel * 0.2f));
        }

        #endregion

    }
}
