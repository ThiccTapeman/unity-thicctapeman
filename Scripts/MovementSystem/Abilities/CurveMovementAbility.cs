using System.Collections.Generic;
using ThiccTapeman.Input;
using UnityEngine;
using UnityEngine.Serialization;

namespace ThiccTapeman.Movement
{
    [CreateAssetMenu(menuName = "ThiccTapeman/Movement/Curve Movement Ability")]
    public class CurveMovementAbility : MovementAbility
    {
        // ------------------------------------ //
        // Input Configuration                  //
        // ------------------------------------ //
        #region Input Configuration

        [Header("Actions")]
        [SerializeField] private string moveAction = "Move";
        [SerializeField] private string jumpAction = "Jump";

        #endregion

        // ------------------------------------ //
        // Curve And Movement Settings          //
        // ------------------------------------ //
        #region Curve And Movement Settings

        [Header("Curve")]
        [SerializeField] private CurvePath curvePath;
        [SerializeField] private bool loop;
        [SerializeField] private bool useOwnerAsSpace = true;
        [SerializeField] private Transform curveSpace;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private bool rotateToCurve = true;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float rotationYawOffset = -90f;
        [SerializeField] private bool useCameraRelativeInput = true;
        [SerializeField] private Transform inputReference;
        [SerializeField] private bool clampToCurve = true;
        [SerializeField] private bool syncDistanceWhenBlocked = true;
        [SerializeField] private float blockedVelocityThreshold = 0.05f;

        #endregion

        // ------------------------------------ //
        // Jump And Physics Settings            //
        // ------------------------------------ //
        #region Jump And Physics Settings

        [Header("Jump")]
        [SerializeField] private float jumpPower = 10f;
        [FormerlySerializedAs("cayoteTime")]
        [SerializeField] private float coyoteTime = 0.2f;
        [Header("Rigidbody 3D")]
        [SerializeField] private bool disableRigidbodyGravity = false;
        [SerializeField] private bool forceDisableKinematic = true;
        [SerializeField] private bool forceUnfreezeYForGravity = true;

        #endregion

        // ------------------------------------ //
        // Ground Check Settings                //
        // ------------------------------------ //
        #region Ground Check Settings

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private Vector3 groundCheckOffset = new Vector3(0f, -0.5f, 0f);
        [SerializeField] private float groundCheckRadius = 0.2f;
        [SerializeField] private float groundCheckDistance = 0.1f;

        #endregion

        // ------------------------------------ //
        // Runtime State                        //
        // ------------------------------------ //
        #region Runtime State

        private InputItem moveInput;
        private InputItem jumpInput;
        private Rigidbody2D rb;
        private Rigidbody rb3d;
        private bool cachedUseGravity;
        private Collider2D rbCollider;
        private Collider rb3dCollider;
        private Vector2 moveVector;
        private bool jumpPressed;

        private float distance;
        private float lastGroundedTime = float.NegativeInfinity;
        private Vector3 lastPlanarDir3D = Vector3.right;
        private Vector2 lastPlanarDir2D = Vector2.right;

        private List<Vector3> cachedPoints;
        private List<float> cachedLengths;
        private float curveLength;

        #endregion

        // ------------------------------------ //
        // Initialization                       //
        // ------------------------------------ //
        #region Initialization

        public override void Initialize(InputManager inputManager, Rigidbody2D rb)
        {
            this.rb = rb;
            if (rb == null)
            {
                rb3d = null;
            }
            else
            {
                rbCollider = rb.GetComponent<Collider2D>();
            }
            if (curvePath == null && rb != null)
            {
                curvePath = rb.GetComponent<CurvePath>();
            }
            if (inputManager != null)
            {
                moveInput = inputManager.GetAction(actionMap, moveAction);
                jumpInput = inputManager.GetAction(actionMap, jumpAction);
            }

            BuildCache();
            SnapToCurve();
        }

