
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家物件互動功能。
/// playerController 負責玩家移動與輸入主控；
/// 本元件負責物件拿取、放下與互動。
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("物件互動設定")]
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private float holdDistance = 1.5f;
    [SerializeField] private Vector3 holdOffset =
        new Vector3(0f, -0.15f, 0f);
    [SerializeField] private float dropDistance = 1.5f;

    [Header("長按設定")]
    [SerializeField] private float longPressDuration = 0.5f;

    private InputAction interactAction;
    private InputAction cancelAction;
    private Transform cameraTransform;

    private GameObject heldObject;
    private Transform originalParent;

    private Rigidbody heldRigidbody;
    private bool originalIsKinematic;
    private bool originalUseGravity;

    private readonly List<Collider> heldColliders =
        new List<Collider>();

    private readonly List<bool> originalColliderStates =
        new List<bool>();

    private float interactPressTime;
    private bool longPressTriggered;
    private bool isAiming;

    public bool IsAiming => isAiming;
    public GameObject HeldObject => heldObject;

    /// <summary>
    /// 由 playerController 傳入輸入與相機參考。
    /// </summary>
    public void Initialize(
        InputAction interact,
        InputAction cancel,
        Transform cameraReference)
    {
        interactAction = interact;
        cancelAction = cancel;
        cameraTransform = cameraReference;
    }

    /// <summary>
    /// 每幀由 playerController 呼叫。
    /// </summary>
    public void ProcessInput()
    {
        // ESC / Xbox B
        if (cancelAction != null &&
            cancelAction.WasPressedThisFrame())
        {
            if (isAiming)
            {
                ExitAimMode();
            }
            else if (heldObject != null)
            {
                Drop();
            }

            return;
        }

        if (isAiming || interactAction == null)
            return;

        // 開始按下互動鍵
        if (interactAction.WasPressedThisFrame())
        {
            interactPressTime = Time.unscaledTime;
            longPressTriggered = false;
        }

        // 判斷長按
        if (interactAction.IsPressed() &&
            !longPressTriggered &&
            heldObject != null)
        {
            float heldTime =
                Time.unscaledTime - interactPressTime;

            if (heldTime >= longPressDuration)
            {
                InteractionObject heldInfo =
                    heldObject.GetComponent<InteractionObject>();

                if (heldInfo != null &&
                    heldInfo.CanBeInteractedWith)
                {
                    longPressTriggered = true;
                    EnterAimMode();
                }
            }
        }

        // 放開按鍵，且沒有觸發長按時，執行短按
        if (interactAction.WasReleasedThisFrame() &&
            !longPressTriggered)
        {
            HandleInteractTap();
        }
    }

    /// <summary>
    /// 短按互動鍵。
    /// </summary>
    private void HandleInteractTap()
    {
        InteractionObject target = GetTargetObject();

        // 手上沒有物件：嘗試拿取
        if (heldObject == null)
        {
            if (target != null && target.CanBePickedUp)
            {
                Pickup(target);
            }

            return;
        }

        // 手上有物件，且面對另一個可拿取物件
        // 先放下目前物件，再拿取目標物件
        if (target != null &&
            target.gameObject != heldObject &&
            target.CanBePickedUp)
        {
            Drop();
            Pickup(target);
            return;
        }

        // 沒有可拿取的目標，放下目前物件
        Drop();
    }

    /// <summary>
    /// 取得玩家目前面對的物件。
    /// 不在這裡限制物件是否可拿取，
    /// 由各操作自行判斷物件能力。
    /// </summary>
    private InteractionObject GetTargetObject()
    {
        if (cameraTransform == null)
            return null;

        Ray ray = new Ray(
            cameraTransform.position,
            cameraTransform.forward
        );

        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactDistance))
        {
            return null;
        }

        InteractionObject target =
            hit.collider.GetComponentInParent<InteractionObject>();

        if (target == null)
            return null;

        if (target.gameObject == heldObject)
            return null;

        return target;
    }

    /// <summary>
    /// 拿取物件。
    /// </summary>
    private void Pickup(InteractionObject target)
    {
        if (target == null ||
            !target.CanBePickedUp ||
            cameraTransform == null)
        {
            return;
        }

        heldObject = target.gameObject;
        originalParent = heldObject.transform.parent;

        heldRigidbody = heldObject.GetComponent<Rigidbody>();

        // 暫停 Rigidbody 物理
        if (heldRigidbody != null)
        {
            originalIsKinematic = heldRigidbody.isKinematic;
            originalUseGravity = heldRigidbody.useGravity;

            heldRigidbody.isKinematic = true;
            heldRigidbody.useGravity = false;
        }

        // 暫存 Collider 原本的啟用狀態
        heldColliders.Clear();
        originalColliderStates.Clear();

        Collider[] colliders =
            heldObject.GetComponentsInChildren<Collider>();

        foreach (Collider item in colliders)
        {
            heldColliders.Add(item);
            originalColliderStates.Add(item.enabled);

            item.enabled = false;
        }

        // 將物件掛到玩家相機底下
        heldObject.transform.SetParent(cameraTransform, false);

        heldObject.transform.localPosition =
            new Vector3(0f, 0f, holdDistance) + holdOffset;

        heldObject.transform.localRotation = Quaternion.identity;

        Debug.Log("拿取物件：" + target.ObjectName, this);
    }

    /// <summary>
    /// 放下物件。
    /// </summary>
    private void Drop()
    {
        if (heldObject == null)
            return;

        GameObject objectToDrop = heldObject;

        objectToDrop.transform.SetParent(originalParent, true);

        // 放置在玩家前方
        if (cameraTransform != null)
        {
            objectToDrop.transform.position =
                cameraTransform.position +
                cameraTransform.forward * dropDistance;

            objectToDrop.transform.rotation =
                cameraTransform.rotation;
        }

        // 還原 Collider
        for (int i = 0; i < heldColliders.Count; i++)
        {
            if (heldColliders[i] != null)
            {
                heldColliders[i].enabled =
                    originalColliderStates[i];
            }
        }

        // 還原 Rigidbody
        if (heldRigidbody != null)
        {
            heldRigidbody.isKinematic = originalIsKinematic;
            heldRigidbody.useGravity = originalUseGravity;
        }

        InteractionObject info =
            objectToDrop.GetComponent<InteractionObject>();

        string displayName = info != null
            ? info.ObjectName
            : objectToDrop.name;

        Debug.Log("放下物件：" + displayName, this);

        // 清除持有狀態
        heldObject = null;
        heldRigidbody = null;
        originalParent = null;

        heldColliders.Clear();
        originalColliderStates.Clear();
    }

    /// <summary>
    /// 進入對準模式。
    /// </summary>
    private void EnterAimMode()
    {
        if (heldObject == null)
            return;

        InteractionObject info =
            heldObject.GetComponent<InteractionObject>();

        if (info == null || !info.CanBeInteractedWith)
            return;

        isAiming = true;

        Debug.Log("進入對準模式", this);
    }

    /// <summary>
    /// 離開對準模式，但保留手上物件。
    /// </summary>
    private void ExitAimMode()
    {
        isAiming = false;

        Debug.Log("退出對準模式，保留手上物件", this);
    }
}
