using System;
using UnityEngine;

/// <summary>
/// 一組 Capture Camera 的共用來源流程：偵測器與切割器各自成對管理。
/// 每個來源元件只管理自己的執行期偵測與切割結果。
/// </summary>
[DisallowMultipleComponent]
public class PhotoCaptureSource : MonoBehaviour
{
    [Header("Capture Camera 流程")]
    [SerializeField] private Camera captureCamera;
    [SerializeField] private PhotoFrustumDetector frustumDetector;
    [SerializeField] private PhotoFrustumSceneCutTest sceneCutTest;

    public Camera CaptureCamera => captureCamera;
    public PhotoFrustumDetector Detector => frustumDetector;
    public PhotoFrustumSceneCutTest SceneCutTest => sceneCutTest;
    public bool HasDetectionResult => frustumDetector != null && frustumDetector.HasDetectionResult;
    public bool IsDetecting => frustumDetector != null && frustumDetector.IsDetecting;

    public event Action<bool> DetectionCompleted;

    private void Awake()
    {
        ValidateReferences();
    }

    private bool ValidateReferences()
    {
        if (captureCamera == null || frustumDetector == null || sceneCutTest == null)
        {
            Debug.LogError(
                "PhotoCaptureSource：請在 Inspector 指定 Capture Camera、Detector 與 SceneCutTest。",
                this);
            return false;
        }

        if (frustumDetector.CaptureCamera != captureCamera)
        {
            Debug.LogError(
                "PhotoCaptureSource：指定的 Capture Camera 與 Detector 內部相機不一致。",
                this);
            return false;
        }

        if (sceneCutTest.Detector != frustumDetector)
        {
            Debug.LogError(
                "PhotoCaptureSource：SceneCutTest 與 Detector 未指向同一組偵測器。",
                this);
            return false;
        }

        return true;
    }

    public bool BeginDetection()
    {
        if (!ValidateReferences())
            return false;

        // 同一來源尚有偵測工作時，不接受新照片的請求，避免共用候選資料交叉。
        if (frustumDetector.IsDetecting)
        {
            Debug.LogWarning("PhotoCaptureSource：上一輪偵測尚未完成，拒絕新的偵測請求。", this);
            return false;
        }

        frustumDetector.DetectionCompleted -= HandleDetectionCompleted;
        frustumDetector.DetectionCompleted += HandleDetectionCompleted;
        frustumDetector.RunDetection();
        return frustumDetector.IsDetecting;
    }

    private void HandleDetectionCompleted(bool success)
    {
        DetectionCompleted?.Invoke(success);
    }

    public bool TryCutDetectedCandidates()
    {
        if (!ValidateReferences() || !frustumDetector.HasDetectionResult)
            return false;

        if (sceneCutTest.GeneratedInsideObjects.Count > 0)
            return true;

        sceneCutTest.CutAllDetectedCandidates();

        if (sceneCutTest.GeneratedInsideObjects.Count > 0)
            return true;

        // 沒有 Inside 結果時清除可能產生的 Outside 暫存，讓來源可以安全重試。
        sceneCutTest.ClearGeneratedResults();
        return false;
    }

    public System.Collections.Generic.IReadOnlyList<GameObject> GeneratedInsideObjects
    {
        get
        {
            return sceneCutTest != null
                ? sceneCutTest.GeneratedInsideObjects
                : Array.Empty<GameObject>();
        }
    }

    // * 將偵測期間暫時固定的原始 Rigidbody 還原。
    public void RestoreDetectedBodies()
    {
        if (frustumDetector != null)
            frustumDetector.RestoreDynamicBodies();
    }

    public void ClearGeneratedResults()
    {
        if (sceneCutTest != null)
            sceneCutTest.ClearGeneratedResults();
    }

    private void OnDestroy()
    {
        if (frustumDetector != null)
            frustumDetector.DetectionCompleted -= HandleDetectionCompleted;
    }
}
