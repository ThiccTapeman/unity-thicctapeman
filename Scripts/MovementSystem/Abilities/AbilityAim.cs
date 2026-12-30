using UnityEngine;
using UnityEngine.InputSystem;

namespace ThiccTapeman.Movement
{
    internal static class AbilityAim
    {
        public static bool TryGetMouseDirection(Rigidbody2D body, Camera camera, out Vector2 direction)
        {
            direction = Vector2.zero;
            if (body == null || !TryGetMousePoint(body.transform.position, camera, out Vector3 point)) return false;
            direction = (Vector2)point - body.worldCenterOfMass;
            if (direction.sqrMagnitude < 0.000001f) return false;
            direction.Normalize();
            return true;
        }

        public static bool TryGetMousePoint(Vector3 planeOrigin, Camera camera, out Vector3 point)
        {
            point = default;
            if (Mouse.current == null) return false;
            if (camera == null) camera = Camera.main;
            if (camera == null) return false;
            Ray ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.forward, planeOrigin);
            if (!plane.Raycast(ray, out float distance)) return false;
            point = ray.GetPoint(distance);
            return true;
        }
    }
}
