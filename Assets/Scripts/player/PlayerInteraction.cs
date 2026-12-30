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
    [SerializeField] private float dropDistance = 1.5f;

    [Header("長按設定")]
    [SerializeField] private float longPressDuration = 0.5f;

    private InputAction interactAction;
    private InputAction cancelAction;
    private Transform cameraTransform;

    // 玩家身上的兩個物件定位點
    private Transform holdPosition;
    private Transform focusPosition;
    private PhotoPlacementController placementController;
    // * 水壺等一般物件的放置預視，不與照片對焦流程混用。
    private PlacementPreviewController placementPreviewController;

    private GameObject heldObject;
    private Transform originalParent;
    private Vector3 originalWorldScale;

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

    public void Initialize(
        InputAction interact,
        InputAction cancel,
        Transform cameraReference,
        Transform holdReference,
        Transform focusReference)
    {
        interactAction = interact;
        cancelAction = cancel;
        cameraTransform = cameraReference;
        holdPosition = holdReference;
        focusPosition = focusReference;
        placementController = GetComponent<PhotoPlacementController>();
        // * 由同一玩家物件上的預視控制器管理一般物件放置。
        placementPreviewController = GetComponent<PlacementPreviewController>();
        if (placementPreviewController == null)
            placementPreviewController = gameObject.AddComponent<PlacementPreviewController>();

        placementPreviewController.Initialize(this, cameraReference);
    }

    public void ProcessInput()
    {
        DrawInteractionRay();

        // ESC / Xbox B
        if (cancelAction != null &&
            cancelAction.WasPressedThisFrame())
        {
            if (isAiming)
            {
                if (placementController != null)
                    placementController.CancelPlacement();
                else
                    ExitAimMode();
            }
            else if (heldObject != null)
            {
                Drop();
            }

            return;
        }

        if (interactAction == null)
            return;

        // 擺放模式中，短按互動鍵代表確認；取消仍由 ESC / Xbox B 處理。
        if (isAiming)
        {
            if (interactAction.WasPressedThisFrame() &&
                placementController != null)
            {
                placementController.ConfirmPlacement();
            }

            return;
        }

        if (interactAction.WasPressedThisFrame())
        {
            interactPressTime = Time.unscaledTime;
            longPressTriggered = false;
        }

        // 長按：手上物件可互動時進入對焦位置
        if (interactAction.IsPressed() &&
            !longPressTriggered &&
            heldObject != null)
        {
            float heldTime =
                Time.unscaledTime - interactPressTime;

            if (heldTime >= longPressDuration)
            {
                // * 只有具備照片指派資料的物件才能進入照片對焦。
                PhotoCaptureAssignment photoAssignment =
                    heldObject.GetComponent<PhotoCaptureAssignment>();

                if (photoAssignment != null)
                {
                    longPressTriggered = true;
                    EnterAimMode();
                }
            }
        }

        // 短按：執行拿取或放下
        if (interactAction.WasReleasedThisFrame() &&
            !longPressTriggered)
        {
            HandleInteractTap();
        }
    }

    /// <summary>
    /// 顯示從攝影機正前方發出的互動射線。
    /// </summary>
    private void DrawInteractionRay()
    {
        if (cameraTransform == null)
            return;

        Vector3 startPosition = cameraTransform.position;
        Vector3 endPosition =
            startPosition + cameraTransform.forward * interactDistance;

        Debug.DrawLine(startPosition, endPosition, Color.red, 0f, false);
    }

    private void HandleInteractTap()
    {
        // * 靠近放置點後，只有瞄準有效位置才會確認放置。
        if (heldObject != null && placementPreviewController != null)
        {
            if (placementPreviewController.TryConfirmPlacement())
                return;

            // * 已進入感測範圍但未瞄準時，不因按鍵而意外丟下物件。
            if (placementPreviewController.ShouldCaptureInteractInput)
                return;
        }

        InteractionObject target = GetTargetObject();

        if (heldObject == null)
        {
            if (target != null && target.CanBePickedUp)
            {
                Pickup(target);
                return;
            }

            // * 手上沒有物件時，允許互動不可拿取的一般場景物件。
            TryInteract(target);
            return;
        }

        if (target != null &&
            target.gameObject != heldObject &&
            target.CanBePickedUp)
        {
            Drop();
            Pickup(target);
            return;
        }

        // * 手上有物件時，仍可與非拿取型的場景物件互動，且保留手上物件。
        if (TryInteract(target))
            return;

        Drop();
    }

    /// <summary>
    /// * 呼叫目標物件的共用互動入口。
    /// </summary>
    private bool TryInteract(InteractionObject target)
    {
        if (target == null || !target.CanBeInteractedWith)
            return false;

        IInteractable interactable =
            target.GetComponent<IInteractable>();

        if (interactable == null)
        {
            Debug.LogWarning(
                "物件已設定為可互動，但沒有實作 IInteractable：" +
                target.ObjectName,
                target
            );

            return false;
        }

        interactable.Interact();
        return true;
    }

    private InteractionObject GetTargetObject()
    {
        if (cameraTransform == null)
            return null;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

        // * 照片視錐偵測使用 Trigger Collider，不應攔截玩家互動射線。
        if (!Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
            return null;

        InteractionObject target =
            hit.collider.GetComponentInParent<InteractionObject>();

        if (target == null || target.gameObject == heldObject)
            return null;

        return target;
    }

    private void Pickup(InteractionObject target)
    {
        if (target == null ||
            !target.CanBePickedUp ||
            holdPosition == null)
            return;

        heldObject = target.gameObject;
        originalParent = heldObject.transform.parent;
        originalWorldScale = heldObject.transform.lossyScale;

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

        MoveHeldObjectTo(holdPosition);

        // * 只有照片元件才啟動 Capture Camera 偵測；一般互動物件不會進入照片流程。
        PhotoCaptureAssignment photoAssignment =
            target.GetComponent<PhotoCaptureAssignment>();

        if (photoAssignment != null && placementController != null)
            placementController.NotifyPhotoPickedUp(target.gameObject);

        // * 一般可放置物件拿起時，建立獨立 Ghost 預視。
        PlaceableObject placeable = target.GetComponent<PlaceableObject>();
        if (placeable != null && placementPreviewController != null)
            placementPreviewController.BeginHolding(placeable);

        Debug.Log("拿取物件：" + target.ObjectName, this);
    }

    /// <summary>
    /// 將手上物件移到指定定位點，並維持拿取前的世界尺寸。
    /// 定位點自身的縮放不會改變物件原本大小。
    /// </summary>
    private void MoveHeldObjectTo(Transform targetPosition)
    {
        if (heldObject == null || targetPosition == null)
            return;

        Transform objectTransform = heldObject.transform;
        objectTransform.SetParent(targetPosition, false);
        objectTransform.localPosition = Vector3.zero;
        objectTransform.localRotation = Quaternion.identity;

        Vector3 parentScale = targetPosition.lossyScale;
        objectTransform.localScale = new Vector3(
            SafeScaleDivide(originalWorldScale.x, parentScale.x),
            SafeScaleDivide(originalWorldScale.y, parentScale.y),
            SafeScaleDivide(originalWorldScale.z, parentScale.z)
        );
    }

    private float SafeScaleDivide(float value, float scale)
    {
        if (Mathf.Abs(scale) < 0.0001f)
            return value;

        return value / scale;
    }

    private void Drop()
    {
        if (heldObject == null)
            return;

        // * 放下物件時同步清除預視。
        if (placementPreviewController != null)
            placementPreviewController.CancelHolding();

        GameObject objectToDrop = heldObject;
        objectToDrop.transform.SetParent(originalParent, true);
        objectToDrop.transform.localScale = originalWorldScale;

        // 放置在玩家前方
        if (cameraTransform != null)
        {
            objectToDrop.transform.position =
                cameraTransform.position +
                cameraTransform.forward * dropDistance;

            objectToDrop.transform.rotation = cameraTransform.rotation;
        }

        // 還原 Collider
        for (int i = 0; i < heldColliders.Count; i++)
        {
            if (heldColliders[i] != null)
                heldColliders[i].enabled = originalColliderStates[i];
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

        heldObject = null;
        heldRigidbody = null;
        originalParent = null;
        heldColliders.Clear();
        originalColliderStates.Clear();
        isAiming = false;
    }

    /// <summary>
    /// * 將目前拿取物件正式放到指定放置點，並還原 Collider 狀態。
    /// </summary>
    public bool PlaceHeldObject(
        Transform anchor,
        Vector3 localPositionOffset,
        Quaternion localRotationOffset)
    {
        if (heldObject == null || anchor == null || isAiming)
            return false;

        Transform objectTransform = heldObject.transform;
        objectTransform.SetParent(anchor, true);
        objectTransform.position = anchor.TransformPoint(localPositionOffset);
        objectTransform.rotation = anchor.rotation * localRotationOffset;

        Vector3 parentScale = anchor.lossyScale;
        objectTransform.localScale = new Vector3(
            SafeScaleDivide(originalWorldScale.x, parentScale.x),
            SafeScaleDivide(originalWorldScale.y, parentScale.y),
            SafeScaleDivide(originalWorldScale.z, parentScale.z)
        );

        RestoreHeldColliders();

        // 放置後固定在定位點，不再受重力影響。
        if (heldRigidbody != null)
        {
            heldRigidbody.isKinematic = true;
            heldRigidbody.useGravity = false;
            heldRigidbody.linearVelocity = Vector3.zero;
            heldRigidbody.angularVelocity = Vector3.zero;
        }

        heldObject = null;
        heldRigidbody = null;
        originalParent = null;
        heldColliders.Clear();
        originalColliderStates.Clear();
        isAiming = false;

        return true;
    }

    private void EnterAimMode()
    {
        if (heldObject == null || focusPosition == null)
            return;

        // * 再做一次照片身分檢查，避免其他呼叫路徑讓一般物件進入對焦。
        PhotoCaptureAssignment photoAssignment =
            heldObject.GetComponent<PhotoCaptureAssignment>();

        if (photoAssignment == null)
            return;

        MoveHeldObjectTo(focusPosition);

        if (placementController == null ||
            !placementController.BeginPlacement(
                heldObject.transform,
                cameraTransform
            ))
        {
            MoveHeldObjectTo(holdPosition);
            isAiming = false;
            Debug.LogWarning(
                "照片對焦流程未能啟動，照片已回到持有位置。",
                this
            );
            return;
        }

        isAiming = true;
        Debug.Log("進入照片擺放模式", this);
    }

    
    /// <summary>
    /// 將指定照片恢復到 HoldPosition。
    /// 回傳是否成功，避免擺放控制器誤判已經取消。
    /// </summary>
    public bool ReturnPhotoToHoldPosition(Transform photo)
    {
        if (photo == null)
        {
            Debug.LogError("無法恢復照片：Transform 不存在。", this);
            return false;
        }

        if (holdPosition == null)
        {
            Debug.LogError("無法恢復照片：HoldPosition 不存在。", this);
            return false;
        }

        // 確認指定的照片就是目前持有的物件
        if (heldObject != photo.gameObject)
        {
            Debug.LogError(
                "無法恢復照片：指定照片與目前持有物件不一致。",
                this
            );

            return false;
        }

        // 不論照片目前位於 Anchor 或其他位置，
        // 都重新掛回 HoldPosition。
        MoveHeldObjectTo(holdPosition);

        isAiming = false;

        return true;
    }


    /// <summary>
    /// 確認擺放時釋放照片，保留其當前世界位置與方向。
    /// 不執行刪除或生成；後續由擺放事件銜接。
    /// </summary>
    public bool ReleasePhotoAtPlacement()
    {
        if (heldObject == null || !isAiming)
            return false;

        GameObject photo = heldObject;

        // 保留照片目前世界 Transform，並解除 FocusPosition 的父子關係。
        photo.transform.SetParent(originalParent, true);

        // 確認擺放後，照片需留在世界位置，不可恢復重力而掉落。
        RestoreHeldColliders();

        if (heldRigidbody != null)
        {
            heldRigidbody.isKinematic = true;
            heldRigidbody.useGravity = false;
        }

        heldObject = null;
        heldRigidbody = null;
        originalParent = null;
        heldColliders.Clear();
        originalColliderStates.Clear();
        isAiming = false;

        return true;
    }

    /// <summary>
    /// 還原拿取時暫停的 Rigidbody 與 Collider 狀態。
    /// </summary>
    private void RestoreHeldColliders()
    {
        for (int i = 0; i < heldColliders.Count; i++)
        {
            if (heldColliders[i] != null)
                heldColliders[i].enabled = originalColliderStates[i];
        }
    }

    /// <summary>
    /// 生成成功後，清除玩家持有照片的狀態。
    /// 不負責刪除照片，照片刪除由 PhotoPlacementController 處理。
    /// </summary>
    public bool ConsumeHeldPhoto(Transform photo)
    {
        if (photo == null || heldObject == null)
        {
            Debug.LogError("無法消耗照片：照片或持有物件不存在。", this);
            return false;
        }

        if (heldObject != photo.gameObject || !isAiming)
        {
            Debug.LogError("無法消耗照片：目前持有狀態不符合對焦條件。", this);
            return false;
        }

        // 解除照片與 FocusPosition 的父子關係，保留世界位置。
        photo.SetParent(originalParent, true);

        // 還原照片 Collider 狀態。
        RestoreHeldColliders();

        // 清除玩家持有狀態。
        heldObject = null;
        heldRigidbody = null;
        originalParent = null;

        heldColliders.Clear();
        originalColliderStates.Clear();

        isAiming = false;

        return true;
    }

    private void ExitAimMode()
    {
        if (heldObject != null && holdPosition != null)
            MoveHeldObjectTo(holdPosition);

        isAiming = false;

        Debug.Log("退出對準模式，保留手上物件", this);
    }
}
