using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ThiccTapeman.Effects
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class RevealOnTrigger : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Image targetImage;
        [SerializeField] private Sprite revealSprite;
        [SerializeField] private float holdSeconds = 1f;
        [SerializeField] private float fadeSeconds = 1f;
        [SerializeField] private bool startHidden = true;
        [SerializeField] private bool revealOnStart = false;

        private Coroutine sequenceRoutine;

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }

            if (targetImage)
            {
                targetImage.enabled = true;
            }
        }

        private void OnEnable()
        {
            if (startHidden)
            {
                SetAlpha(0f);
            }

            if (revealOnStart)
            {
                Trigger();
            }
        }

        public void Trigger()
        {
            if (sequenceRoutine != null)
            {
                StopCoroutine(sequenceRoutine);
            }
            sequenceRoutine = StartCoroutine(RevealSequence());
        }

        private IEnumerator RevealSequence()
        {
            ApplySprite();
            SetAlpha(1f);

            if (holdSeconds > 0f)
            {
                yield return new WaitForSeconds(holdSeconds);
            }

            float duration = Mathf.Max(0.01f, fadeSeconds);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                SetAlpha(Mathf.Lerp(1f, 0f, Mathf.Clamp01(t)));
                yield return null;
            }

            SetAlpha(0f);
            sequenceRoutine = null;
        }

        private void SetAlpha(float alpha)
        {
            bool visible = alpha > 0f;
            if (targetRenderer != null)
            {
                Color c = targetRenderer.color;
                c.a = alpha;
                targetRenderer.color = c;
                targetRenderer.enabled = visible;
            }

            if (targetImage != null)
            {
                Color c = targetImage.color;
                c.a = alpha;
                targetImage.color = c;
                targetImage.enabled = visible;
            }
        }

        private void ApplySprite()
        {
            if (revealSprite == null) return;
            if (targetRenderer != null)
            {
                targetRenderer.sprite = revealSprite;
            }
            if (targetImage != null)
            {
                targetImage.sprite = revealSprite;
            }
        }
    }
}
