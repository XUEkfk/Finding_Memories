
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 玩家移動控制。
/// 移動方向依照 Main Camera 的水平朝向計算。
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

    [Header("相機參考")]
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
            Debug.LogError("尚未指定 Input Action Asset", this);
            enabled = false;
            return;
        }

        playerMap = inputActionAsset.FindActionMap("Player", true);
        moveAction = playerMap.FindAction("Move", true);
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
        {
            moveInput = moveAction.ReadValue<Vector2>();
        }
    }

    private void FixedUpdate()
    {
        if (cameraTransform == null)
            return;

        Move();
        RotateWithCamera();
    }

    /// <summary>
    /// 根據相機朝向計算移動方向
    /// </summary>
    private void Move()
    {
        // 取得相機的水平前方
        Vector3 cameraForward = cameraTransform.forward;
        cameraForward.y = 0f;
        cameraForward.Normalize();

        // 取得相機的水平右方
        Vector3 cameraRight = Vector3.Cross(
            Vector3.up,
            cameraForward
        ).normalized;

        // 依照相機方向計算玩家移動方向
        Vector3 moveDirection =
            cameraForward * moveInput.y +
            cameraRight * moveInput.x;

        // 避免斜向移動速度增加
        moveDirection = Vector3.ClampMagnitude(
            moveDirection,
            1f
        );

        rb.MovePosition(
            rb.position +
            moveDirection * speed * Time.fixedDeltaTime
        );
    }

    /// <summary>
    /// 玩家水平朝向跟隨相機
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
