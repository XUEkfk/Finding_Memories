using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 只負責讀取輸入、移動、旋轉。
/// 撿取 / 丟出委託給 InteractHandler。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(InteractHandler))]
public class playerController : MonoBehaviour
{
    [Header("移動設定")]
    public float Speed = 5f;
    public float RotationSpeed = 10f;

    [Header("輸入")]
    public InputActionAsset _InputActionAsset;

    private Rigidbody rb;
    private InteractHandler interactHandler;

    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction interactAction;

    private Vector3 moveDirection;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        interactHandler = GetComponent<InteractHandler>();

        playerMap     = _InputActionAsset.FindActionMap("Player");
        moveAction    = playerMap.FindAction("Move");
        interactAction = playerMap.FindAction("Interact");
    }

    private void OnEnable()  => playerMap.Enable();
    private void OnDisable() => playerMap.Disable();

    void Update()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        moveDirection = new Vector3(input.x, 0, input.y).normalized;
    }

    void FixedUpdate()
    {
        if (interactAction.WasPressedThisFrame())
            interactHandler.TryPickup();

        if (Input.GetKeyUp(KeyCode.F))
            interactHandler.Drop();

        Move();
        Rotate();
    }

    private void Move()
    {
        Vector3 target = rb.position + moveDirection * Speed * Time.fixedDeltaTime;
        rb.MovePosition(target);
    }

    private void Rotate()
    {
        if (moveDirection == Vector3.zero) return;

        Quaternion targetRot  = Quaternion.LookRotation(moveDirection);
        Quaternion smoothRot  = Quaternion.Slerp(rb.rotation, targetRot, RotationSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(smoothRot);
    }
}