        public override void Initialize(InputManager inputManager, Rigidbody rb)
        {
            this.rb3d = rb;
            if (rb == null)
            {
                rb3d = null;
            }
            else if (disableRigidbodyGravity)
            {
                cachedUseGravity = rb3d.useGravity;
                rb3d.useGravity = false;
            }
            else
            {
                rb3d.useGravity = true;
                if (forceDisableKinematic && rb3d.isKinematic)
                {
                    rb3d.isKinematic = false;
                }
                if (forceUnfreezeYForGravity && (rb3d.constraints & RigidbodyConstraints.FreezePositionY) != 0)
                {
                    rb3d.constraints &= ~RigidbodyConstraints.FreezePositionY;
                }
            }
            if (rb3d != null)
            {
                rb3dCollider = rb3d.GetComponent<Collider>();
            }
            if (curvePath == null && rb3d != null)
            {
                curvePath = rb3d.GetComponent<CurvePath>();
            }
            if (inputManager != null)
            {
                moveInput = inputManager.GetAction(actionMap, moveAction);
                jumpInput = inputManager.GetAction(actionMap, jumpAction);
            }

            BuildCache();
            SnapToCurve();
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
            if ((rb == null && rb3d == null) || curvePath == null || curvePath.curve == null || cachedPoints == null || cachedPoints.Count < 2) return;

            float dt = Time.deltaTime;
            distance += moveVector.x * moveSpeed * dt;
            distance = WrapDistance(distance);

            bool grounded = IsGrounded();
            if (grounded)
            {
                lastGroundedTime = Time.time;
            }

            if (jumpPressed && Time.time - lastGroundedTime <= coyoteTime)
            {
                ApplyJump();
                lastGroundedTime = -999f;
            }

            Vector3 curvePoint = GetPointAtDistance(distance);
            if (clampToCurve)
            {
                if (rb != null)
                {
                    rb.position = new Vector2(curvePoint.x, rb.position.y);
                }
                else if (rb3d != null)
                {
                    rb3d.position = new Vector3(curvePoint.x, rb3d.position.y, curvePoint.z);
                }
            }

            Vector3 tangent = GetTangentAtDistance(distance);
            Vector3 planar3D = new Vector3(tangent.x, 0f, tangent.z);
            if (planar3D.sqrMagnitude < 0.0001f) planar3D = lastPlanarDir3D;
            else planar3D.Normalize();

            Vector2 planar2D = new Vector2(tangent.x, 0f);
            if (planar2D.sqrMagnitude < 0.0001f) planar2D = lastPlanarDir2D;
            else planar2D.Normalize();

            float speed = moveVector.x * moveSpeed;
            float directionSign = 1f;
            if (useCameraRelativeInput)
            {
                Transform reference = inputReference != null
                    ? inputReference
                    : (rb3d != null ? rb3d.transform : (rb != null ? rb.transform : null));
                if (reference == null && Camera.main != null)
                {
                    reference = Camera.main.transform;
                }
                if (reference != null)
                {
                    Vector3 right = reference.right;
                    right.y = 0f;
                    if (right.sqrMagnitude > 0.0001f)
                    {
                        right.Normalize();
                        float dot = Vector3.Dot(planar3D, right);
                        directionSign = Mathf.Abs(dot) > 0.001f ? Mathf.Sign(dot) : 1f;
                    }
                }
            }

            if (syncDistanceWhenBlocked && Mathf.Abs(moveVector.x) > 0.01f)
            {
                float planarSpeed = 0f;
                if (rb != null)
                {
                    planarSpeed = Mathf.Abs(Vector2.Dot(rb.linearVelocity, planar2D));
                }
                else if (rb3d != null)
                {
                    Vector3 planarVel3D = new Vector3(rb3d.linearVelocity.x, 0f, rb3d.linearVelocity.z);
                    planarSpeed = Mathf.Abs(Vector3.Dot(planarVel3D, planar3D));
                }

                if (planarSpeed < blockedVelocityThreshold)
                {
                    distance = FindClosestDistanceOnCurve(GetCurrentPosition());
                }
            }
            if (rb != null)
            {
                Vector2 velocity = rb.linearVelocity;
                velocity.x = planar2D.x * speed * directionSign;
                rb.linearVelocity = velocity;
                lastPlanarDir2D = planar2D;

                if (rotateToCurve && Mathf.Abs(planar2D.x) > 0.001f)
                {
                    float targetYaw = planar2D.x >= 0f ? 0f : 180f;
                    rb.rotation = Mathf.LerpAngle(rb.rotation, targetYaw, rotationSpeed * Time.deltaTime);
                }
            }
            else if (rb3d != null)
            {
                Vector3 velocity = rb3d.linearVelocity;
                velocity.x = planar3D.x * speed * directionSign;
                velocity.z = planar3D.z * speed * directionSign;
                rb3d.linearVelocity = velocity;
                lastPlanarDir3D = planar3D;

                if (rotateToCurve && planar3D.sqrMagnitude > 0.001f)
                {
                    Quaternion target = Quaternion.LookRotation(planar3D, Vector3.up) * Quaternion.Euler(0f, rotationYawOffset, 0f);
                    rb3d.rotation = Quaternion.Slerp(rb3d.rotation, target, rotationSpeed * Time.deltaTime);
                }
            }
        }

        #endregion

        // ------------------------------------ //
        // Debug Gizmos                         //
        // ------------------------------------ //
        #region Debug Gizmos

        public override void DrawGizmos()
        {
            if (curvePath == null || curvePath.curve == null || !curvePath.curve.show) return;

            var points = cachedPoints;
            if (points == null || points.Count < 2)
            {
                points = curvePath.curve.GetSampledPoints(GetSpaceTransform());
            }

            if (points == null || points.Count < 2) return;

            Gizmos.color = Color.cyan;
            for (int i = 1; i < points.Count; i++)
            {
                Gizmos.DrawLine(points[i - 1], points[i]);
            }
        }

        #endregion

        // ------------------------------------ //
        // Curve Cache And Sampling             //
        // ------------------------------------ //
        #region Curve Cache And Sampling

