using System;
using UnityEngine;

/// <summary>
/// 物件能力設定。
/// 可以同時具備多種能力。
/// </summary>
[Flags]
public enum InteractionObjectStatus
{
    None = 0,

    [InspectorName("可互動")]
    Interactable = 1,

    [InspectorName("可拿取")]
    Pickupable = 2
}

/// <summary>
/// 設定場景物件的名稱與能力。
/// 請掛在物件的根物件上。
/// </summary>
public class InteractionObject : MonoBehaviour
{
    [Header("物件資料")]
    [SerializeField] private string objectName;

    [Header("物件能力")]
    [SerializeField]
    private InteractionObjectStatus objectStatus =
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

    // 是否可以被拿取
    public bool CanBePickedUp =>
        (objectStatus & InteractionObjectStatus.Pickupable) != 0;

    // 是否可以被互動
    public bool CanBeInteractedWith =>
        (objectStatus & InteractionObjectStatus.Interactable) != 0;
}