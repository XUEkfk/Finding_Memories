using System;
using UnityEngine;

/// <summary>
/// 管理照片對焦、有效區域偵測、確認與取消。
/// Anchor 只負責標記有效生成區域，不負責移動照片。
/// </summary>
public class PhotoPlacementController : MonoBehaviour
{
    private enum PlacementState
    {
        Idle,
        Placing
    }

    [Header("Raycast 設定")]
    [SerializeField] private float rayDistance = 10f;
    [SerializeField] private LayerMask placementLayerMask = ~0;

    [Header("生成器")]
    [SerializeField] private PhotoSceneGenerator sceneGenerator;

    [Header("Issue #15 / A 端場景切割")]
    [SerializeField] private PhotoPlacementSceneCutter sceneCutter;

    [Header("目前照片的 Capture Camera 來源")]
    private PhotoCaptureSource activeCaptureSource;
    private PhotoTaskStage activeTaskStage;

    private PlacementState state = PlacementState.Idle;
    private bool cutRequested;

    private PlayerInteraction playerInteraction;
    private Transform cameraTransform;
    private Transform activePhoto;

    private PhotoPlacementAnchor currentAnchor;
    private bool hasValidTarget;

    public event Action<Transform> PlacementConfirmed;
    // * 只在 A/B 場景置換成功後通知共用任務流程。
    public event Action<PhotoTaskStage> PlacementConfirmedStage;

    public bool IsPlacing => state == PlacementState.Placing;
    public bool HasValidTarget => hasValidTarget;

    private void Awake()
    {
        playerInteraction = GetComponent<PlayerInteraction>();

        if (sceneGenerator == null)
            sceneGenerator = FindFirstObjectByType<PhotoSceneGenerator>();

        if (sceneCutter == null)
            sceneCutter = FindFirstObjectByType<PhotoPlacementSceneCutter>();
    }

    private void OnDestroy()
    {
        UnsubscribeActiveSource();
    }

    private void UnsubscribeActiveSource()
    {
        if (activeCaptureSource != null)
            activeCaptureSource.DetectionCompleted -= HandleDetectionCompleted;
    }

    [ContextMenu("Issue 15 / Prepare Destination Cut (Test Only)")]
    private void PrepareDestinationCutForTest()
    {
        if (!IsPlacing || activePhoto == null || cameraTransform == null)
        {
            Debug.LogWarning("請先拿起照片並進入對焦模式，再執行 #15 測試。", this);
            return;
        }

        if (activeCaptureSource == null || activeCaptureSource.CaptureCamera == null)
        {
            Debug.LogError("目前照片沒有有效的 Capture Camera，無法建立 A 端虛擬視錐。", this);
            return;
        }

        if (sceneCutter == null)
        {
            Debug.LogError("找不到 PhotoPlacementSceneCutter，請確認場景中已新增並指派。", this);
            return;
        }

        sceneCutter.TryPrepare(
            activeCaptureSource.CaptureCamera,
            cameraTransform,
            activePhoto
        );
    }

    [ContextMenu("Issue 15 / Clear Prepared Destination Cut")]
    private void ClearPreparedDestinationCutForTest()
    {
        if (sceneCutter != null)
            sceneCutter.ClearPreparedResults();
    }

    public void NotifyPhotoPickedUp(GameObject photo)
    {
        if (photo == null)
        {
            Debug.LogError("照片偵測未啟動：照片物件不存在。", this);
            return;
        }

        // * 防止非照片物件誤呼叫此入口，且不清除目前有效照片的偵測狀態。
        PhotoCaptureAssignment assignment =
            photo.GetComponent<PhotoCaptureAssignment>();

        if (assignment == null)
        {
            Debug.LogWarning(
                $"物件「{photo.name}」沒有 PhotoCaptureAssignment，略過照片偵測。",
                photo);
            return;
        }

        cutRequested = false;
        activeTaskStage = PhotoTaskStage.None;
        UnsubscribeActiveSource();
        activeCaptureSource = null;

        if (assignment == null || assignment.CaptureSource == null)
        {
            Debug.LogError(
                $"照片「{photo.name}」未指定 PhotoCaptureAssignment 或 PhotoCaptureSource。",
                photo);
            return;
        }

        activeCaptureSource = assignment.CaptureSource;
        activeTaskStage = assignment.TaskStage;
        activeCaptureSource.DetectionCompleted += HandleDetectionCompleted;

        if (!activeCaptureSource.BeginDetection())
        {
            UnsubscribeActiveSource();
            activeCaptureSource = null;
            Debug.LogError("照片偵測未啟動：來源無法接受新的偵測工作。", photo);
        }
    }

