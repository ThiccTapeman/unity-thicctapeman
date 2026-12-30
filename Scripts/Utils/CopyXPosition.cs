using UnityEngine;

namespace ThiccTapeman.Utils
{
    public class CopyXPosition : MonoBehaviour
    {
        [Header("Source")]
        [SerializeField] private Transform source;
        [SerializeField] private bool useLocalPosition = false;
        [SerializeField] private float xOffset = 0f;

        private void LateUpdate()
        {
            if (source == null) return;

            if (useLocalPosition)
            {
                Vector3 pos = transform.localPosition;
                pos.x = source.localPosition.x + xOffset;
                transform.localPosition = pos;
            }
            else
            {
                Vector3 pos = transform.position;
                pos.x = source.position.x + xOffset;
                transform.position = pos;
            }
        }
    }
}