        private void BuildCache()
        {
            if (curvePath == null || curvePath.curve == null || (rb == null && rb3d == null)) return;
            cachedPoints = curvePath.curve.GetSampledPoints(GetSpaceTransform());
            cachedLengths = new List<float>(cachedPoints.Count);

            curveLength = 0f;
            cachedLengths.Add(0f);
            for (int i = 1; i < cachedPoints.Count; i++)
            {
                curveLength += Vector3.Distance(cachedPoints[i - 1], cachedPoints[i]);
                cachedLengths.Add(curveLength);
            }
        }

        private void SnapToCurve()
        {
            if ((rb == null && rb3d == null) || cachedPoints == null || cachedPoints.Count == 0) return;
            distance = FindClosestDistanceOnCurve(GetCurrentPosition());
        }

        private float WrapDistance(float d)
        {
            if (curveLength <= 0f) return 0f;
            bool shouldLoop = loop || (curvePath != null && curvePath.curve != null && curvePath.curve.closed);
            if (shouldLoop)
            {
                if (d < 0f) d += curveLength;
                if (d > curveLength) d -= curveLength;
                return d;
            }

            return Mathf.Clamp(d, 0f, curveLength);
        }

        private Vector3 GetPointAtDistance(float d)
        {
            if (cachedPoints == null || cachedPoints.Count == 0) return Vector3.zero;

            d = Mathf.Clamp(d, 0f, curveLength);
            for (int i = 1; i < cachedLengths.Count; i++)
            {
                float prev = cachedLengths[i - 1];
                float next = cachedLengths[i];
                if (d <= next)
                {
                    float t = Mathf.Approximately(next, prev) ? 0f : (d - prev) / (next - prev);
                    return Vector3.Lerp(cachedPoints[i - 1], cachedPoints[i], t);
                }
            }

            return cachedPoints[^1];
        }

        private void SyncDistanceToCurrentPosition()
        {
            distance = FindClosestDistanceOnCurve(GetCurrentPosition());
        }

        private Vector3 GetCurrentPosition()
        {
            if (rb != null) return rb.transform.position;
            if (rb3d != null) return rb3d.transform.position;
            return Vector3.zero;
        }

        private float FindClosestDistanceOnCurve(Vector3 position)
        {
            if (cachedPoints == null || cachedPoints.Count == 0) return 0f;

            float bestDist = float.MaxValue;
            int bestIndex = 0;

            for (int i = 0; i < cachedPoints.Count; i++)
            {
                Vector3 p = cachedPoints[i];
                float dx = position.x - p.x;
                float dz = (rb3d != null) ? (position.z - p.z) : 0f;
                float dy = (rb != null) ? (position.y - p.y) : 0f;
                float d = rb3d != null ? dx * dx + dz * dz : dx * dx + dy * dy;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIndex = i;
                }
            }

            return cachedLengths[bestIndex];
        }

        private Vector3 GetTangentAtDistance(float d)
        {
            float eps = Mathf.Max(0.01f, curveLength * 0.002f);
            float d0 = WrapDistance(d - eps);
            float d1 = WrapDistance(d + eps);
            Vector3 p0 = GetPointAtDistance(d0);
            Vector3 p1 = GetPointAtDistance(d1);
            Vector3 dir = p1 - p0;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
        }

        #endregion

        // ------------------------------------ //
        // Ground Checks And Jumping            //
        // ------------------------------------ //
        #region Ground Checks And Jumping

        private bool IsGrounded()
        {
            LayerMask mask = groundLayer == 0 ? ~0 : groundLayer;
            if (rb != null)
            {
                Vector2 origin = rb.position + (Vector2)groundCheckOffset;
                if (rbCollider != null)
                {
                    origin = rbCollider.bounds.center + (Vector3)groundCheckOffset;
                }
                return Physics2D.OverlapCircle(origin, groundCheckRadius, mask) != null;
            }

            if (rb3d != null)
            {
                Vector3 origin = rb3d.position + groundCheckOffset;
                if (rb3dCollider != null)
                {
                    origin = rb3dCollider.bounds.center + groundCheckOffset;
                }
                return Physics.SphereCast(origin, groundCheckRadius, Vector3.down, out _, groundCheckDistance, mask);
            }

            return false;
        }

        private void ApplyJump()
        {
            if (rb != null)
            {
                Vector2 velocity = rb.linearVelocity;
                velocity.y = jumpPower;
                rb.linearVelocity = velocity;
                return;
            }

            if (rb3d != null)
            {
                Vector3 velocity = rb3d.linearVelocity;
                velocity.y = jumpPower;
                rb3d.linearVelocity = velocity;
            }
        }

        #endregion

        // ------------------------------------ //
        // Coordinate Space                     //
        // ------------------------------------ //
        #region Coordinate Space

        private Transform GetSpaceTransform()
        {
            if (curvePath != null && curvePath.worldSpace) return null;
            if (useOwnerAsSpace && rb != null) return rb.transform;
            if (useOwnerAsSpace && rb3d != null) return rb3d.transform;
            return curveSpace;
        }

        #endregion

    }
}
