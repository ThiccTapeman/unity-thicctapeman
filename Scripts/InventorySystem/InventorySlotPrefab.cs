using TMPro;
using ThiccTapeman.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThiccTapeman.Inventory
{
    /// <summary>
    /// UI component that represents a single inventory slot and handles input.
    /// </summary>
    public class InventorySlotPrefab : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        /// <summary>
        /// Item icon image.
        /// </summary>
        [SerializeField] private Image iconImage;
        /// <summary>
        /// Item name text.
        /// </summary>
        [SerializeField] private TMP_Text nameText;
        /// <summary>
        /// Item amount text.
        /// </summary>
        [SerializeField] private TMP_Text amountText;
        /// <summary>
        /// Auto-assign references from children.
        /// </summary>
        [SerializeField] private bool autoFindReferences = true;
        /// <summary>
        /// Optional hover image to toggle.
        /// </summary>
        [SerializeField] private Image hoverImage;
        /// <summary>
        /// Optional selected image to toggle.
        /// </summary>
        [SerializeField] private Image selectedImage;

        private Inventory inventory;
        private int slotIndex = -1;
        private bool highlighted;

        public Inventory BoundInventory => inventory;
        public int SlotIndex => slotIndex;
        public InventorySlot Slot => inventory != null ? inventory.GetSlot(slotIndex) : null;
        public ItemSO Item => Slot != null && !Slot.IsEmpty ? Slot.item : null;
        public bool IsHovered { get; private set; }
        public bool IsSelected => Slot != null && Slot.IsSelected;

        private static InventorySlotPrefab dragSource;
        private static InventoryManager dragManager;
        private static ItemSO dragItem;
        private static Inventory dragInventory;
        private static int dragIndex = -1;
        private static bool isDragging;
        private static bool notifyingDragStart;
        private static bool finishDragRequested;
        private static InputItem leftShiftAction;
        private static InputItem rightShiftAction;
        private static InputItem leftMouseAction;
        private static bool shiftActionsInitialized;
        private static Image dragIcon;
        private static RectTransform dragRect;
        private static Canvas dragCanvas;
        private static TextMeshProUGUI dragAmountText;
        private static int dragAmount;
        private static bool splitDrag;

        /// <summary>
        /// Initializes references on startup.
        /// </summary>
        private void Awake()
        {
            if (autoFindReferences)
            {
                AutoFindReferences();
            }

            UpdateHighlight();
        }

        /// <summary>
        /// Keeps references synced in the editor.
        /// </summary>
        private void OnValidate()
        {
            if (autoFindReferences)
            {
                AutoFindReferences();
            }
        }

        /// <summary>
        /// Binds this UI slot to an inventory slot index.
        /// </summary>
        /// <param name="targetInventory">Inventory to bind.</param>
        /// <param name="index">Slot index.</param>
        public void Bind(Inventory targetInventory, int index)
        {
            if (!ReferenceEquals(inventory, targetInventory) || slotIndex != index)
            {
                ClearHover();
                ClearSelection();
                if (dragSource == this) FinishDrag();
            }
            var previousSlot = Slot;
            if (previousSlot != null) previousSlot.HighlightChanged -= HandleHighlightChanged;
            if (previousSlot != null) previousSlot.SelectedChanged -= HandleSelectedChanged;
            inventory = targetInventory;
            slotIndex = index;
            var slot = Slot;
            if (slot != null) slot.HighlightChanged += HandleHighlightChanged;
            if (slot != null) slot.SelectedChanged += HandleSelectedChanged;
            Refresh();
        }

        /// <summary>
        /// Refreshes the visuals from the bound inventory slot.
        /// </summary>
        public void Refresh()
        {
            UpdateHighlight();
            var slot = Slot;
            if (slot == null || slot.IsEmpty)
            {
                if (iconImage != null) iconImage.enabled = false;
                if (nameText != null) nameText.text = string.Empty;
                if (amountText != null) amountText.text = string.Empty;
                return;
            }

            if (isDragging && ReferenceEquals(dragInventory, inventory) && dragIndex == slotIndex)
            {
                if (!splitDrag)
                {
                    if (iconImage != null) iconImage.enabled = false;
                    if (nameText != null) nameText.text = string.Empty;
                    if (amountText != null) amountText.text = string.Empty;
                    return;
                }
            }

            if (iconImage != null) iconImage.enabled = true;
            if (iconImage != null) iconImage.sprite = slot.item != null ? slot.item.icon : null;
            if (nameText != null) nameText.text = slot.item != null ? slot.item.displayName : string.Empty;

            if (amountText != null)
            {
                int displayAmount = slot.amount;
                if (isDragging && splitDrag && ReferenceEquals(dragInventory, inventory) && dragIndex == slotIndex)
                {
                    displayAmount = Mathf.Max(0, slot.amount - dragAmount);
                }

                amountText.text = displayAmount > 1 ? displayAmount.ToString() : string.Empty;
            }
        }

        /// <summary>
        /// Handles hover enter.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!isActiveAndEnabled || Slot == null) return;
            IsHovered = true;
            UpdateHighlight();
            InventoryManager.GetInstance().SetHoveredSlot(this);

            if (!isActiveAndEnabled || !IsHovered || Slot == null) return;

            if (IsShiftHeld() && IsLeftMouseHeld())
            {
                // Shift-drag quick-move across inventories.
                var other = InventoryUI.GetOtherInventory(inventory);
                if (other != null)
                {
                    inventory.QuickMoveToInventory(other, slotIndex);
                }
            }
        }

        /// <summary>
        /// Handles hover exit.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            ClearHover();
        }

        /// <summary>
        /// Applies an external highlight without interfering with the pointer hover highlight.
        /// </summary>
        public void SetHighlighted(bool value)
        {
            highlighted = value;
            UpdateHighlight();
        }

        private void UpdateHighlight()
        {
            if (hoverImage != null) hoverImage.enabled = IsHovered || highlighted || (Slot != null && Slot.IsHighlighted);
            if (selectedImage != null) selectedImage.enabled = IsSelected;
        }

        private void HandleHighlightChanged(bool value)
        {
            UpdateHighlight();
        }

        private void HandleSelectedChanged(bool value)
        {
            UpdateHighlight();
        }

        private void OnDestroy()
        {
            var slot = Slot;
            if (slot != null) slot.HighlightChanged -= HandleHighlightChanged;
            if (slot != null) slot.SelectedChanged -= HandleSelectedChanged;
        }

        private void ClearHover()
        {
            IsHovered = false;
            UpdateHighlight();
            if (InventoryManager.HasInstance) InventoryManager.GetInstance().ClearHoveredSlot(this);
        }

        private void OnDisable()
        {
            ClearHover();
            ClearSelection();
            if (dragSource == this) FinishDrag();
        }

        private void ClearSelection()
        {
            if (!InventoryManager.HasInstance) return;
            var manager = InventoryManager.GetInstance();
            if (manager.SelectedSlot == this) manager.ClearSelection();
        }

        /// <summary>
        /// Handles click interactions for this slot.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!isActiveAndEnabled || Slot == null) return;
            if (eventData == null) return;

            var clickedInventory = inventory;
            int clickedIndex = slotIndex;
            var manager = InventoryManager.GetInstance();
            manager.NotifyClicked(this, eventData);
            if (eventData.used || this == null || manager == null || !isActiveAndEnabled || !ReferenceEquals(inventory, clickedInventory) || slotIndex != clickedIndex) return;

            manager.SetSelectedSlot(this);
            if (this == null || !isActiveAndEnabled || !ReferenceEquals(inventory, clickedInventory) || slotIndex != clickedIndex) return;

            if (eventData.button == PointerEventData.InputButton.Left && IsShiftHeld())
            {
                var other = InventoryUI.GetOtherInventory(inventory);
                if (other != null)
                {
                    inventory.QuickMoveToInventory(other, slotIndex);
                }
            }
        }

        /// <summary>
        /// Starts a drag operation.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!isActiveAndEnabled || isDragging) return;
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left &&
                eventData.button != PointerEventData.InputButton.Right) return;
            if (inventory == null || slotIndex < 0) return;
            var slot = inventory.GetSlot(slotIndex);
            if (slot == null || slot.IsEmpty) return;
            if (eventData != null && eventData.button == PointerEventData.InputButton.Right)
            {
                // Right-drag moves half the stack.
                int splitAmount = slot.amount / 2;
                if (splitAmount <= 0) return;
                splitDrag = true;
                dragAmount = splitAmount;
            }
            else
            {
                // Left-drag moves the full stack.
                splitDrag = false;
                dragAmount = slot.amount;
            }
            dragInventory = inventory;
            dragIndex = slotIndex;
            dragSource = this;
            dragItem = slot.item;
            dragManager = InventoryManager.GetInstance();
            isDragging = true;
            Refresh();

            EnsureDragIcon();
            if (dragIcon != null)
            {
                dragIcon.sprite = slot.item != null ? slot.item.icon : null;
                dragIcon.enabled = dragIcon.sprite != null;
                if (dragAmountText != null)
                {
                    dragAmountText.text = dragAmount > 1 ? dragAmount.ToString() : string.Empty;
                    dragAmountText.enabled = dragIcon.enabled && dragAmount > 1;
                }
                UpdateDragIconPosition(eventData);
            }

            notifyingDragStart = true;
            try
            {
                dragManager.NotifyItemStartDrag(dragInventory, dragIndex, dragItem, dragAmount);
                dragInventory.NotifyItemStartDrag(dragItem, dragAmount);
            }
            finally
            {
                // Defer cancellation until both start notifications have been delivered.
                notifyingDragStart = false;
                if (finishDragRequested) FinishDrag();
            }
        }

        /// <summary>
        /// Updates the drag icon while dragging.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        public void OnDrag(PointerEventData eventData)
        {
            if (dragIcon == null || !dragIcon.enabled) return;
            UpdateDragIconPosition(eventData);
        }

        /// <summary>
        /// Ends a drag operation.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragSource == this) FinishDrag();
        }

        private static void FinishDrag()
        {
            if (!isDragging) return;
            if (notifyingDragStart)
            {
                finishDragRequested = true;
                return;
            }
            finishDragRequested = false;
            var source = dragSource;
            var sourceInventory = dragInventory;
            var manager = dragManager;
            var item = dragItem;
            int index = dragIndex;
            int amount = dragAmount;
            dragSource = null;
            dragManager = null;
            dragItem = null;
            dragInventory = null;
            dragIndex = -1;
            isDragging = false;
            if (dragIcon != null) dragIcon.enabled = false;
            if (dragAmountText != null)
            {
                dragAmountText.text = string.Empty;
                dragAmountText.enabled = false;
            }
            dragAmount = 0;
            splitDrag = false;
            if (source != null) source.Refresh();
            sourceInventory?.NotifyItemEndDrag(item, amount);
            if (manager != null) manager.NotifyItemEndDrag(sourceInventory, index, item, amount);
        }

        /// <summary>
        /// Handles a drop onto this slot.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        public void OnDrop(PointerEventData eventData)
        {
            if (inventory == null || slotIndex < 0) return;
            if (dragInventory == null || dragIndex < 0) return;

            if (splitDrag && dragAmount > 0)
            {
                // Drop a split amount into the target slot.
                dragInventory.TransferAmountToInventory(inventory, dragIndex, slotIndex, dragAmount);
            }
            else
            {
                // Drop the full stack.
                dragInventory.TransferToInventory(inventory, dragIndex, slotIndex);
            }
            FinishDrag();
        }

        /// <summary>
        /// Attempts to auto-assign UI references from children.
        /// </summary>
        private void AutoFindReferences()
        {
            if (iconImage == null)
            {
                iconImage = GetComponentInChildren<Image>(true);
            }

            if (hoverImage == null || selectedImage == null)
            {
                var images = GetComponentsInChildren<Image>(true);
                if (images != null)
                {
                    for (int i = 0; i < images.Length; i++)
                    {
                        if (images[i] == null) continue;
                        if (images[i] == iconImage) continue;
                        string name = images[i].name.ToLowerInvariant();
                        if (hoverImage == null && name.Contains("hover"))
                        {
                            hoverImage = images[i];
                        }
                        if (selectedImage == null && name.Contains("select"))
                        {
                            selectedImage = images[i];
                        }
                    }
                }
            }

            if (nameText == null || amountText == null)
            {
                var texts = GetComponentsInChildren<TMP_Text>(true);
                if (texts != null && texts.Length > 0)
                {
                    if (nameText == null)
                    {
                        nameText = FindByName(texts, "name") ?? texts[0];
                    }

                    if (amountText == null)
                    {
                        amountText = FindByName(texts, "amount") ?? FindByName(texts, "count");
                        if (amountText == null && texts.Length > 1) amountText = texts[1];
                    }
                }
            }
        }

        /// <summary>
        /// Finds a TMP text by name token.
        /// </summary>
        /// <param name="texts">Candidate texts.</param>
        /// <param name="token">Name token.</param>
        /// <returns>Matching text or null.</returns>
        private static TMP_Text FindByName(TMP_Text[] texts, string token)
        {
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                string name = texts[i].name.ToLowerInvariant();
                if (name.Contains(token)) return texts[i];
            }

            return null;
        }

        /// <summary>
        /// Finds the first empty slot index.
        /// </summary>
        /// <param name="target">Target inventory.</param>
        /// <returns>Slot index or -1.</returns>
        private static int FindFirstEmptySlot(Inventory target)
        {
            if (target == null) return -1;
            for (int i = 0; i < target.SlotCount; i++)
            {
                var slot = target.GetSlot(i);
                if (slot != null && slot.IsEmpty) return i;
            }

            return -1;
        }

        /// <summary>
        /// Creates the drag icon overlay if needed.
        /// </summary>
        private void EnsureDragIcon()
        {
            if (dragIcon != null) return;
            dragCanvas = GetComponentInParent<Canvas>();
            if (dragCanvas == null) return;

            // Runtime drag icon under the same canvas.
            var go = new GameObject("InventoryDragIcon");
            go.transform.SetParent(dragCanvas.transform, false);
            dragRect = go.AddComponent<RectTransform>();
            dragIcon = go.AddComponent<Image>();
            dragIcon.raycastTarget = false;
            dragIcon.enabled = false;

            var textGo = new GameObject("Amount");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            dragAmountText = textGo.AddComponent<TextMeshProUGUI>();
            dragAmountText.raycastTarget = false;
            dragAmountText.text = string.Empty;

            CopyAmountTextStyle(textRect);
        }

        /// <summary>
        /// Copies the amount text style onto the drag amount text.
        /// </summary>
        /// <param name="targetRect">Target rect to configure.</param>
        private void CopyAmountTextStyle(RectTransform targetRect)
        {
            if (amountText == null)
            {
                // Fallback placement if no amount text exists.
                targetRect.anchorMin = new Vector2(1f, 0f);
                targetRect.anchorMax = new Vector2(1f, 0f);
                targetRect.pivot = new Vector2(1f, 0f);
                targetRect.anchoredPosition = Vector2.zero;
                dragAmountText.fontSize = 18;
                dragAmountText.alignment = TextAlignmentOptions.BottomRight;
                return;
            }

            var sourceRect = amountText.rectTransform;
            // Match the prefab's amount text placement and styling.
            targetRect.anchorMin = sourceRect.anchorMin;
            targetRect.anchorMax = sourceRect.anchorMax;
            targetRect.pivot = sourceRect.pivot;
            targetRect.anchoredPosition = sourceRect.anchoredPosition;
            targetRect.sizeDelta = sourceRect.sizeDelta;
            targetRect.localRotation = sourceRect.localRotation;
            targetRect.localScale = sourceRect.localScale;

            dragAmountText.font = amountText.font;
            dragAmountText.fontSize = amountText.fontSize;
            dragAmountText.fontStyle = amountText.fontStyle;
            dragAmountText.alignment = amountText.alignment;
            dragAmountText.color = amountText.color;
            dragAmountText.enableAutoSizing = amountText.enableAutoSizing;
            dragAmountText.fontSizeMin = amountText.fontSizeMin;
            dragAmountText.fontSizeMax = amountText.fontSizeMax;
            dragAmountText.material = amountText.fontSharedMaterial;
        }

        /// <summary>
        /// Updates the drag icon position to match the pointer.
        /// </summary>
        /// <param name="eventData">Pointer event.</param>
        private void UpdateDragIconPosition(PointerEventData eventData)
        {
            if (eventData == null || dragRect == null || dragCanvas == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    dragCanvas.transform as RectTransform,
                    eventData.position,
                    eventData.pressEventCamera,
                    out var localPoint))
            {
                dragRect.anchoredPosition = localPoint;
            }
        }

        /// <summary>
        /// Checks whether either shift key is held.
        /// </summary>
        /// <returns>True if shift is held.</returns>
        private static bool IsShiftHeld()
        {
            EnsureShiftActions();
            bool leftHeld = leftShiftAction != null && leftShiftAction.ReadValue<float>() > 0.5f;
            bool rightHeld = rightShiftAction != null && rightShiftAction.ReadValue<float>() > 0.5f;
            return leftHeld || rightHeld;
        }

        /// <summary>
        /// Checks whether the left mouse button is held.
        /// </summary>
        /// <returns>True if left mouse is held.</returns>
        private static bool IsLeftMouseHeld()
        {
            EnsureMouseActions();
            return leftMouseAction != null && leftMouseAction.ReadValue<float>() > 0.5f;
        }

        /// <summary>
        /// Ensures mouse input actions are created.
        /// </summary>
        private static void EnsureMouseActions()
        {
            if (leftMouseAction != null) return;
            var inputManager = InputManager.GetInstance();
            if (inputManager == null) return;
            leftMouseAction = inputManager.GetTempAction("Inventory.LeftMouse", "<Mouse>/leftButton");
        }

        /// <summary>
        /// Ensures shift input actions are created.
        /// </summary>
        private static void EnsureShiftActions()
        {
            if (shiftActionsInitialized) return;
            shiftActionsInitialized = true;

            var inputManager = InputManager.GetInstance();
            if (inputManager == null) return;

            if (inputManager.tempActions != null)
            {
                inputManager.tempActions.Disable();
                leftShiftAction = inputManager.GetTempAction("Inventory.LeftShift", "<Keyboard>/leftShift");
                rightShiftAction = inputManager.GetTempAction("Inventory.RightShift", "<Keyboard>/rightShift");
                inputManager.tempActions.Enable();
            }
        }
    }
}
