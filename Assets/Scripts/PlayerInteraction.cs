using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家物件互動功能。
/// playerController 負責玩家移動與輸入主控；本元件處理物件互動。
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("物件互動設定")]
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private float holdDistance = 1.5f;
    [SerializeField] private Vector3 holdOffset = new Vector3(0f, -0.15f, 0f);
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

    private readonly List<Collider> heldColliders = new List<Collider>();
    private readonly List<bool> originalColliderStates = new List<bool>();

    private float interactPressTime;
    private bool longPressTriggered;
    private bool isAiming;

    public bool IsAiming => isAiming;
    public GameObject HeldObject => heldObject;

    /// <summary>
    /// 由 playerController 傳入輸入與相機參考。
    /// Input Actions 的啟用／停用仍由 playerController 管理。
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
        if (isAiming)
        {
            if (cancelAction != null && cancelAction.WasPressedThisFrame())
                ExitAimMode();

            return;
        }

        if (interactAction == null)
            return;

        if (interactAction.WasPressedThisFrame())
        {
            interactPressTime = Time.unscaledTime;
            longPressTriggered = false;
        }

        if (interactAction.IsPressed() && !longPressTriggered)
        {
            float heldTime = Time.unscaledTime - interactPressTime;

            if (heldTime >= longPressDuration)
            {
                longPressTriggered = true;

                if (heldObject != null)
                    EnterAimMode();
            }
        }

        if (interactAction.WasReleasedThisFrame() && !longPressTriggered)
            HandleInteractTap();
    }

    private void HandleInteractTap()
    {
        InteractionObject target = GetTargetObject();

        if (heldObject == null)
        {
            if (target != null)
                Pickup(target);

            return;
        }

        if (target != null && target.gameObject != heldObject)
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

        if (target == null || !target.CanBePickedUp)
            return null;

        if (target.gameObject == heldObject)
            return null;

        return target;
    }

    private void Pickup(InteractionObject target)
    {
        if (target == null || cameraTransform == null)
            return;

        heldObject = target.gameObject;
        originalParent = heldObject.transform.parent;

        heldRigidbody = heldObject.GetComponent<Rigidbody>();

        if (heldRigidbody != null)
        {
            originalIsKinematic = heldRigidbody.isKinematic;
            originalUseGravity = heldRigidbody.useGravity;

            heldRigidbody.isKinematic = true;
            heldRigidbody.useGravity = false;
        }

        heldColliders.Clear();
        originalColliderStates.Clear();

        Collider[] colliders = heldObject.GetComponentsInChildren<Collider>();

        foreach (Collider item in colliders)
        {
            heldColliders.Add(item);
            originalColliderStates.Add(item.enabled);
            item.enabled = false;
        }

        heldObject.transform.SetParent(cameraTransform, false);
        heldObject.transform.localPosition =
            new Vector3(0f, 0f, holdDistance) + holdOffset;
        heldObject.transform.localRotation = Quaternion.identity;

        Debug.Log("拿取物件：" + target.ObjectName, this);
    }

    private void Drop()
    {
        if (heldObject == null)
            return;

        GameObject objectToDrop = heldObject;

        objectToDrop.transform.SetParent(originalParent, true);

        if (cameraTransform != null)
        {
            objectToDrop.transform.position =
                cameraTransform.position + cameraTransform.forward * dropDistance;
            objectToDrop.transform.rotation = cameraTransform.rotation;
        }

        for (int i = 0; i < heldColliders.Count; i++)
        {
            if (heldColliders[i] != null)
                heldColliders[i].enabled = originalColliderStates[i];
        }

        if (heldRigidbody != null)
        {
            heldRigidbody.isKinematic = originalIsKinematic;
            heldRigidbody.useGravity = originalUseGravity;
        }

        InteractionObject info = objectToDrop.GetComponent<InteractionObject>();

        string displayName = info != null
            ? info.ObjectName
            : objectToDrop.name;

        Debug.Log("放下物件：" + displayName, this);

        heldObject = null;
        heldRigidbody = null;
        originalParent = null;

        heldColliders.Clear();
        originalColliderStates.Clear();
    }

    private void EnterAimMode()
    {
        if (heldObject == null)
            return;

        isAiming = true;
        Debug.Log("進入對準模式", this);
    }

    private void ExitAimMode()
    {
        isAiming = false;
        Debug.Log("退出對準模式，保留手上物件", this);
    }
}
