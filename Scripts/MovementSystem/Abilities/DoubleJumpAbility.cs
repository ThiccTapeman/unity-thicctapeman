using ThiccTapeman.Input;
using UnityEngine;

namespace ThiccTapeman.Movement
{
    [CreateAssetMenu(menuName = "ThiccTapeman/Movement/Double Jump Ability")]
    public sealed class DoubleJumpAbility : MovementAbility
    {
        [SerializeField] private string jumpAction = "Jump";
        [SerializeField, Min(1)] private int extraJumps = 1;
        [Tooltip("Restore all extra jumps while supported by the ground. Off keeps charges until explicitly replenished. Coyote time, walls, and triggers do not refill jumps.")]
        [SerializeField] private bool replenishOnGround;
        [SerializeField, Min(0f)] private float jumpPower = 10f;
        [Tooltip("Also adds the current upward speed. Falling speed is always replaced.")]
        [SerializeField] private bool addUpwardMomentum;
        [Tooltip("Floor layers used if DefaultMovementAbility is absent or inactive, including for Replenish On Ground.")]
        [SerializeField] private LayerMask groundLayers = 1 << 9;
        [SerializeField, Range(0f, 1f)] private float minimumGroundNormal = 0.5f;

        public override int Priority => 10;
        public int RemainingJumps { get; private set; }
        private Rigidbody2D body;
        private InputItem jumpInput;
        private bool pressed;
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[32];

        public override void Initialize(InputManager inputManager, Rigidbody2D rb)
        {
            body = rb;
            jumpInput = inputManager != null ? inputManager.GetAction(actionMap, jumpAction) : null;
            pressed = false;
            RemainingJumps = Mathf.Max(1, extraJumps);
        }

        public override void Inputs() => pressed |= jumpInput != null && jumpInput.inputAction.WasPressedThisFrame();

        public override void FixedTick()
        {
            bool requested = pressed;
            pressed = false;
            if (body == null) return;
            var normalJump = Owner != null ? Owner.GetAbility<DefaultMovementAbility>() : null;
            bool useNormalGround = normalJump != null && normalJump.currentlyActive;
            bool grounded = useNormalGround ? normalJump.IsOnGround : IsOnGround();
            if (replenishOnGround && grounded) Replenish();
            if (!requested || RemainingJumps <= 0) return;
            if (useNormalGround)
            {
                if (normalJump.CanGroundJump) return;
                // Prevent the default ability's release cut from shortening this jump.
                normalJump.CancelJump();
            }
            else if (grounded) return;
            Vector2 velocity = body.linearVelocity;
            velocity.y = Mathf.Max(0f, jumpPower) + (addUpwardMomentum ? Mathf.Max(0f, velocity.y) : 0f);
            body.linearVelocity = velocity;
            RemainingJumps--;
            Owner?.NotifyJump();
        }

        public override void Replenish() => RemainingJumps = Mathf.Max(1, extraJumps);

        private bool IsOnGround()
        {
            // Physics contacts can linger for a step after an upward launch.
            if (body.linearVelocity.y > 0.01f) return false;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundLayers);
            int count = body.GetContacts(filter, contacts);
            for (int i = 0; i < count; i++)
                if (contacts[i].normal.y >= minimumGroundNormal) return true;
            return false;
        }

        public override void Suspend()
        {
            pressed = false;
            base.Suspend();
        }
    }
}
