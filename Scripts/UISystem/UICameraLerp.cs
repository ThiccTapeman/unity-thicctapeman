using System.Collections;
using UnityEngine;
using ThiccTapeman.Input;

namespace ThiccTapeman.UI
{
    public class UICameraLerp : MonoBehaviour
    {
        [Header("Positions")]
        [SerializeField] private Transform startPoint;
        [SerializeField] private Transform targetPoint;

        [Header("Lerp")]
        [SerializeField, Min(0.01f)] private float moveDuration = 0.75f;
        [SerializeField] private bool useUnscaledTime = true;

        [Header("Input")]
        [SerializeField] private bool allowBackInput = true;
        [SerializeField] private string backActionMap = "UI";
        [SerializeField] private string backActionName = "Back";
        [SerializeField] private bool fallbackToEscapeBinding = true;

        private Vector3 cachedStartPosition;
        private Coroutine moveRoutine;
        private InputItem backAction;

        private void Awake()
        {
            cachedStartPosition = startPoint != null ? startPoint.position : transform.position;
        }

        private void OnEnable()
        {
            if (!allowBackInput) return;

            InputManager inputManager = InputManager.GetInstance();
            backAction = inputManager.GetAction(backActionMap, backActionName);
            if (backAction == null && fallbackToEscapeBinding)
            {
                backAction = inputManager.GetTempAction("UICameraLerp_Back", "<Keyboard>/escape");
            }
        }

        private void Update()
        {
            if (!allowBackInput) return;
            if (backAction != null && backAction.Triggered(true))
            {
                MoveToStart();
            }
        }

        public void MoveToTarget()
        {
            if (targetPoint == null) return;
            StartMove(targetPoint.position);
        }

        public void MoveToStart()
        {
            Vector3 start = startPoint != null ? startPoint.position : cachedStartPosition;
            StartMove(start);
        }

        private void StartMove(Vector3 destination)
        {
            if (moveRoutine != null)
            {
                StopCoroutine(moveRoutine);
            }
            moveRoutine = StartCoroutine(MoveRoutine(destination));
        }

        private IEnumerator MoveRoutine(Vector3 destination)
        {
            Vector3 from = transform.position;
            float duration = Mathf.Max(0.01f, moveDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(from, destination, eased);
                yield return null;
            }

            transform.position = destination;
            moveRoutine = null;
        }
    }
}
