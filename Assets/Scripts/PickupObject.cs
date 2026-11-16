using UnityEngine;

// * 物件狀態分類
public enum PickupObjectStatus
{
    [InspectorName("可互動")]
    Interactable,

    [InspectorName("可拿取")]
    Pickupable,

    [InspectorName("不可拿取／互動")]
    Unavailable
}

/// <summary>
/// 標記物件名稱與互動狀態。
/// 請掛在物件的根物件上。
/// </summary>
public class PickupObject : MonoBehaviour
{
    [Header("物件資料")]

    // * 自訂物件名稱
    [SerializeField] private string objectName;

    // * 物件狀態
    [SerializeField] private PickupObjectStatus objectStatus =
        PickupObjectStatus.Pickupable;

    // * 取得物件名稱，未填寫時使用 Unity 物件名稱
    public string ObjectName
    {
        get
        {
            return string.IsNullOrWhiteSpace(objectName)
                ? gameObject.name
                : objectName;
        }
    }

    // * 取得物件狀態
    public PickupObjectStatus ObjectStatus => objectStatus;

    // * 判斷物件是否可以被拿取
    public bool CanBePickedUp =>
        objectStatus == PickupObjectStatus.Pickupable;
}