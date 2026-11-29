using UnityEngine;

/// <summary>
/// Ordered merge progression, from the first item to the maxed item.
/// </summary>
[CreateAssetMenu(menuName = "ThiccTapeman/Examples/Merge/Stack", fileName = "MergeStack")]
public class MergeStackSO : ScriptableObject
{
    public MergeStackItemSO[] items;

    public MergeStackItemSO GetNextItem(MergeStackItemSO item)
    {
        if (item == null || items == null) return null;
        int index = System.Array.IndexOf(items, item);
        if (index < 0 || index + 1 >= items.Length) return null;
        return items[index + 1];
    }
}
