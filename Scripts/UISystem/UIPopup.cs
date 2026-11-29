namespace ThiccTapeman.UI
{
    /// <summary>
    /// Popup UI element that can present queued popup requests.
    /// </summary>
    public class UIPopup : UIElement
    {
        /// <summary>
        /// Active request currently presented by this popup.
        /// </summary>
        public UIPopupRequest CurrentRequest { get; private set; }

        /// <summary>
        /// Presents the popup request.
        /// </summary>
        /// <param name="request">Popup request to display.</param>
        public virtual void Present(UIPopupRequest request)
        {
            CurrentRequest = request;
            Show();
        }

        /// <summary>
        /// Confirms the active popup request.
        /// </summary>
        public virtual void Confirm()
        {
            CurrentRequest?.OnConfirm?.Invoke();
            CloseCurrentRequest();
        }

        /// <summary>
        /// Cancels the active popup request.
        /// </summary>
        public virtual void Cancel()
        {
            CurrentRequest?.OnCancel?.Invoke();
            CloseCurrentRequest();
        }

        /// <summary>
        /// Dismisses the active popup request without callbacks.
        /// </summary>
        public virtual void Dismiss()
        {
            CloseCurrentRequest();
        }

        private void CloseCurrentRequest()
        {
            CurrentRequest = null;
            Hide();
            UIManager.GetInstance().NotifyPopupClosed(this);
        }
    }
}
