using System;

namespace ThiccTapeman.UI
{
    /// <summary>
    /// Data payload for popup requests.
    /// </summary>
    public sealed class UIPopupRequest
    {
        public UIPopupRequest(string message, Action onConfirm = null, Action onCancel = null)
        {
            Message = message;
            OnConfirm = onConfirm;
            OnCancel = onCancel;
        }

        public string Message { get; }
        public Action OnConfirm { get; }
        public Action OnCancel { get; }
        public bool RequiresConfirmation => OnConfirm != null || OnCancel != null;
    }
}
