using System;
using UnityEngine;

namespace ThiccTapeman.UI
{
    /// <summary>
    /// Base class for all registered UI elements.
    /// </summary>
    public abstract class UIElement : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] private bool registerWithManager = true;
        [SerializeField] private bool pauseGameWhenVisible;

        private bool isRegistered;

        /// <summary>
        /// Stable ID used by the UI manager.
        /// </summary>
        public string Id => string.IsNullOrWhiteSpace(id) ? gameObject.name : id;

        /// <summary>
        /// Whether this element is currently visible.
        /// </summary>
        public bool IsVisible { get; private set; }

        /// <summary>
        /// Whether the game should pause while this element is visible.
        /// </summary>
        public bool PauseGameWhenVisible => pauseGameWhenVisible;

        /// <summary>
        /// Fired when visibility changes.
        /// </summary>
        public event Action<UIElement, bool> VisibilityChanged;

        protected virtual void Awake()
        {
            IsVisible = gameObject.activeSelf;
            RegisterIfNeeded();
        }

        protected virtual void OnDestroy()
        {
            if (!isRegistered) return;
            if (UIManager.HasInstance)
            {
                UIManager.GetInstance().Unregister(this);
            }
            isRegistered = false;
        }

        /// <summary>
        /// Shows the element.
        /// </summary>
        public virtual void Show()
        {
            SetVisible(true);
        }

        /// <summary>
        /// Hides the element.
        /// </summary>
        public virtual void Hide()
        {
            SetVisible(false);
        }

        /// <summary>
        /// Toggles the element visibility.
        /// </summary>
        public virtual void Toggle()
        {
            SetVisible(!IsVisible);
        }

        /// <summary>
        /// Refreshes the visual state.
        /// </summary>
        public virtual void Refresh()
        {
        }

        /// <summary>
        /// Registers the element manually if needed.
        /// </summary>
        public void Register()
        {
            RegisterIfNeeded();
        }

        protected void SetVisible(bool visible)
        {
            if (IsVisible == visible && gameObject.activeSelf == visible)
            {
                if (visible)
                {
                    Refresh();
                }
                return;
            }

            IsVisible = visible;
            gameObject.SetActive(visible);

            if (visible)
            {
                Refresh();
            }

            VisibilityChanged?.Invoke(this, visible);
            UIManager.GetInstance().NotifyVisibilityChanged(this);
        }

        private void RegisterIfNeeded()
        {
            if (!registerWithManager || isRegistered) return;
            UIManager.GetInstance().Register(Id, this);
            isRegistered = true;
        }
    }
}
