using UnityEngine;

namespace ThiccTapeman.Utils
{
    public class InfinateLoopTilemap : MonoBehaviour
    {
        [SerializeField] private float moveDistance = 1f;
        [SerializeField] private float moveSpeed = 1f; // units per second

        private Vector3 startPosition;
        private float moveTimer;

        private void Start()
        {
            startPosition = transform.position;
        }

        private void Update()
        {
            if (moveSpeed <= 0f || moveDistance <= 0f) return;

            float duration = moveDistance / moveSpeed;
            moveTimer += Time.deltaTime;

            float t = Mathf.Clamp01(moveTimer / duration);
            transform.position = Vector3.Lerp(startPosition, startPosition + Vector3.left * moveDistance, t);

            if (t >= 1f)
            {
                transform.position = startPosition;
                moveTimer = 0f;
            }
        }
    }
}
