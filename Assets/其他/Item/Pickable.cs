using UnityEngine;

/// <summary>
/// 掛在場景中可被撿取的物件上。
/// 只負責「這個物件對應哪個 ItemData」，不存任何冗餘資料。
/// </summary>
public class Pickable : MonoBehaviour
{
    public ItemData data;
}
