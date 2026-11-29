using TMPro;
using ThiccTapeman.Utils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThiccTapeman.UI
{
    /// <summary>
    /// Example hover button that can run text, sprite, color, and frame animation transitions together.
    /// </summary>
    public class UIHoverExampleButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform targetRectTransform;
        [SerializeField] private Image targetImage;
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private bool autoFindReferences = true;

        [Header("General")]
        [SerializeField] private float transitionDuration = 0.25f;

        [Header("Text Transition")]
        [SerializeField] private bool useTextTransition = true;
        [SerializeField] private string normalText = "Button";
        [SerializeField] private string hoverText = "Hovered";
        [SerializeField] private float typewriterCharactersPerSecond = 24f;
        [SerializeField] private Vector2 shakeAmount = new Vector2(6f, 3f);
        [SerializeField] private float shakeSpeed = 28f;

        [Header("Sprite Transition")]
        [SerializeField] private bool useSpriteTransition = false;
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite hoverSprite;

        [Header("Color Transition")]
        [SerializeField] private bool useColorTransition = false;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color hoverColor = Color.gray;

        [Header("Text Color Transition")]
        [SerializeField] private bool useTextColorTransition = false;
        [SerializeField] private Color normalTextColor = Color.white;
        [SerializeField] private Color hoverTextColor = Color.gray;

        [Header("Frame Animation")]
        [SerializeField] private bool useFrameAnimation = false;
        [SerializeField] private Sprite[] animationFrames;
        [SerializeField] private float animationDuration = 0.35f;

        private Image overlayImage;
        private Vector2 baseTextAnchoredPosition;
        private string updaterName;
        private float animationProgress;
        private void Awake()
        {
            if (autoFindReferences)
            {
                AutoFindReferences();
            }

            if (targetRectTransform == null)
            {
                targetRectTransform = transform as RectTransform;
            }

            baseTextAnchoredPosition = targetText != null ? targetText.rectTransform.anchoredPosition : Vector2.zero;
            updaterName = "UIHoverExampleButton_" + GetInstanceID();

            EnsureOverlayImage();
            ApplyInstantState(false);
        }

        private void OnValidate()
        {
            if (autoFindReferences)
            {
                AutoFindReferences();
            }
        }

        private void OnDisable()
        {
            StopTransition();
            ResetShake();
            DisableOverlay();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            PlayTransition(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            PlayTransition(false);
        }

        private void PlayTransition(bool hoverState)
        {
            StopTransition();

            if (targetText != null)
            {
                baseTextAnchoredPosition = targetText.rectTransform.anchoredPosition;
            }

            string startingText = targetText != null ? targetText.text : normalText;
            string destinationText = hoverState ? hoverText : normalText;
            float textProgress = 0f;
            float startAnimationProgress = animationProgress;
            float targetAnimationProgress = hoverState ? 1f : 0f;
            float animationTimer = 0f;
            float colorTimer = 0f;
            float textColorTimer = 0f;
            float textTimer = 0f;
            float shakeTimer = 0f;
            float spriteTimer = 0f;
            bool textComplete = !useTextTransition || targetText == null;
            bool colorComplete = !useColorTransition || targetImage == null;
            bool textColorComplete = !useTextColorTransition || targetText == null;
            bool spriteComplete = !useSpriteTransition || targetImage == null || overlayImage == null || useFrameAnimation;
            bool animationComplete = !useFrameAnimation || targetImage == null || animationFrames == null || animationFrames.Length == 0;

            Color startImageColor = targetImage != null ? targetImage.color : Color.white;
            Color startTextColor = targetText != null ? targetText.color : Color.white;
            Color targetTint = hoverState ? hoverColor : normalColor;
            Color targetTextTint = hoverState ? hoverTextColor : normalTextColor;
            float colorDuration = Mathf.Max(0.01f, transitionDuration);

            if (useSpriteTransition && !useFrameAnimation && targetImage != null && overlayImage != null)
            {
                Sprite destinationSprite = hoverState ? hoverSprite : normalSprite;
                overlayImage.sprite = destinationSprite;
                overlayImage.enabled = destinationSprite != null;

                Color baseColor = targetImage.color;
                Color fadeColor = overlayImage.color;
                baseColor.a = 1f;
                fadeColor.a = 0f;
                targetImage.color = baseColor;
                overlayImage.color = fadeColor;
            }

            FunctionUpdater.Create(() =>
            {
                if (targetText == null && targetImage == null)
                {
                    ResetShake();
                    DisableOverlay();
                    return true;
                }

                if (!textComplete)
                {
                    textTimer += Time.unscaledDeltaTime;
                    shakeTimer += Time.unscaledDeltaTime;
                    textProgress = UpdateTypewriterText(startingText, destinationText, textTimer);
                    ApplyShake(shakeTimer, 1f - textProgress);
                    textComplete = textProgress >= 1f;

                    if (textComplete)
                    {
                        if (targetText != null)
                        {
                            targetText.text = destinationText;
                        }
                        ResetShake();
                    }
                }

                if (!colorComplete)
                {
                    colorTimer += Time.unscaledDeltaTime;
                    float colorProgress = Mathf.Clamp01(colorTimer / colorDuration);

                    if (targetImage != null)
                    {
                        Color lerpedImageColor = UnityEngine.Color.Lerp(startImageColor, targetTint, colorProgress);
                        lerpedImageColor.a = targetImage.color.a;
                        targetImage.color = lerpedImageColor;
                    }

                    colorComplete = colorProgress >= 1f;
                }

                if (!textColorComplete)
                {
                    textColorTimer += Time.unscaledDeltaTime;
                    float textColorProgress = Mathf.Clamp01(textColorTimer / colorDuration);
                    targetText.color = UnityEngine.Color.Lerp(startTextColor, targetTextTint, textColorProgress);
                    textColorComplete = textColorProgress >= 1f;
                }

                if (!spriteComplete)
                {
                    spriteTimer += Time.unscaledDeltaTime;
                    float spriteProgress = Mathf.Clamp01(spriteTimer / colorDuration);
                    float eased = Mathf.SmoothStep(0f, 1f, spriteProgress);

                    Color currentColor = targetImage.color;
                    Color nextColor = overlayImage.color;
                    currentColor.a = 1f - eased;
                    nextColor.a = eased;
                    targetImage.color = currentColor;
                    overlayImage.color = nextColor;

                    if (spriteProgress >= 1f)
                    {
                        targetImage.sprite = overlayImage.sprite;
                        currentColor.a = 1f;
                        targetImage.color = currentColor;
                        DisableOverlay();
                        spriteComplete = true;
                    }
                }

                if (!animationComplete)
                {
                    animationTimer += Time.unscaledDeltaTime;
                    float duration = Mathf.Max(0.01f, animationDuration);
                    float progress = Mathf.Clamp01(animationTimer / duration);
                    animationProgress = Mathf.Lerp(startAnimationProgress, targetAnimationProgress, progress);
                    int frameIndex = GetFrameIndex(animationProgress);
                    SetFrameSprite(frameIndex);
                    animationComplete = progress >= 1f;
                }

                if (textComplete && colorComplete && textColorComplete && spriteComplete && animationComplete)
                {
                    ApplyInstantState(hoverState);
                    return true;
                }

                return false;
            }, updaterName, true, true);

            if (!useTextTransition)
            {
                ResetShake();
            }
        }

        private float UpdateTypewriterText(string startText, string destinationText, float timer)
        {
            if (targetText == null)
            {
                return 1f;
            }

            int removeLength = startText.Length;
            int addLength = destinationText.Length;
            float charactersPerSecond = Mathf.Max(1f, typewriterCharactersPerSecond);
            float removeDuration = removeLength / charactersPerSecond;
            float addDuration = addLength / charactersPerSecond;
            float totalDuration = Mathf.Max(0.01f, removeDuration + addDuration);

            if (timer <= removeDuration)
            {
                float normalizedRemove = removeDuration <= 0f ? 1f : timer / removeDuration;
                int visibleCount = Mathf.CeilToInt(Mathf.Lerp(removeLength, 0f, normalizedRemove));
                visibleCount = Mathf.Clamp(visibleCount, 0, removeLength);
                targetText.text = startText.Substring(0, visibleCount);
            }
            else
            {
                float writeTime = timer - removeDuration;
                float normalizedAdd = addDuration <= 0f ? 1f : writeTime / addDuration;
                int visibleCount = Mathf.FloorToInt(Mathf.Lerp(0f, addLength, normalizedAdd));
                visibleCount = Mathf.Clamp(visibleCount, 0, addLength);
                targetText.text = destinationText.Substring(0, visibleCount);
            }

            return Mathf.Clamp01(timer / totalDuration);
        }

        private void ApplyInstantState(bool hoverState)
        {
            if (targetText != null && useTextTransition)
            {
                targetText.text = hoverState ? hoverText : normalText;
            }

            animationProgress = hoverState ? 1f : 0f;
            if (useFrameAnimation)
            {
                SetFrameSprite(GetFrameIndex(animationProgress));
            }
            else if (targetImage != null && useSpriteTransition)
            {
                targetImage.sprite = hoverState ? hoverSprite : normalSprite;
            }
            else if (targetImage != null && normalSprite != null && !hoverState)
            {
                targetImage.sprite = normalSprite;
            }

            if (useColorTransition)
            {
                Color tint = hoverState ? hoverColor : normalColor;

                if (targetImage != null)
                {
                    targetImage.color = tint;
                }
            }

            if (useTextColorTransition)
            {
                Color textTint = hoverState ? hoverTextColor : normalTextColor;
                if (targetText != null)
                {
                    targetText.color = textTint;
                }
            }

            ResetShake();
            DisableOverlay();
        }

        private void ApplyShake(float shakeTimer, float strength)
        {
            if (targetText == null)
            {
                return;
            }

            float x = Mathf.Sin(shakeTimer * shakeSpeed) * shakeAmount.x * strength;
            float y = Mathf.Cos(shakeTimer * shakeSpeed * 0.75f) * shakeAmount.y * strength;
            targetText.rectTransform.anchoredPosition = baseTextAnchoredPosition + new Vector2(x, y);
        }

        private void ResetShake()
        {
            if (targetText == null)
            {
                return;
            }

            targetText.rectTransform.anchoredPosition = baseTextAnchoredPosition;
        }

        private int GetFrameIndex(float progress)
        {
            if (animationFrames == null || animationFrames.Length == 0)
            {
                return -1;
            }

            if (animationFrames.Length == 1)
            {
                return 0;
            }

            return Mathf.Clamp(Mathf.RoundToInt(progress * (animationFrames.Length - 1)), 0, animationFrames.Length - 1);
        }

        private void SetFrameSprite(int frameIndex)
        {
            if (targetImage == null || animationFrames == null || frameIndex < 0 || frameIndex >= animationFrames.Length)
            {
                return;
            }

            targetImage.sprite = animationFrames[frameIndex];
        }

        private void StopTransition()
        {
            FunctionUpdater.StopAllUpdatersWithName(updaterName);
        }

        private void DisableOverlay()
        {
            if (overlayImage == null)
            {
                return;
            }

            overlayImage.enabled = false;
            Color overlayColor = overlayImage.color;
            overlayColor.a = 0f;
            overlayImage.color = overlayColor;
        }

        private void EnsureOverlayImage()
        {
            if (targetImage == null)
            {
                return;
            }

            Transform overlayTransform = targetImage.transform.Find("HoverSpriteOverlay");
            if (overlayTransform != null)
            {
                overlayImage = overlayTransform.GetComponent<Image>();
            }

            if (overlayImage != null)
            {
                return;
            }

            GameObject overlayObject = new GameObject("HoverSpriteOverlay", typeof(RectTransform), typeof(Image));
            RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
            overlayRect.SetParent(targetImage.transform, false);
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlayRect.SetAsLastSibling();

            overlayImage = overlayObject.GetComponent<Image>();
            overlayImage.raycastTarget = false;
            overlayImage.enabled = false;
            overlayImage.type = targetImage.type;
            overlayImage.preserveAspect = targetImage.preserveAspect;
            overlayImage.color = ColorUtils.MultiplyColors(UnityEngine.Color.white, 1f);
        }

        private void AutoFindReferences()
        {
            if (targetRectTransform == null)
            {
                targetRectTransform = transform as RectTransform;
            }

            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
                if (targetImage == null)
                {
                    targetImage = GetComponentInChildren<Image>(true);
                }
            }

            if (targetText == null)
            {
                targetText = GetComponentInChildren<TMP_Text>(true);
            }
        }
    }
}
