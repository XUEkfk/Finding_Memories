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
        InteractionObject target = GetTargetObject();

        if (heldObject == null)
        {
            if (target != null && target.CanBePickedUp)
                Pickup(target);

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

        Drop();
    }

    private InteractionObject GetTargetObject()
    {
        if (cameraTransform == null)
            return null;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance))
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

    private void EnterAimMode()
    {
        if (heldObject == null || focusPosition == null)
            return;

        InteractionObject info =
            heldObject.GetComponent<InteractionObject>();

        if (info == null || !info.CanBeInteractedWith)
            return;

        MoveHeldObjectTo(focusPosition);
        isAiming = true;

        Debug.Log("進入對準模式", this);
    }

    private void ExitAimMode()
    {
        if (heldObject != null && holdPosition != null)
            MoveHeldObjectTo(holdPosition);

        isAiming = false;

        Debug.Log("退出對準模式，保留手上物件", this);
    }
}
