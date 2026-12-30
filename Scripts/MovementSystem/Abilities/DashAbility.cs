using ThiccTapeman.Input;
using UnityEngine;

namespace ThiccTapeman.Movement
{
    [CreateAssetMenu(menuName = "ThiccTapeman/Movement/Dash Ability")]
    public sealed class DashAbility : MovementAbility
    {
        public enum DirectionMode { Movement, Mouse, Horizontal }

        [Header("Input")]
        [SerializeField] private string dashAction = "Sprint";
        [SerializeField] private string moveAction = "Move";
        [SerializeField] private DirectionMode directionMode;
        [SerializeField] private Camera aimCamera;
        [Header("Dash")]
        [SerializeField, Min(0.01f)] private float speed = 18f;
        [SerializeField, Min(0.01f)] private float dashDuration = 0.18f;
        [SerializeField, Min(0f)] private float cooldown = 0.3f;
        [SerializeField] private AnimationCurve speedOverTime = AnimationCurve.Linear(0f, 1f, 1f, 1f);
        [SerializeField] private bool disableGravity = true;
        [SerializeField, Range(0f, 1f)] private float exitSpeedMultiplier = 0.5f;
        [Tooltip("0 allows unlimited dashes after the cooldown. Otherwise only Replenish restores charges.")]
        [SerializeField, Min(0)] private int maxCharges;

        public override int Priority => 100;
        public int RemainingCharges { get; private set; }
        public event System.Action Started;
        private Rigidbody2D body;
        private InputItem dashInput, moveInput;
        private bool pressed, changedGravity;
        private float originalGravity, elapsed, cooldownLeft;
        private Vector2 direction, movement;
        private float facing = 1f;

        public override void Initialize(InputManager inputManager, Rigidbody2D rb)
        {
            body = rb;
            dashInput = inputManager != null ? inputManager.GetAction(actionMap, dashAction) : null;
            moveInput = inputManager != null ? inputManager.GetAction(actionMap, moveAction) : null;
            isPerforming = pressed = changedGravity = false;
            cooldownLeft = 0f;
            facing = 1f;
            RemainingCharges = Mathf.Max(0, maxCharges);
        }

        public override void Inputs()
        {
            pressed |= dashInput != null && dashInput.inputAction.WasPressedThisFrame();
            movement = moveInput != null ? moveInput.ReadValue<Vector2>() : Vector2.zero;
            if (Mathf.Abs(movement.x) > 0.01f) facing = Mathf.Sign(movement.x);
        }

        public override void FixedTick()
        {
            cooldownLeft = Mathf.Max(0f, cooldownLeft - Time.fixedDeltaTime);
            bool requested = pressed;
            pressed = false;
            if (body == null) return;
            if (!isPerforming && requested && cooldownLeft <= 0f && (maxCharges == 0 || RemainingCharges > 0))
            {
                if (directionMode == DirectionMode.Mouse)
                {
                    if (!AbilityAim.TryGetMouseDirection(body, aimCamera, out direction)) return;
                }
                else direction = directionMode == DirectionMode.Horizontal || movement.sqrMagnitude < 0.01f
                    ? new Vector2(facing, 0f) : movement.normalized;

                Owner?.InterruptOthers(this);
                elapsed = 0f;
                isPerforming = true;
                if (maxCharges > 0) RemainingCharges--;
                if (disableGravity)
                {
                    originalGravity = body.gravityScale;
                    body.gravityScale = 0f;
                    changedGravity = true;
                }
                Started?.Invoke();
            }
            if (!isPerforming) return;
            if (elapsed >= Mathf.Max(0.01f, dashDuration))
            {
                body.linearVelocity *= Mathf.Clamp01(exitSpeedMultiplier);
                Suspend();
                return;
            }
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, dashDuration));
            float factor = speedOverTime != null ? Mathf.Max(0f, speedOverTime.Evaluate(t)) : 1f;
            body.linearVelocity = direction * (Mathf.Max(0f, speed) * factor);
            elapsed += Time.fixedDeltaTime;
        }

        public override void Suspend()
        {
            if (changedGravity && body != null) body.gravityScale = originalGravity;
            changedGravity = false;
            if (isPerforming) cooldownLeft = Mathf.Max(0f, cooldown);
            pressed = false;
            base.Suspend();
        }

        public override void Replenish()
        {
            RemainingCharges = Mathf.Max(0, maxCharges);
            cooldownLeft = 0f;
        }
    }
}
