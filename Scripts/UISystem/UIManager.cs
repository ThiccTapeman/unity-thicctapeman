using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.UI
{
    /// <summary>
    /// Central registry and control API for game UI.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private static UIManager instance;

        private readonly Dictionary<string, UIElement> elementsById = new(StringComparer.Ordinal);
        private readonly Dictionary<UIElement, HashSet<string>> idsByElement = new();
        private readonly List<UIScreen> screenStack = new();
        private readonly Queue<UIPopupRequest> popupQueue = new();

        private float cachedTimeScale = 1f;
        private bool timeScaleCaptured;

        /// <summary>
        /// Singleton instance property.
        /// </summary>
        public static UIManager Instance => GetInstance();

        /// <summary>
        /// Whether a manager instance currently exists.
        /// </summary>
        public static bool HasInstance => instance != null;

        /// <summary>
        /// Current input mode.
        /// </summary>
        public UIInputMode InputMode { get; private set; } = UIInputMode.Game;

        /// <summary>
        /// Fired when input mode changes.
        /// </summary>
        public event Action<UIInputMode> InputModeChanged;

        /// <summary>
        /// Fired when a popup request is assigned to a popup presenter.
        /// </summary>
        public event Action<UIPopup, UIPopupRequest> PopupPresented;

        /// <summary>
        /// Gets or creates the singleton instance.
        /// </summary>
        public static UIManager GetInstance()
        {
            if (instance != null) return instance;

            instance = FindFirstObjectByType<UIManager>();
            if (instance != null) return instance;

            var go = new GameObject("UIManager");
            instance = go.AddComponent<UIManager>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        /// <summary>
        /// Registers a UI element by ID.
        /// </summary>
        public void Register(string id, UIElement element)
        {
            if (string.IsNullOrWhiteSpace(id) || element == null) return;

            if (elementsById.TryGetValue(id, out var existing) && existing != null && !ReferenceEquals(existing, element))
            {
                RemoveElementAlias(existing, id);
            }

            elementsById[id] = element;
            if (!idsByElement.TryGetValue(element, out var ids))
            {
                ids = new HashSet<string>(StringComparer.Ordinal);
                idsByElement[element] = ids;
            }

            ids.Add(id);
            NotifyVisibilityChanged(element);
            TryPresentNextPopup();
        }

        /// <summary>
        /// Unregisters a UI element by ID.
        /// </summary>
        public void Unregister(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;

            if (!elementsById.TryGetValue(id, out var element)) return;
            RemoveFromScreenStack(element as UIScreen);
            elementsById.Remove(id);
            RemoveElementAlias(element, id);
            NotifyVisibilityChanged(element);
        }

        /// <summary>
        /// Unregisters a specific UI element under an ID.
        /// </summary>
        public void Unregister(string id, UIElement element)
        {
            if (string.IsNullOrWhiteSpace(id) || element == null) return;
            if (!elementsById.TryGetValue(id, out var current)) return;
            if (!ReferenceEquals(current, element)) return;

            RemoveFromScreenStack(element as UIScreen);
            elementsById.Remove(id);
            RemoveElementAlias(element, id);
            NotifyVisibilityChanged(element);
        }

        /// <summary>
        /// Unregisters every ID pointing at a specific UI element.
        /// </summary>
        public void Unregister(UIElement element)
        {
            if (element == null) return;
            if (!idsByElement.TryGetValue(element, out var ids)) return;

            var aliases = new List<string>(ids);
            for (int i = 0; i < aliases.Count; i++)
            {
                elementsById.Remove(aliases[i]);
            }

            idsByElement.Remove(element);
            RemoveFromScreenStack(element as UIScreen);
            NotifyVisibilityChanged(element);
        }

        /// <summary>
        /// Gets a registered element by ID.
        /// </summary>
        public UIElement Get(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            elementsById.TryGetValue(id, out var element);
            return element;
        }

        /// <summary>
        /// Gets the first registered element of a type.
        /// </summary>
        public T Get<T>() where T : UIElement
        {
            foreach (var pair in elementsById)
            {
                if (pair.Value is T typedElement)
                {
                    return typedElement;
                }
            }

            return null;
        }

        /// <summary>
        /// Gets a registered element by ID and type.
        /// </summary>
        public T Get<T>(string id) where T : UIElement
        {
            return Get(id) as T;
        }

        /// <summary>
        /// Gets every registered element of a type.
        /// </summary>
        public List<T> GetAll<T>() where T : UIElement
        {
            var elements = new List<T>();
            var seen = new HashSet<T>();
            foreach (var pair in elementsById)
            {
                if (pair.Value is T typedElement && seen.Add(typedElement))
                {
                    elements.Add(typedElement);
                }
            }

            return elements;
        }

        /// <summary>
        /// Shows a UI element by ID.
        /// </summary>
        public void Show(string id)
        {
            Get(id)?.Show();
        }

        /// <summary>
        /// Hides a UI element by ID.
        /// </summary>
        public void Hide(string id)
        {
            Get(id)?.Hide();
        }

        /// <summary>
        /// Toggles a UI element by ID.
        /// </summary>
        public void Toggle(string id)
        {
            Get(id)?.Toggle();
        }

        /// <summary>
        /// Shows the first UI element of a type.
        /// </summary>
        public T Show<T>() where T : UIElement
        {
            var element = Get<T>();
            element?.Show();
            return element;
        }

        /// <summary>
        /// Hides the first UI element of a type.
        /// </summary>
        public T Hide<T>() where T : UIElement
        {
            var element = Get<T>();
            element?.Hide();
            return element;
        }

        /// <summary>
        /// Toggles the first UI element of a type.
        /// </summary>
        public T Toggle<T>() where T : UIElement
        {
            var element = Get<T>();
            element?.Toggle();
            return element;
        }

        /// <summary>
        /// Pushes a screen onto the screen stack.
        /// </summary>
        public UIScreen PushScreen(string id)
        {
            return PushScreen(Get<UIScreen>(id));
        }

        /// <summary>
        /// Pushes the first screen of a type onto the stack.
        /// </summary>
        public T PushScreen<T>() where T : UIScreen
        {
            return PushScreen(Get<T>()) as T;
        }

        /// <summary>
        /// Pops the active screen and restores the previous screen if present.
        /// </summary>
        public UIScreen PopScreen()
        {
            if (screenStack.Count == 0) return null;

            var top = screenStack[screenStack.Count - 1];
            screenStack.RemoveAt(screenStack.Count - 1);
            if (top != null)
            {
                top.Hide();
            }

            var next = screenStack.Count > 0 ? screenStack[screenStack.Count - 1] : null;
            if (next != null)
            {
                next.Show();
            }

            RecalculatePauseState();
            return top;
        }

        /// <summary>
        /// Queues a basic popup message.
        /// </summary>
        public void ShowPopup(string message)
        {
            EnqueuePopup(new UIPopupRequest(message));
        }

        /// <summary>
        /// Queues a confirmation popup request.
        /// </summary>
        public void ShowConfirm(string message, Action onYes, Action onNo = null)
        {
            EnqueuePopup(new UIPopupRequest(message, onYes, onNo));
        }

        /// <summary>
        /// Shows the first popup of the requested type.
        /// </summary>
        public T OpenPopup<T>() where T : UIPopup
        {
            var popup = Get<T>();
            popup?.Show();
            return popup;
        }

        /// <summary>
        /// Sets the current UI input mode.
        /// </summary>
        public void SetInputMode(UIInputMode mode)
        {
            if (InputMode == mode) return;

            InputMode = mode;
            switch (mode)
            {
                case UIInputMode.Game:
                    Cursor.visible = false;
                    Cursor.lockState = CursorLockMode.Locked;
                    break;
                case UIInputMode.UI:
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                    break;
                case UIInputMode.GameAndUI:
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.Confined;
                    break;
            }

            InputModeChanged?.Invoke(mode);
        }

        internal void NotifyVisibilityChanged(UIElement element)
        {
            if (element == null) return;
            if (element is UIScreen screen)
            {
                if (screen.IsVisible)
                {
                    AddToScreenStack(screen);
                }
                else
                {
                    RemoveFromScreenStack(screen);
                }
            }

            RecalculatePauseState();
            TryPresentNextPopup();
        }

        internal void NotifyPopupClosed(UIPopup popup)
        {
            TryPresentNextPopup();
        }

        private UIScreen PushScreen(UIScreen screen)
        {
            if (screen == null) return null;

            var current = screenStack.Count > 0 ? screenStack[screenStack.Count - 1] : null;
            if (current != null && !ReferenceEquals(current, screen))
            {
                current.Hide();
            }

            RemoveFromScreenStack(screen);
            screenStack.Add(screen);
            screen.Show();
            RecalculatePauseState();
            return screen;
        }

        private void EnqueuePopup(UIPopupRequest request)
        {
            if (request == null) return;
            popupQueue.Enqueue(request);
            TryPresentNextPopup();
        }

        private void TryPresentNextPopup()
        {
            if (popupQueue.Count == 0) return;

            var popups = GetAll<UIPopup>();
            for (int i = 0; i < popups.Count; i++)
            {
                var popup = popups[i];
                if (popup == null || popup.IsVisible) continue;

                var request = popupQueue.Dequeue();
                popup.Present(request);
                PopupPresented?.Invoke(popup, request);
                return;
            }
        }

        private void AddToScreenStack(UIScreen screen)
        {
            if (screen == null) return;
            RemoveFromScreenStack(screen);
            screenStack.Add(screen);
        }

        private void RemoveFromScreenStack(UIScreen screen)
        {
            if (screen == null) return;

            for (int i = screenStack.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(screenStack[i], screen))
                {
                    screenStack.RemoveAt(i);
                }
            }
        }

        private void RecalculatePauseState()
        {
            bool shouldPause = false;
            foreach (var pair in idsByElement)
            {
                var element = pair.Key;
                if (element != null && element.IsVisible && element.PauseGameWhenVisible)
                {
                    shouldPause = true;
                    break;
                }
            }

            if (shouldPause)
            {
                if (!timeScaleCaptured)
                {
                    cachedTimeScale = Time.timeScale;
                    timeScaleCaptured = true;
                }

                Time.timeScale = 0f;
                return;
            }

            if (!timeScaleCaptured) return;
            Time.timeScale = cachedTimeScale;
            timeScaleCaptured = false;
        }

        private void RemoveElementAlias(UIElement element, string id)
        {
            if (element == null) return;
            if (!idsByElement.TryGetValue(element, out var ids)) return;

            ids.Remove(id);
            if (ids.Count == 0)
            {
                idsByElement.Remove(element);
            }
        }
    }
}
