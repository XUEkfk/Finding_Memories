using UnityEngine;

/// <summary>
/// 物件互動狀態。
/// </summary>
public enum InteractionObjectStatus
{
    [InspectorName("可互動")]
    Interactable,

    [InspectorName("可拿取")]
    Pickupable,

    [InspectorName("可互動／可拿取")]
    InteractableAndPickupable,

    [InspectorName("不可拿取／互動")]
    Unavailable
}

/// <summary>
/// 設定場景物件的名稱與互動狀態。
/// 請掛在物件的根物件上。
/// </summary>
public class InteractionObject : MonoBehaviour
{
    [Header("物件資料")]
    [SerializeField] private string objectName;

    [SerializeField] private InteractionObjectStatus objectStatus =
        InteractionObjectStatus.Pickupable;

    public string ObjectName
    {
        get
        {
            return string.IsNullOrWhiteSpace(objectName)
                ? gameObject.name
                : objectName;
        }
    }

    public InteractionObjectStatus ObjectStatus => objectStatus;

    public bool CanBePickedUp =>
        objectStatus == InteractionObjectStatus.Pickupable ||
        objectStatus == InteractionObjectStatus.InteractableAndPickupable;
}