    private void Update()
    {
        if (!IsPlacing)
            return;

        UpdatePlacementTarget();
    }

    public bool BeginPlacement(Transform photo, Transform cameraReference)
    {
        if (IsPlacing)
        {
            Debug.LogWarning("照片已經在對焦模式中。", this);
            return false;
        }

        if (photo == null || cameraReference == null)
        {
            Debug.LogError("無法開始對焦：照片或相機參考不存在。", this);
            return false;
        }

        if (activeCaptureSource == null)
        {
            Debug.LogError(
                "無法開始對焦：目前照片沒有有效的 PhotoCaptureSource 指派。",
                photo);
            return false;
        }

        activePhoto = photo;
        cameraTransform = cameraReference;

        currentAnchor = null;
        hasValidTarget = false;

        state = PlacementState.Placing;
        RequestCutForAimMode();

        Debug.Log("進入照片對焦模式，可以轉動鏡頭尋找生成區域。", this);
        return true;
    }

    private void RequestCutForAimMode()
    {
        if (activeCaptureSource == null)
        {
            Debug.LogError("照片對焦切割未啟動：目前照片沒有有效的 PhotoCaptureSource。", this);
            return;
        }

        if (activeCaptureSource.HasDetectionResult)
        {
            if (!activeCaptureSource.TryCutDetectedCandidates())
                Debug.LogError("照片對焦切割失敗：來源未能產生 Inside 結果。", this);
            return;
        }

        if (activeCaptureSource.IsDetecting)
        {
            cutRequested = true;
            return;
        }

        Debug.LogError("照片對焦切割未啟動：尚未取得本次拿起照片後的偵測結果。", this);
    }

    private void HandleDetectionCompleted(bool success)
    {
        if (!cutRequested)
            return;

        cutRequested = false;

        if (!success)
        {
            Debug.LogError("照片偵測失敗，取消本次對焦切割。", this);
            return;
        }

        if (state == PlacementState.Placing && activeCaptureSource != null)
        {
            if (!activeCaptureSource.TryCutDetectedCandidates())
                Debug.LogError("照片偵測完成，但切割未能產生 Inside 結果。", this);
        }
    }

    private void UpdatePlacementTarget()
    {
        hasValidTarget = false;
        currentAnchor = null;

        if (cameraTransform == null)
            return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

        bool hitSomething = Physics.Raycast(
            ray,
            out RaycastHit hit,
            rayDistance,
            placementLayerMask,
            QueryTriggerInteraction.Collide
        );

        if (hitSomething)
        {
            PhotoPlacementAnchor anchor =
                hit.collider.GetComponentInParent<PhotoPlacementAnchor>();

            if (anchor != null)
            {
                currentAnchor = anchor;
                hasValidTarget = true;
            }
        }

        Debug.DrawRay(
            ray.origin,
            ray.direction * rayDistance,
            hasValidTarget ? Color.green : Color.red
        );
    }

