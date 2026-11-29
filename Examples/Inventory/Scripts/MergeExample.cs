using ThiccTapeman.Input;
using ThiccTapeman.Inventory;
using ThiccTapeman.UI;
using UnityEngine;
using UnityEngine.EventSystems;

public class MergeExample : MonoBehaviour
{
    public InventoryUI inventory1UI;
    public InventoryUI inventory2UI;
    public InventoryLootSO lootSO;
    public int slotCount = 20;
    public int populateAmount = 10;
    public string repopulateActionName = "InventoryExample.Repopulate";
    public string repopulateBinding = "<Keyboard>/space";

    private MergeInventory inventory1;
    private MergeInventory inventory2;
    private InputItem repopulateAction;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        var inputManager = InputManager.GetInstance();
        repopulateAction = inputManager.GetTempAction(repopulateActionName, repopulateBinding);

        inventory1 = new MergeInventory(slotCount, inventory1UI, "Inventory.Board1");
        inventory1.Show();
        inventory1.Inventory.PopulateInventory(populateAmount, lootSO);

        inventory2 = new MergeInventory(slotCount, inventory2UI, "Inventory.Board2");
        inventory2.Show();
    }


    // Update is called once per frame
    void Update()
    {
        if (inventory1 == null || repopulateAction == null) return;
        if (repopulateAction.BufferedTriggered())
        {
            inventory1.Inventory.Clear();
            inventory1.Inventory.PopulateInventory(populateAmount, lootSO);
        }
    }

    void OnDestroy()
    {
        inventory1?.Destroy();
        inventory2?.Destroy();
    }
}

public abstract class GameInventory
{
    public Inventory Inventory;
    public InventoryUI InventoryUI;
    public string Id;


    public GameInventory(int slotCount, InventoryUI inventoryUI, string id)
    {
        var uiManager = UIManager.GetInstance();

        InventoryUI = inventoryUI;
        Id = id;

        Inventory = InventoryManager.GetInstance().CreateInventory(slotCount);
        Inventory.AttachUI(inventoryUI);
        uiManager.Register(Id, InventoryUI);
    }

    public bool Show()
    {
        if (InventoryUI == null) return false;
        if (Inventory == null) return false;
        if (Id == null) return false;

        var uiManager = UIManager.GetInstance();
        uiManager.Show(Id);

        return true;
    }

    public bool Hide()
    {
        if (InventoryUI == null) return false;
        if (Inventory == null) return false;
        if (Id == null) return false;

        var uiManager = UIManager.GetInstance();
        uiManager.Hide(Id);

        return true;
    }
}

public class MergeInventory : GameInventory
{
    public MergeInventory(int slotCount, InventoryUI inventoryUI, string id)
        : base(slotCount, inventoryUI, id)
    {
        Initialize();
    }

    public void Initialize()
    {
        Inventory.SlotChanged -= OnSlotChanged;
        Inventory.SlotChanged += OnSlotChanged;

        InventoryManager.GetInstance().Clicked -= OnClicked;
        InventoryManager.GetInstance().Clicked += OnClicked;
    }

    public void Destroy()
    {
        Inventory.SlotChanged -= OnSlotChanged;
        if (InventoryManager.HasInstance) InventoryManager.GetInstance().Clicked -= OnClicked;
    }

    private void OnSlotChanged(int index, InventorySlot slot)

    {
        if (slot == null || slot.IsEmpty || slot.amount != 2) return;
        if (slot.item is not MergeStackItemSO item || item.IsMaxed) return;

        Inventory.SetItemAt(index, item.NextItem);
    }

    private void OnClicked(InventorySlotPrefab slot, PointerEventData pointerEvent)
    {
        if (slot.BoundInventory != Inventory) return;
        if (pointerEvent.button != PointerEventData.InputButton.Left) return;

        if (slot.IsSelected)
        {
            Inventory.TryUseItem(slot.SlotIndex, slot.gameObject);
        }
    }
}

