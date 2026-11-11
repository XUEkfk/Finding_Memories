using UnityEngine;

/// <summary>
/// 物品的靜態資料，存在 Project 中作為 ScriptableObject。
/// 不依賴任何場景物件，prefab reference 永遠不會遺失。
/// 建立方式：右鍵 Assets → Create → Item Data
/// </summary>
[CreateAssetMenu(fileName = "NewItemData", menuName = "Item Data")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public CubeKey key;
    public GameObject prefab;
}
