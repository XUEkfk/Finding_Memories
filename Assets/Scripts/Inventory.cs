using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家背包，只存 ItemData（ScriptableObject）。
/// 完全不依賴場景物件，跟 CubeName / Pickable 無關。
/// </summary>
public class Inventory : MonoBehaviour
{
    public List<ItemData> items = new List<ItemData>();

    /// <summary>加入一筆物品資料</summary>
    public void Add(ItemData data)
    {
        if (data == null) return;

        items.Add(data);
        Debug.Log("加入背包：" + data.itemName);
    }

    /// <summary>取出最後一筆物品資料（並從背包移除）</summary>
    public ItemData TakeLast()
    {
        if (items.Count == 0)
        {
            Debug.Log("背包是空的");
            return null;
        }

        ItemData last = items[items.Count - 1];
        items.RemoveAt(items.Count - 1);

        Debug.Log("取出背包：" + last.itemName);
        return last;
    }

    /// <summary>列出所有背包內容</summary>
    public void ShowAll()
    {
        foreach (ItemData item in items)
        {
            Debug.Log(item.itemName + " / " + item.key);
        }
    }
}
