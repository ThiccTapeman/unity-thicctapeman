using ThiccTapeman.Inventory;

/// <summary>
/// Shared definition for items that belong to a merge progression.
/// </summary>
public abstract class MergeStackItemSO : ItemSO
{
    public MergeStackSO mergeStack;

    public MergeStackItemSO NextItem => mergeStack != null ? mergeStack.GetNextItem(this) : null;
    public bool IsMaxed => NextItem == null;

    protected virtual void OnValidate()
    {
        // Two matching items merge into one item at the next level.
        maxStack = 2;
    }
}