    /// <summary>
    /// #15 交易協調器：
    /// A Outside 替換物件與 B Inside 生成物件都準備完成後才提交。
    /// 任一步驟失敗，回復 A 原物件並清除 B 暫存結果。
    /// </summary>
    public void ConfirmPlacement()
    {
        if (!IsPlacing || activePhoto == null)
            return;

        UpdatePlacementTarget();

        if (!hasValidTarget || currentAnchor == null)
        {
            Debug.LogWarning("目前沒有瞄準有效生成區域，無法確認。", this);
            return;
        }

        if (playerInteraction == null)
        {
            Debug.LogError("找不到 PlayerInteraction。", this);
            return;
        }

        if (sceneGenerator == null || sceneCutter == null)
        {
            Debug.LogError("找不到 PhotoSceneGenerator 或 PhotoPlacementSceneCutter。", this);
            return;
        }

        if (playerInteraction.HeldObject != activePhoto.gameObject ||
            !playerInteraction.IsAiming)
        {
            Debug.LogError("玩家持有狀態異常，無法生成。", this);
            return;
        }

        if (activeCaptureSource == null || activeCaptureSource.CaptureCamera == null)
        {
            Debug.LogError("找不到目前照片的 Capture Source 或 Capture Camera。", this);
            return;
        }

        Transform confirmedPhoto = activePhoto;
        PhotoTaskStage confirmedTaskStage = activeTaskStage;
        PhotoSceneGenerator.PreparedGeneration preparedB = null;
        bool aCommitStarted = false;

        // Phase 1：依目前照片來源與玩家相機，準備 A 端 Outside 結果。
        if (!sceneCutter.TryPrepare(
            activeCaptureSource.CaptureCamera,
            cameraTransform,
            confirmedPhoto))
        {
            Debug.LogError("Phase 1 失敗：A 場景切割準備未完成，原場景保持不變。", this);
            return;
        }

        if (!sceneCutter.TryCreateReplacementObjects(out string aPrepareError))
        {
            sceneCutter.ClearPreparedResults();
            Debug.LogError("Phase 1 失敗：建立 A Outside 替換物件失敗。" + aPrepareError, this);
            return;
        }

        // Phase 2：建立 B Inside 世界座標副本，但先保持 inactive。
        if (!sceneGenerator.TryPrepareCutResults(
            activeCaptureSource.GeneratedInsideObjects,
            cameraTransform,
            confirmedPhoto,
            out preparedB,
            out string bPrepareError))
        {
            sceneCutter.ClearPreparedResults();
            Debug.LogError("Phase 2 失敗：B Inside 幾何準備失敗。" + bPrepareError, this);
            return;
        }

        // Phase 3：先切換 A，再啟用 B；任何失敗都回復 A。
        if (!sceneCutter.BeginCommit(out string aCommitError))
        {
            sceneGenerator.RollbackPreparedGeneration(preparedB);
            sceneCutter.ClearPreparedResults();
            Debug.LogError("Phase 3 失敗：A 場景提交失敗。" + aCommitError, this);
            return;
        }

        aCommitStarted = true;

        if (!sceneGenerator.CommitPreparedGeneration(preparedB, out string bCommitError))
        {
            sceneCutter.RollbackCommit();
            sceneGenerator.RollbackPreparedGeneration(preparedB);
            sceneCutter.ClearPreparedResults();
            Debug.LogError(
                "Phase 3 失敗：B 場景提交失敗，已回復 A 原始物件。" + bCommitError,
                this);
            return;
        }

        // 所有幾何已提交後，才消耗玩家持有照片。
        if (!playerInteraction.ConsumeHeldPhoto(confirmedPhoto))
        {
            sceneGenerator.RollbackPreparedGeneration(preparedB);
            sceneCutter.RollbackCommit();
            sceneCutter.ClearPreparedResults();
            Debug.LogError(
                "照片持有狀態清除失敗，已回復 A 原始物件並移除 B 生成結果。",
                this);
            return;
        }

        // Consume 成功後，完成 A 原物件清理；此後不再執行回復。
        sceneCutter.CompleteCommit();
        aCommitStarted = false;

        activeCaptureSource.RestoreDetectedBodies();
        activeCaptureSource.ClearGeneratedResults();

        Destroy(confirmedPhoto.gameObject);

        UnsubscribeActiveSource();
        activeCaptureSource = null;
        EndPlacement();

        Debug.Log(
            "Issue #15 場景置換提交成功：A Outside 已保留、A Inside 已移除，B Inside 已放入世界座標。",
            this);

        PlacementConfirmed?.Invoke(confirmedPhoto);
        // * 傳遞照片階段，不讓任務管理器依賴即將銷毀的照片物件。
        PlacementConfirmedStage?.Invoke(confirmedTaskStage);
    }

    public void CancelPlacement()
    {
        if (!IsPlacing)
            return;

        if (playerInteraction == null)
        {
            Debug.LogError("找不到 PlayerInteraction，無法恢復照片。", this);
            return;
        }

        bool restored =
            playerInteraction.ReturnPhotoToHoldPosition(activePhoto);

        if (!restored)
        {
            Debug.LogError(
                "照片無法返回 HoldPosition，保留目前對焦狀態。",
                this);
            return;
        }

        cutRequested = false;

        if (activeCaptureSource != null)
        {
            // * 先停用並清除暫存副本，避免原始物件恢復物理前仍與副本碰撞。
            activeCaptureSource.ClearGeneratedResults();
            activeCaptureSource.RestoreDetectedBodies();
        }

        EndPlacement();
        Debug.Log("取消對焦，照片已返回 HoldPosition；原始物件物理狀態已還原，暫存切割副本已清除。", this);
    }

    private void EndPlacement()
    {
        activePhoto = null;
        activeTaskStage = PhotoTaskStage.None;
        cameraTransform = null;
        currentAnchor = null;
        hasValidTarget = false;
        state = PlacementState.Idle;
    }
}
