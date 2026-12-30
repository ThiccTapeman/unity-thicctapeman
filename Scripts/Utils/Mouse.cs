using UnityEngine.InputSystem;
using UnityEngine;
using camera = UnityEngine.Camera;

namespace ThiccTapeman.Utils
{
    public static class MouseUtils
    {

        // ---------------------------------------------------- //
        // Getting the mouse world position                     //
        // ---------------------------------------------------- //
        public static Vector3 GetMouseWorldPosition()
        {
            return GetMouseWorldPosition(Physics.DefaultRaycastLayers);
        }

        public static Vector3 GetMouseWorldPosition(LayerMask mask)
        {
            if (Mouse.current == null) return Vector3.zero;
            return GetScreenToWorldPosition(Mouse.current.position.ReadValue(), camera.main, mask);
        }

        public static Vector3 GetScreenToWorldPosition(Vector2 screenPos, camera camera, LayerMask mask)
        {
            if (camera == null) return Vector3.zero;
            if (Physics.Raycast(camera.ScreenPointToRay(screenPos), out RaycastHit hit, 1000f, mask))
            {
                return hit.point;
            }

            return Vector3.zero;
        }
    }
}