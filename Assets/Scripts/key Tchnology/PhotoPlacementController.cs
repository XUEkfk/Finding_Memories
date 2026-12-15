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

    private PlacementState state = PlacementState.Idle;

    private PlayerInteraction playerInteraction;
    private Transform cameraTransform;
    private Transform activePhoto;

    private PhotoPlacementAnchor currentAnchor;
    private Vector3 currentHitPoint;
    private bool hasValidTarget;

    public event Action<Transform> PlacementConfirmed;

    public bool IsPlacing => state == PlacementState.Placing;
    public bool HasValidTarget => hasValidTarget;

    private void Awake()
    {
        playerInteraction = GetComponent<PlayerInteraction>();

        // Inspector 未指定時，自動尋找場景中的 Generator。
        if (sceneGenerator == null)
        {
            sceneGenerator = FindFirstObjectByType<PhotoSceneGenerator>();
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

        activePhoto = photo;
        cameraTransform = cameraReference;

        currentAnchor = null;
        currentHitPoint = Vector3.zero;
        hasValidTarget = false;

        state = PlacementState.Placing;

        Debug.Log("進入照片對焦模式，可以轉動鏡頭尋找生成區域。", this);
        return true;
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
                currentHitPoint = hit.point;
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
    /// 照片本身不會移動。
    /// 生成位置使用 Ray 命中點，方向使用玩家水平面向。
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

        // 取得玩家目前水平面向，排除相機上下俯仰。
        Vector3 horizontalForward = cameraTransform.forward;
        horizontalForward.y = 0f;

        if (horizontalForward.sqrMagnitude < 0.001f)
        {
            Debug.LogWarning("無法取得有效的水平面向。", this);
            return;
        }

        horizontalForward.Normalize();

        Quaternion playerFacingRotation =
            Quaternion.LookRotation(horizontalForward, Vector3.up);

        Transform confirmedPhoto = activePhoto;

        // 使用 Ray 命中點生成，不移動照片。
        bool generated = sceneGenerator.TryGenerate(
            currentHitPoint,
            playerFacingRotation,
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
            Debug.LogError(
                "物件已生成，但清除玩家持有狀態失敗。",
                this
            );
            return;
        }

        // 只有成功生成後才刪除照片。
        Destroy(confirmedPhoto.gameObject);

        EndPlacement();

        Debug.Log(
            "照片生成成功！生成位置使用 Ray 命中點，照片已刪除。",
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

        EndPlacement();
        Debug.Log("取消對焦，照片已返回 HoldPosition。", this);
    }

    /// <summary>
    /// 結束對焦並清除目前的 Ray 命中資料。
    /// MouseController 不會被停用，鏡頭 Look 全程保持啟用。
    /// </summary>
    private void EndPlacement()
    {
        activePhoto = null;
        cameraTransform = null;
        currentAnchor = null;
        currentHitPoint = Vector3.zero;
        hasValidTarget = false;

        state = PlacementState.Idle;
    }
}
