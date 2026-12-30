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
            [Tooltip("World-space offset of the foot check from the Rigidbody2D position.")]
            public Vector2 offset;
            [Tooltip("Width and height of the foot overlap box in world units. Floor contact with an upward normal is also required.")]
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
        [Tooltip("Vector2 movement action in Action Map. X steers; negative Y requests fast fall when enabled.")]
        [SerializeField] private string moveAction = "Move";
        [Tooltip("Button action in Action Map. A new press requests a jump; holding never automatically repeats a jump.")]
        [SerializeField] private string jumpAction = "Jump";

        #endregion

        // ------------------------------------ //
        // Movement And Ground Checks           //
        // ------------------------------------ //
        #region Movement And Ground Checks

        [Header("Horizontal Speed")]
        [Tooltip("Solid layers that can support the player. Trigger colliders never count as ground.")]
        [SerializeField] private LayerMask groundLayer;
        [Tooltip("Full-input horizontal speed in world units/second on the ground.")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [Tooltip("Multiplies Move Speed while airborne. 1 uses the same speed as on the ground.")]
        [SerializeField, Min(0f)] private float airSpeedMultiplier = 1f;
        [Tooltip("Horizontal inputs at or below this magnitude are treated as zero. Increase to suppress stick drift.")]
        [SerializeField, Range(0f, 0.99f)] private float inputDeadZone = 0.01f;
        [Tooltip("Preserve faster same-direction launch/dash momentum while steering. Opposite input still brakes, and releasing input still uses deceleration.")]
        [SerializeField] private bool preserveOverspeedMomentum;

        [Header("Horizontal Acceleration / Braking")]
        [Tooltip("Ground acceleration toward input speed, in world units/second squared. 0 snaps immediately (original behavior).")]
        [SerializeField, Min(0f)] private float groundAcceleration;
        [Tooltip("Air acceleration toward input speed, in world units/second squared. 0 snaps immediately. Lower positive values give weaker air steering.")]
        [SerializeField, Min(0f)] private float airAcceleration;
        [Tooltip("Multiplies positive Ground Acceleration when input opposes current motion. Higher values turn more sharply; 0 prevents braking by reversal.")]
        [SerializeField, Min(0f)] private float groundTurnMultiplier = 1f;
        [Tooltip("Multiplies positive Air Acceleration while reversing direction. Does not affect instant steering when Air Acceleration is 0.")]
        [SerializeField, Min(0f)] private float airTurnMultiplier = 1f;
        [Tooltip("Ground braking with no horizontal input, in world units/second squared. 0 keeps sliding.")]
        [SerializeField, Min(0f)] private float groundDecel = 5f;
        [Tooltip("Air braking with no horizontal input, in world units/second squared. 0 preserves airborne momentum.")]
        [SerializeField, Min(0f)] private float airDecel = 5f;

        [Header("Jump Launch / Forgiveness")]
        [Tooltip("Initial upward velocity in world units/second. Used unless Use Jump Height is enabled.")]
        [SerializeField, Min(0f)] private float jumpPower = 10f;
        [Tooltip("Calculate launch velocity from Jump Height and rising gravity. Apex/release gravity can change the final measured height.")]
        [SerializeField] private bool useJumpHeight;
        [Tooltip("Desired jump height in world units with constant rising gravity: velocity = sqrt(2 * gravity * height). Zero gravity falls back to Jump Power.")]
        [SerializeField, Min(0f)] private float jumpHeight = 2f;
        [Tooltip("Remaining upward speed after release/hold timeout. Lower values give shorter taps; 1 keeps velocity unchanged, while Released Jump Gravity can still apply.")]
        [SerializeField, Range(0f, 1f)] private float jumpReleaseMultiplier = 0.5f;
        [FormerlySerializedAs("cayoteTime")]
        [Tooltip("Seconds after leaving a floor during which the normal jump remains available. Jumping or an external launch consumes this grace period.")]
        [SerializeField, Min(0f)] private float coyoteTime = 0.2f;
        [Tooltip("Seconds to remember a new Jump press before landing. 0 allows only the next physics tick. Each press is consumed once.")]
        [SerializeField, Min(0f)] private float jumpBufferTime;
        [Tooltip("Maximum seconds a normal jump may keep rising without its release cut, even while held. 0 allows an unlimited hold until the apex.")]
        [SerializeField, Min(0f)] private float maximumJumpHoldTime;

        [Header("Gravity")]
        [Tooltip("Use Base Gravity Scale instead of the Rigidbody2D gravity scale captured when this ability takes control. Suspension restores that original value.")]
        [SerializeField] private bool overrideGravity;
        [Tooltip("Base multiplier of Physics2D.gravity when Override Gravity is enabled. 0 disables gravity; this system assumes downward world gravity.")]
        [SerializeField, Min(0f)] private float baseGravityScale = 1f;
        [Tooltip("Base gravity multiplier while moving upward. Applies to normal jumps and other upward launches when normal movement controls the body.")]
        [SerializeField, Min(0f)] private float jumpGravityMultiplier = 1f;
        [Tooltip("Base gravity multiplier while falling. Values above Jump Gravity make descents quicker without increasing launch speed.")]
        [SerializeField, Min(0f)] private float fallGravityMultiplier = 1f;
        [Tooltip("Base gravity multiplier while still rising after this normal jump was cut by release/hold timeout. Other abilities keep their launch velocity.")]
        [SerializeField, Min(0f)] private float releasedJumpGravityMultiplier = 1f;
        [Tooltip("Maximum downward speed in world units/second. 0 leaves falling speed unlimited. Applied only while this ability controls movement.")]
        [SerializeField, Min(0f)] private float maxFallSpeed;
        [Tooltip("Maximum upward speed in world units/second, including external launches during normal control. 0 disables this limit.")]
        [SerializeField, Min(0f)] private float maxRiseSpeed;

        [Header("Apex Feel")]
        [Tooltip("Absolute vertical speed below which apex settings apply while airborne. 0 disables the apex window.")]
        [SerializeField, Min(0f)] private float apexSpeedThreshold = 1f;
        [Tooltip("Additional gravity multiplier in the apex window. Below 1 creates hang time; 0 can hold the apex indefinitely until another force acts.")]
        [SerializeField, Min(0f)] private float apexGravityMultiplier = 1f;
        [Tooltip("Additional horizontal target-speed multiplier in the apex window. Use a little above 1 to make mid-jump positioning quicker.")]
        [SerializeField, Min(0f)] private float apexSpeedMultiplier = 1f;

        [Header("Fast Fall")]
        [Tooltip("Holding negative Move Y requests faster falling. Your Move action must have a Down binding.")]
        [SerializeField] private bool enableFastFall;
        [Tooltip("Negative vertical input magnitude required for fast fall. 0.5 means pushing down more than halfway.")]
        [SerializeField, Range(0.01f, 1f)] private float fastFallInputThreshold = 0.5f;
        [Tooltip("Allow Down to cancel upward velocity and begin fast fall during a jump. Off: fast fall starts only while already descending.")]
        [SerializeField] private bool fastFallCancelsRise;
        [Tooltip("Base gravity multiplier during fast fall, replacing Fall Gravity. Apex hang time is skipped during fast fall.")]
        [SerializeField, Min(0f)] private float fastFallGravityMultiplier = 2f;
        [Tooltip("Downward speed limit during fast fall. 0 uses Max Fall Speed (which can also be unlimited).")]
        [SerializeField, Min(0f)] private float fastFallMaxSpeed;

        [Header("Contact / Ground Feel")]
        [Tooltip("Minimum upward contact normal to count as a floor. 0.5 allows roughly 60-degree slopes; 1 requires a flat floor.")]
        [SerializeField, Range(0.01f, 1f)] private float minimumGroundNormal = 0.5f;
        [Tooltip("Minimum horizontal wall-normal magnitude at which movement stops pushing into the wall, preventing friction from holding the player up.")]
        [SerializeField, Range(0.5f, 1f)] private float wallNormalThreshold = 0.9f;
        [Tooltip("Small upward speed still allowed for grounded detection. Keep near zero to avoid treating a rising jump as grounded.")]
        [SerializeField, Min(0f)] private float groundedUpwardTolerance = 0.01f;
        [Tooltip("Downward velocity to maintain while grounded and not jumping. 0 keeps the normal collision response; a small positive value helps maintain floor contact.")]
        [SerializeField, Min(0f)] private float groundStickSpeed;
        [Tooltip("Cancel this jump's hold/cut state when its upward movement touches a ceiling.")]
        [SerializeField] private bool cancelJumpOnCeiling = true;
        [Tooltip("Foot overlap box in world units. A matching upward floor contact is required in addition to this box.")]
        [SerializeField] private CheckArea groundCheck = new CheckArea
        {
            offset = new Vector2(0f, -0.5f),
            scale = new Vector2(0.8f, 0.12f)
        };

        #endregion

        // ------------------------------------ //
        // Animation And Debug Settings         //
        // ------------------------------------ //
        #region Animation And Debug Settings

        [Header("Debug")]
        [Tooltip("Draw the ground-check box and velocity line on the player in Scene view.")]
        [SerializeField] private bool drawDebugGizmos = true;
        [Tooltip("Ground-check box color when supported by a floor.")]
        [SerializeField] private Color groundedColor = Color.green;
        [Tooltip("Ground-check box color while unsupported.")]
        [SerializeField] private Color notGroundedColor = Color.red;
        [Tooltip("Color of the current velocity line.")]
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
        private Vector2 moveVector;
        private bool jumpPressed;
        private bool jumpHeld;
        private bool variableJumpActive;
        private float coyoteRemaining, jumpBufferRemaining, jumpHoldElapsed;
        private bool jumpWasCut, gravityApplied, fastFalling;
        private float originalGravityScale;
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[32];
        private readonly Collider2D[] groundOverlaps = new Collider2D[16];
        private ContactFilter2D groundFilter;

        /// <summary>Current floor support, excluding coyote time and upward launches.</summary>
        public bool IsOnGround => rb != null && rb.linearVelocity.y <= groundedUpwardTolerance && IsGrounded();

        /// <summary>Includes floor contact and the same coyote window as the normal jump.</summary>
        public bool CanGroundJump => rb != null && (IsOnGround || coyoteRemaining > 0f);

        public override void Suspend()
        {
            base.Suspend();
            moveVector = Vector2.zero;
            jumpHeld = false;
            CancelJump();
            if (gravityApplied && rb != null) rb.gravityScale = originalGravityScale;
            gravityApplied = false;
            fastFalling = false;
        }

        /// <summary>For an external launch; keeps this frame's horizontal steering.</summary>
        public void CancelJump()
        {
            jumpPressed = false;
            variableJumpActive = false;
            jumpWasCut = false;
            coyoteRemaining = jumpBufferRemaining = jumpHoldElapsed = 0f;
        }

        #endregion

        // ------------------------------------ //
        // Initialization                       //
        // ------------------------------------ //
        #region Initialization

        public override void Initialize(InputManager inputManager, Rigidbody2D rb)
        {
            this.rb = rb;
            jumpPressed = false;
            jumpHeld = false;
            variableJumpActive = false;
            coyoteRemaining = jumpBufferRemaining = jumpHoldElapsed = 0f;
            jumpWasCut = gravityApplied = fastFalling = false;
            originalGravityScale = rb != null ? rb.gravityScale : 1f;
            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(groundLayer);
            if (rb != null)
            {
                rbCollider = rb.GetComponent<Collider2D>();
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
            // Latch presses until the next physics tick, including a tap that is
            // pressed and released between two FixedUpdates.
            jumpPressed |= jumpInput != null && jumpInput.inputAction.WasPressedThisFrame();
            jumpHeld = jumpInput != null && jumpInput.inputAction.IsPressed();
        }

        public override void FixedTick()
        {
            bool pressedThisTick = jumpPressed;
            jumpPressed = false;
            if (rb == null) return;
            float delta = Time.fixedDeltaTime;
            if (pressedThisTick) jumpBufferRemaining = Mathf.Max(0f, jumpBufferTime);

            // Read continuous steering here so a burst ending between Update and
            // FixedUpdate resumes with current input, rather than a cleared vector.
            moveVector = moveInput != null ? moveInput.ReadValue<Vector2>() : Vector2.zero;
            Vector2 velocity = rb.linearVelocity;
            bool isGrounded = velocity.y <= Mathf.Max(0f, groundedUpwardTolerance) && IsGrounded();
            bool nearApex = !isGrounded && apexSpeedThreshold > 0f && Mathf.Abs(velocity.y) < apexSpeedThreshold;
            float horizontal = Mathf.Abs(moveVector.x) > inputDeadZone ? Mathf.Clamp(moveVector.x, -1f, 1f) : 0f;
            float targetSpeed = horizontal * Mathf.Max(0f, moveSpeed)
                * (isGrounded ? 1f : Mathf.Max(0f, airSpeedMultiplier))
                * (nearApex ? Mathf.Max(0f, apexSpeedMultiplier) : 1f);

            if (horizontal != 0f)
            {
                bool keepMomentum = preserveOverspeedMomentum && velocity.x * targetSpeed > 0f
                    && Mathf.Abs(velocity.x) > Mathf.Abs(targetSpeed);
                if (!keepMomentum)
                {
                    float acceleration = isGrounded ? groundAcceleration : airAcceleration;
                    if (acceleration <= 0f) velocity.x = targetSpeed;
                    else
                    {
                        if (velocity.x * targetSpeed < 0f)
                            acceleration *= Mathf.Max(0f, isGrounded ? groundTurnMultiplier : airTurnMultiplier);
                        velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, acceleration * delta);
                    }
                }
            }
            else
            {
                float decel = isGrounded ? groundDecel : airDecel;
                velocity.x = Mathf.MoveTowards(velocity.x, 0f, Mathf.Max(0f, decel) * delta);
            }

            // Re-applying horizontal speed into a wall produces a normal impulse
            // every step, letting friction hold the player in the air. Stop only
            // the component pushing into a near-vertical wall, on either side.
            // Upward and downward velocity remain free, as does moving away.
            int contactCount = rb.GetContacts(contacts);
            bool hitCeiling = false;
            for (int i = 0; i < contactCount; i++)
            {
                Vector2 normal = contacts[i].normal;
                hitCeiling |= normal.y <= -0.5f;
                if (Mathf.Abs(normal.x) >= wallNormalThreshold && velocity.x * normal.x < 0f)
                {
                    velocity.x = 0f;
                }
            }

            if (isGrounded)
            {
                coyoteRemaining = Mathf.Max(0f, coyoteTime);
                variableJumpActive = false;
                jumpWasCut = false;
            }
            else coyoteRemaining = Mathf.Max(0f, coyoteRemaining - delta);

            bool jumped = (pressedThisTick || jumpBufferRemaining > 0f) && (isGrounded || coyoteRemaining > 0f);
            if (jumped)
            {
                float gravity = Mathf.Abs(Physics2D.gravity.y) * GravityBase * Mathf.Max(0f, jumpGravityMultiplier);
                velocity.y = useJumpHeight && gravity > 0.00001f
                    ? Mathf.Sqrt(2f * gravity * Mathf.Max(0f, jumpHeight)) : Mathf.Max(0f, jumpPower);
                coyoteRemaining = jumpBufferRemaining = jumpHoldElapsed = 0f;
                jumpWasCut = false;
                variableJumpActive = true;
                isGrounded = false;
            }

            if (variableJumpActive)
            {
                jumpHoldElapsed += delta;
                if (velocity.y <= 0f)
                    variableJumpActive = false;
                else if (!jumpHeld || (maximumJumpHoldTime > 0f && jumpHoldElapsed >= maximumJumpHoldTime))
                {
                    // Cut once on release, never repeatedly or during a fall.
                    velocity.y *= Mathf.Clamp01(jumpReleaseMultiplier);
                    variableJumpActive = false;
                    jumpWasCut = true;
                }
            }

            if (cancelJumpOnCeiling && hitCeiling && !jumped)
            {
                velocity.y = Mathf.Min(0f, velocity.y);
                variableJumpActive = false;
                jumpWasCut = false;
            }
            if (isGrounded && !jumped && groundStickSpeed > 0f) velocity.y = -groundStickSpeed;
            fastFalling = enableFastFall && !isGrounded && moveVector.y <= -fastFallInputThreshold
                && (velocity.y <= 0f || fastFallCancelsRise);
            if (fastFalling && fastFallCancelsRise && velocity.y > 0f)
            {
                velocity.y = 0f;
                variableJumpActive = false;
            }
            ApplyGravity(velocity.y, isGrounded);
            jumpBufferRemaining = Mathf.Max(0f, jumpBufferRemaining - delta);

            rb.linearVelocity = velocity;
            if (jumped) Owner?.NotifyJump();
        }

        private float GravityBase => Mathf.Max(0f, overrideGravity ? baseGravityScale
            : gravityApplied ? originalGravityScale : rb != null ? rb.gravityScale : originalGravityScale);

        private void ApplyGravity(float verticalSpeed, bool grounded)
        {
            if (!gravityApplied)
            {
                originalGravityScale = rb.gravityScale;
                gravityApplied = true;
            }
            float multiplier = grounded ? 1f : fastFalling ? fastFallGravityMultiplier
                : verticalSpeed < 0f ? fallGravityMultiplier
                : jumpWasCut ? releasedJumpGravityMultiplier : jumpGravityMultiplier;
            if (!grounded && !fastFalling && apexSpeedThreshold > 0f && Mathf.Abs(verticalSpeed) < apexSpeedThreshold)
                multiplier *= Mathf.Max(0f, apexGravityMultiplier);
            rb.gravityScale = GravityBase * Mathf.Max(0f, multiplier);
        }

        public override void AfterFixedTick()
        {
            if (rb == null || !gravityApplied) return; // A dash/bounce may have suspended normal movement.
            Vector2 velocity = rb.linearVelocity;
            float fallLimit = fastFalling && fastFallMaxSpeed > 0f ? fastFallMaxSpeed : maxFallSpeed;
            // Account for Unity's gravity integration in the upcoming simulation,
            // so terminal speed does not overshoot by one gravity step.
            float gravityStep = Physics2D.gravity.y * rb.gravityScale * Time.fixedDeltaTime;
            if (fallLimit > 0f && velocity.y + gravityStep < -fallLimit)
                velocity.y = -fallLimit - gravityStep;
            if (maxRiseSpeed > 0f) velocity.y = Mathf.Min(velocity.y, maxRiseSpeed);
            rb.linearVelocity = velocity;
        }

        private bool IsGrounded()
        {
            if (rb == null || rbCollider == null || groundCheck == null) return false;

            Vector2 center = rb.position + groundCheck.offset;
            int overlapCount = Physics2D.OverlapBox(center, groundCheck.scale, 0f, groundFilter, groundOverlaps);
            int count = rb.GetContacts(groundFilter, contacts);
            for (int i = 0; i < count; i++)
            {
                // A wall inside the foot box is not a floor. Require upward
                // support from the same solid collider that overlaps the foot box.
                if (contacts[i].normal.y < minimumGroundNormal) continue;
                for (int j = 0; j < overlapCount; j++)
                {
                    Collider2D ground = groundOverlaps[j];
                    if (ground.attachedRigidbody != rb
                        && (contacts[i].collider == ground || contacts[i].otherCollider == ground))
                        return true;
                }
            }

            return false;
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

            bool isGrounded = rb.linearVelocity.y <= groundedUpwardTolerance && IsGrounded();

            Gizmos.color = isGrounded ? groundedColor : notGroundedColor;
            groundCheck.DrawGizmos(rb.position);

            Gizmos.color = velocityColor;
            Vector3 vel = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y, 0f);
            Gizmos.DrawLine(rb.position, rb.position + (Vector2)(vel * 0.2f));
        }

        #endregion

    }
}
