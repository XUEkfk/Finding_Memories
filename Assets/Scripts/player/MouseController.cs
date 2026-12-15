using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class MouseController : MonoBehaviour
{
    [Header("Cinemachine")]
    [SerializeField] private CinemachinePanTilt panTilt;

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Sensitivity")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float gamepadSensitivity = 180f;

    private InputAction lookAction;

    private void Awake()
    {
        lookAction = inputActions.FindActionMap("Player")
            .FindAction("Look");
    }

    private void OnEnable()
    {
        lookAction?.Enable();
    }

    private void OnDisable()
    {
        lookAction?.Disable();
    }

    private void Update()
    {
        if (panTilt == null || lookAction == null)
            return;

        Vector2 lookInput = lookAction.ReadValue<Vector2>();

        if (lookAction.activeControl == null)
            return;

        Vector2 rotation;

        // 滑鼠使用每幀移動量，不乘 DeltaTime
        if (lookAction.activeControl.device is Mouse)
        {
            rotation = lookInput * mouseSensitivity;
        }
        // 手把右搖桿使用時間控制旋轉速度
        else if (lookAction.activeControl.device is Gamepad)
        {
            rotation = lookInput * gamepadSensitivity * Time.deltaTime;
        }
        else
        {
            return;
        }

        // 水平旋轉
        var pan = panTilt.PanAxis;
        pan.Value = pan.ClampValue(pan.Value + rotation.x);
        panTilt.PanAxis = pan;

        // 垂直旋轉
        var tilt = panTilt.TiltAxis;
        tilt.Value = tilt.ClampValue(tilt.Value - rotation.y);
        panTilt.TiltAxis = tilt;
    }
}   