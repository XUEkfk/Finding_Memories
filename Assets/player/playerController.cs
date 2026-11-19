using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家主控制器。
/// 負責玩家移動與輸入主控；物件互動交由 PlayerInteraction。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerInteraction))]
public class playerController : MonoBehaviour
{
    [Header("移動設定")] [SerializeField] private float speed = 5f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("輸入設定")] [SerializeField] private InputActionAsset inputActionAsset;

    [Header("相機參考")] [SerializeField] private Transform cameraTransform;

    [Header("物件定位點")] [SerializeField] private Transform holdPosition;
    [SerializeField] private Transform focusPosition;

    private Rigidbody rb;
    private PlayerInteraction interaction;

    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction interactAction;
    private InputAction cancelInteractionAction;

    private Vector2 moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        interaction = GetComponent<PlayerInteraction>();

        if (interaction == null)
            interaction = gameObject.AddComponent<PlayerInteraction>();

        // 確保玩家具備照片擺放流程控制器。
        // Anchor 仍需在場景中配置 PhotoPlacementAnchor 元件。
        if (GetComponent<PhotoPlacementController>() == null)
            gameObject.AddComponent<PhotoPlacementController>();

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

// 自動尋找玩家頭部底下的物件定位點
        if (holdPosition == null)
            holdPosition = transform.Find("head/HoldPosition");

        if (focusPosition == null)
            focusPosition = transform.Find("head/FocusPosition");

        if (holdPosition == null || focusPosition == null)
        {
            Debug.LogError("找不到 HoldPosition 或 FocusPosition，請檢查玩家階層與物件名稱。", this);
            enabled = false;
            return;
        }

// 確認相機是否存在
        if (cameraTransform == null)
        {
            Debug.LogError("尚未指定 Main Camera", this);
            enabled = false;
            return;
        }

// 將兩個定位點移到實際相機底下
// true 代表保留原本的世界位置、旋轉與尺寸
        holdPosition.SetParent(cameraTransform, true);
        focusPosition.SetParent(cameraTransform, true);

// 初始化互動功能
        interaction.Initialize(
            interactAction,
            cancelInteractionAction,
            cameraTransform,
            holdPosition,
            focusPosition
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

        interaction?.ProcessInput();
    }

    private void FixedUpdate()
    {
        if (cameraTransform == null)
            return;

        if (interaction != null && interaction.IsAiming)
            return;

        Move();
        RotateWithCamera();
    }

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