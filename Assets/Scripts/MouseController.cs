using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

/// <summary>
/// 專責讀取滑鼠與手把右搖桿的 Look 輸入，並控制 Cinemachine Pan/Tilt。
/// Player Input Action Map 由 playerController 統一啟用。
/// </summary>
public class MouseController : MonoBehaviour
{
    [Header("輸入設定")]
    [SerializeField] private InputActionAsset inputActionAsset;

    [Header("Cinemachine 3")]
    [SerializeField] private CinemachinePanTilt panTilt;

    [Header("視角靈敏度")]
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float gamepadLookSpeed = 140f;
    [SerializeField] private bool invertY = false;

    private InputAction lookAction;
    private float yaw;
    private float pitch;

    private void Awake()
    {
        if (inputActionAsset == null || panTilt == null)
        {
            Debug.LogError("MouseController：請指定 Input Action Asset 與 Cinemachine Pan Tilt。", this);
            enabled = false;
            return;
        }

        lookAction = inputActionAsset.FindActionMap("Player", true).FindAction("Look", true);

        yaw = panTilt.PanAxis.Value;
        pitch = panTilt.TiltAxis.Value;
    }

    private void OnEnable()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (lookAction == null || !lookAction.enabled)
            return;

        Vector2 lookInput = lookAction.ReadValue<Vector2>();
        bool usingGamepad = lookAction.activeControl != null
            && lookAction.activeControl.device is Gamepad;

        // 滑鼠 Delta 已是每幀位移，不乘 deltaTime；搖桿是持續輸入，需乘 deltaTime。
        float multiplier = usingGamepad
            ? gamepadLookSpeed * Time.deltaTime
            : mouseSensitivity;

        yaw += lookInput.x * multiplier;
        pitch += lookInput.y * multiplier * (invertY ? -1f : 1f);
        pitch = Mathf.Clamp(pitch, -70f, 70f);

        InputAxis panAxis = panTilt.PanAxis;
        panAxis.Value = yaw;
        panTilt.PanAxis = panAxis;

        InputAxis tiltAxis = panTilt.TiltAxis;
        tiltAxis.Value = pitch;
        panTilt.TiltAxis = tiltAxis;
    }

    private void OnDisable()
    {
        // 不在此處停用 Player Map，避免影響 playerController 的移動輸入。
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
