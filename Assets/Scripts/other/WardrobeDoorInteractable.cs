using UnityEngine;

/// <summary>
/// 衣櫃櫃門互動。
/// 請掛在櫃門的旋轉軸心物件上，並與 InteractionObject 放在同一個根物件。
/// </summary>
[DisallowMultipleComponent]
public class WardrobeDoorInteractable : MonoBehaviour, IInteractable
{
    [Header("櫃門設定")]
    [SerializeField] private Vector3 openEulerAngles = new Vector3(0f, 90f, 0f);
    [SerializeField] private float openSpeed = 4f;

    private Quaternion closedLocalRotation;
    private Quaternion openLocalRotation;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        // 記錄櫃門原本的角度，避免關門時硬寫回世界角度。
        closedLocalRotation = transform.localRotation;
        openLocalRotation = closedLocalRotation * Quaternion.Euler(openEulerAngles);
    }

    private void Update()
    {
        // 平滑轉到開啟或關閉的位置。
        Quaternion targetRotation = isOpen
            ? openLocalRotation
            : closedLocalRotation;

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            Time.deltaTime * openSpeed
        );
    }

    /// <summary>
    /// 由 PlayerInteraction 的共用互動入口呼叫。
    /// </summary>
    public void Interact()
    {
        isOpen = !isOpen;
        Debug.Log(isOpen ? "WardrobeDoorInteractable：衣櫃已打開。" : "WardrobeDoorInteractable：衣櫃已關閉。", this);
    }
}
