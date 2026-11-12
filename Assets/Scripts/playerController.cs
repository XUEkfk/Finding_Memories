using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家移動控制：移動方向依照目前鏡頭的水平朝向計算。
/// 視角輸入由 MouseController 負責。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class playerController : MonoBehaviour
{
    [Header("移動設定")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("輸入設定")]
    [SerializeField] private InputActionAsset inputActionAsset;

    [Header("鏡頭參考")]
    [SerializeField] private Transform cameraTransform;

    private Rigidbody rb;
    private InputActionMap playerMap;
    private InputAction moveAction;
    private Vector2 moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        if (inputActionAsset == null)
        {
            Debug.LogError("playerController：尚未指定 Input Action Asset。", this);
            enabled = false;
            return;
        }

        playerMap = inputActionAsset.FindActionMap("Player", true);
        moveAction = playerMap.FindAction("Move", true);
    }

    private void OnEnable()
    {
        if (playerMap != null)
            playerMap.Enable();
    }

    private void OnDisable()
    {
        if (playerMap != null)
            playerMap.Disable();
    }

    private void Update()
    {
        if (moveAction != null)
            moveInput = moveAction.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        if (cameraTransform == null)
            return;

        Move();
        RotateWithCamera();
    }

    private void Move()
    {
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        // 垂直分量歸零，避免鏡頭往上或往下看時影響地面移動。
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 direction = forward * moveInput.y + right * moveInput.x;
        direction = Vector3.ClampMagnitude(direction, 1f);

        rb.MovePosition(rb.position + direction * speed * Time.fixedDeltaTime);
    }

    private void RotateWithCamera()
    {
        // 第一人稱角色的水平朝向跟隨鏡頭，不再依照移動方向轉向。
        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(forward.normalized);
        Quaternion smoothRotation = Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(smoothRotation);
    }
}
