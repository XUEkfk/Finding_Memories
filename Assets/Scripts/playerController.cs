using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家主控制器。
/// 負責玩家移動與輸入主控；物件互動交由 PlayerInteractionController。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerInteractionController))]
public class playerController : MonoBehaviour
{
    [Header("移動設定")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("輸入設定")]
    [SerializeField] private InputActionAsset inputActionAsset;

    [Header("相機參考")]
    [SerializeField] private Transform cameraTransform;

    private Rigidbody rb;
    private PlayerInteractionController interactionController;

    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction interactAction;
    private InputAction cancelInteractionAction;

    private Vector2 moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        interactionController = GetComponent<PlayerInteractionController>();

        // 既有場景中的 player 物件不一定會因為新增 RequireComponent 而自動補上元件。
        // 若缺少互動子控制器，主控在執行時自動建立，避免場景漏掛元件。
        if (interactionController == null)
            interactionController = gameObject.AddComponent<PlayerInteractionController>();

        if (inputActionAsset == null)
        {
            Debug.LogError("尚未指定 Input Action Asset", this);
            enabled = false;
            return;
        }

        playerMap = inputActionAsset.FindActionMap("Player", true);

        moveAction = playerMap.FindAction("Move", true);
        interactAction = playerMap.FindAction("Interact", true);
        cancelInteractionAction = playerMap.FindAction("CancelInteraction", true);

        interactionController.Initialize(
            interactAction,
            cancelInteractionAction,
            cameraTransform
        );
    }

    private void OnEnable()
    {
        playerMap?.Enable();
    }

    private void OnDisable()
    {
        playerMap?.Disable();
    }

    private void Update()
    {
        if (moveAction != null)
            moveInput = moveAction.ReadValue<Vector2>();

        interactionController?.ProcessInput();
    }

    private void FixedUpdate()
    {
        if (cameraTransform == null)
            return;

        // 對準模式時暫停玩家移動；鏡頭仍由 MouseController 控制。
        if (interactionController != null && interactionController.IsAiming)
            return;

        Move();
        RotateWithCamera();
    }

    /// <summary>
    /// 根據相機朝向計算移動方向。
    /// </summary>
    private void Move()
    {
        Vector3 cameraForward = cameraTransform.forward;
        cameraForward.y = 0f;
        cameraForward.Normalize();

        Vector3 cameraRight = Vector3.Cross(
            Vector3.up,
            cameraForward
        ).normalized;

        Vector3 moveDirection =
            cameraForward * moveInput.y +
            cameraRight * moveInput.x;

        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        rb.MovePosition(
            rb.position + moveDirection * speed * Time.fixedDeltaTime
        );
    }

    /// <summary>
    /// 玩家水平朝向跟隨相機。
    /// </summary>
    private void RotateWithCamera()
    {
        Vector3 cameraForward = cameraTransform.forward;
        cameraForward.y = 0f;

        if (cameraForward.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(cameraForward.normalized);

        Quaternion smoothRotation = Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(smoothRotation);
    }
}
