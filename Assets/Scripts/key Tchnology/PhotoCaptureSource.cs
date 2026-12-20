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

        return true;
    }

    public void BeginDetection()
    {
        if (!ValidateReferences())
            return;

        frustumDetector.DetectionCompleted -= HandleDetectionCompleted;
        frustumDetector.DetectionCompleted += HandleDetectionCompleted;
        frustumDetector.RunDetection();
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
        return sceneCutTest.GeneratedInsideObjects.Count > 0;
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
