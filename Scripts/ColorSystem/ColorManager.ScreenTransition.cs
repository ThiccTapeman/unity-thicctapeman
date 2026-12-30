using System;
using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    public sealed partial class ColorManager
    {
        [Header("Screen Pixel Transition")]
        [SerializeField, ColorUsage(false)] private Color screenCoverColor = Color.black;
        [SerializeField, Min(0.01f)] private float screenCoverDuration = 0.35f;
        [SerializeField, Min(0f)] private float screenCoveredHold = 0.1f;
        [SerializeField, Min(0.01f)] private float screenRevealDuration = 0.35f;

        public bool IsScreenTransitioning => screenPhase != ScreenPhase.Idle;
        public bool IsScreenCovered => screenPhase == ScreenPhase.Covered;
        private enum ScreenPhase { Idle, Covering, Covered, Revealing }
        private ScreenPhase screenPhase;
        private float screenElapsed, screenProgress;
        private Color activeScreenCoverColor;
        private int screenCoveredFrame;
        private Action whenScreenCovered, whenScreenRevealed;
        private Func<bool> readyToReveal;
        private static readonly int ScreenProgressId = Shader.PropertyToID("_JamScreenCoverProgress");
        private static readonly int ScreenColorId = Shader.PropertyToID("_JamScreenCoverColor");

        /// <summary>Uses the palette's pixel size, scatter and mask to cover, hold and reveal the entire view.
        /// The covered callback runs after a fully covered frame has rendered; use it for hidden scene changes.</summary>
        public bool BeginScreenTransition(Action whenCovered, Action whenRevealed, Func<bool> canReveal = null)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || Instance != this || IsScreenTransitioning) return false;
            whenScreenCovered = whenCovered;
            whenScreenRevealed = whenRevealed;
            readyToReveal = canReveal;
            activeScreenCoverColor = screenCoverColor;
            screenPhase = ScreenPhase.Covering;
            screenElapsed = screenProgress = 0f;
            ApplyShaderState();
            return true;
        }

        /// <summary>Takes over an already covered view, holds a full frame, then reveals it with the palette pixel pattern.</summary>
        public bool BeginScreenReveal(Action whenCovered, Action whenRevealed, Color coverColor, Func<bool> canReveal = null)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || Instance != this || IsScreenTransitioning) return false;
            whenScreenCovered = whenCovered;
            whenScreenRevealed = whenRevealed;
            readyToReveal = canReveal;
            activeScreenCoverColor = coverColor;
            screenPhase = ScreenPhase.Covered;
            screenElapsed = 0f;
            screenProgress = 1f;
            screenCoveredFrame = Time.frameCount;
            ApplyShaderState();
            return true;
        }

        private void AdvanceScreenTransition(float delta)
        {
            if (!IsScreenTransitioning) return;
            screenElapsed += Mathf.Max(0f, delta);
            switch (screenPhase)
            {
                case ScreenPhase.Covering:
                    screenProgress = Mathf.Clamp01(screenElapsed / Mathf.Max(0.01f, screenCoverDuration));
                    if (screenProgress < 1f) break;
                    screenPhase = ScreenPhase.Covered;
                    screenCoveredFrame = Time.frameCount;
                    screenElapsed = 0f;
                    break;
                case ScreenPhase.Covered:
                    if (Time.frameCount <= screenCoveredFrame || screenElapsed < screenCoveredHold) break;
                    var covered = whenScreenCovered;
                    whenScreenCovered = null;
                    try { covered?.Invoke(); }
                    finally
                    {
                        // A callback may disable this manager or cancel the transition.
                        if (screenPhase == ScreenPhase.Covered && (readyToReveal == null || readyToReveal()))
                        {
                            screenPhase = ScreenPhase.Revealing;
                            screenElapsed = 0f;
                        }
                    }
                    break;
                case ScreenPhase.Revealing:
                    screenProgress = 1f - Mathf.Clamp01(screenElapsed / Mathf.Max(0.01f, screenRevealDuration));
                    if (screenProgress > 0f) break;
                    var revealed = whenScreenRevealed;
                    ClearScreenTransition();
                    revealed?.Invoke();
                    break;
            }
        }

        /// <summary>Cancels a transition and removes its shader state. The caller owns any pending scene reset.</summary>
        public void CancelScreenTransition() => ClearScreenTransition();

        private void ClearScreenTransition()
        {
            screenPhase = ScreenPhase.Idle;
            screenElapsed = screenProgress = 0f;
            whenScreenCovered = whenScreenRevealed = null;
            readyToReveal = null;
            Shader.SetGlobalFloat(ScreenProgressId, 0f);
        }

        private void ApplyScreenTransitionState()
        {
            Shader.SetGlobalFloat(ScreenProgressId, Mathf.Pow(screenProgress, Mathf.Max(1f, easeInPower)));
            Shader.SetGlobalColor(ScreenColorId, RenderColor(activeScreenCoverColor));
        }
    }
}
