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

    // * #15 A 端場景切割準備器；目前只測試與暫存，不提交場景變更。
    [Header("Issue #15 / A 端場景切割")]
    [SerializeField] private PhotoPlacementSceneCutter sceneCutter;

    [Header("目前照片的 Capture Camera 來源")]
    private PhotoCaptureSource activeCaptureSource;

    private PlacementState state = PlacementState.Idle;
    private bool cutRequested;

    private PlayerInteraction playerInteraction;
    private Transform cameraTransform;
    private Transform activePhoto;

    private PhotoPlacementAnchor currentAnchor;
    private bool hasValidTarget;

    public event Action<Transform> PlacementConfirmed;

    public bool IsPlacing => state == PlacementState.Placing;
    public bool HasValidTarget => hasValidTarget;

    private void Awake()
    {
        playerInteraction = GetComponent<PlayerInteraction>();

        // Inspector 未指定時，自動尋找場景中的 Generator。
        if (sceneGenerator == null)
            sceneGenerator = FindFirstObjectByType<PhotoSceneGenerator>();

        // * Inspector 未指定時，自動尋找 #15 場景切割準備器。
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

    /// <summary>
    /// Issue #15 測試入口：在 Play Mode 且照片正在對焦時，
    /// 只準備 A 場景切割結果，不刪除或替換任何原始物件。
    /// </summary>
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

    /// <summary>
    /// 清除 #15 測試產生的暫存 Mesh，不影響場景原始物件。
    /// </summary>
    [ContextMenu("Issue 15 / Clear Prepared Destination Cut")]
    private void ClearPreparedDestinationCutForTest()
    {
        if (sceneCutter != null)
            sceneCutter.ClearPreparedResults();
    }

    /// <summary>
    /// 玩家拿起可對焦照片時呼叫：只啟動偵測，不執行切割。
    /// </summary>
    public void NotifyPhotoPickedUp(GameObject photo)
    {
        cutRequested = false;
        UnsubscribeActiveSource();
        activeCaptureSource = null;

        if (photo == null)
        {
            Debug.LogError("照片偵測未啟動：照片物件不存在。", this);
            return;
        }

        PhotoCaptureAssignment assignment =
            photo.GetComponent<PhotoCaptureAssignment>();

        if (assignment == null || assignment.CaptureSource == null)
        {
            Debug.LogError(
                $"照片「{photo.name}」未指定 PhotoCaptureAssignment 或 PhotoCaptureSource。",
                photo);
            return;
        }

        activeCaptureSource = assignment.CaptureSource;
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

    /// <summary>
    /// 開始對焦。
    /// 照片維持在 FocusPosition，不會被 Anchor 移動。
    /// </summary>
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

        // * 進入對焦模式才要求切割；若偵測尚未完成，等完成事件再執行。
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

    /// <summary>
    /// 每幀從相機中心向前發射 Ray。
    /// 只有命中 PhotoPlacementAnchor 才是有效生成位置。
    /// </summary>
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

        // Scene 視窗除錯線：綠色代表有效區域，紅色代表無效。
        Debug.DrawRay(
            ray.origin,
            ray.direction * rayDistance,
            hasValidTarget ? Color.green : Color.red
        );
    }

    /// <summary>
    /// 確認照片生成。
    /// Anchor 只驗證瞄準位置是否有效，不參與切割結果的座標定位。
    /// </summary>
    public void ConfirmPlacement()
    {
        if (!IsPlacing || activePhoto == null)
            return;

        // 確認前重新計算 Ray，避免使用上一幀的命中位置。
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

        if (sceneGenerator == null)
        {
            Debug.LogError("找不到 PhotoSceneGenerator。", this);
            return;
        }

        // 確認玩家仍持有正在對焦的照片。
        if (playerInteraction.HeldObject != activePhoto.gameObject ||
            !playerInteraction.IsAiming)
        {
            Debug.LogError("玩家持有狀態異常，無法生成。", this);
            return;
        }

        Transform confirmedPhoto = activePhoto;

        // * #13 → #15：將 Capture Camera 座標系的 Inside 結果複製到玩家 B Camera。
        if (activeCaptureSource == null)
        {
            Debug.LogError("找不到目前照片的 PhotoCaptureSource，無法取得切割結果。", this);
            return;
        }

        bool generated = sceneGenerator.TryGenerateCutResults(
            activeCaptureSource.GeneratedInsideObjects,
            cameraTransform,
            confirmedPhoto
        );

        if (!generated)
        {
            Debug.LogWarning(
                "生成失敗，照片保留在 FocusPosition，可以重新瞄準。",
                this
            );
            return;
        }

        // Generator 成功後，才清除玩家持有狀態。
        if (!playerInteraction.ConsumeHeldPhoto(confirmedPhoto))
        {
            // * 玩家持有狀態未能清除時，回滾本次 B Camera 副本，避免留下無法重試的結果。
            sceneGenerator.RemoveGeneratedScene(confirmedPhoto);

            Debug.LogError(
                "物件已生成，但清除玩家持有狀態失敗；已回滾本次 B Camera 副本。",
                this
            );
            return;
        }

        // * 玩家持有狀態也成功清除後，才還原原始物件的 Dynamic Rigidbody。
        activeCaptureSource.RestoreDetectedBodies();

        // * B Camera 已有獨立 Mesh 副本，成功交接後即可清除 #13 的暫存來源結果。
        activeCaptureSource.ClearGeneratedResults();

        // 只有成功生成後才刪除照片。
        Destroy(confirmedPhoto.gameObject);

        UnsubscribeActiveSource();
        activeCaptureSource = null;
        EndPlacement();

        Debug.Log(
            "照片生成成功！切割結果已複製到 B Camera，照片已刪除。",
            this
        );

        PlacementConfirmed?.Invoke(confirmedPhoto);
    }

    /// <summary>
    /// 取消對焦，將照片恢復到 HoldPosition。
    /// </summary>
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
                this
            );
            return;
        }

        cutRequested = false;

        // * 取消對焦只還原偵測期間暫時固定的 Rigidbody。
        // * 保留 #13 的切割結果，讓照片下次進入對焦時仍可使用。
        if (activeCaptureSource != null)
        {
            activeCaptureSource.RestoreDetectedBodies();
        }

        // * 保留 activeCaptureSource 與事件訂閱；照片仍持有同一份偵測／切割結果，
        // * 下次進入對焦時可直接重用，不需要重新執行 Capture Camera 偵測。
        EndPlacement();
        Debug.Log("取消對焦，照片已返回 HoldPosition；Capture Source 與切割結果保留。", this);
    }

    /// <summary>
    /// 結束對焦並清除目前的有效目標資料。
    /// MouseController 不會被停用，鏡頭 Look 全程保持啟用。
    /// </summary>
    private void EndPlacement()
    {
        activePhoto = null;
        cameraTransform = null;
        currentAnchor = null;
        hasValidTarget = false;

        state = PlacementState.Idle;
    }
}
