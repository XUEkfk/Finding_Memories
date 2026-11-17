
using System;
using UnityEngine;

/// <summary>
/// 管理照片對焦與擺放流程。
/// 負責進入、Anchor 初始定位、確認與取消。
/// </summary>
public class PhotoPlacementController : MonoBehaviour
{
    private enum PlacementState
    {
        Idle,
        Placing
    }

    private PlacementState state = PlacementState.Idle;

    private PlayerInteraction playerInteraction;
    private MouseController mouseController;
    private PhotoPlacementAnchor anchor;

    private Transform activePhoto;

    private bool wasMouseControllerEnabled;
    private bool hasValidAnchor;

    public event Action<Transform> PlacementConfirmed;

    public bool IsPlacing => state == PlacementState.Placing;

    // 是否有可用的 Anchor
    public bool HasValidAnchor => hasValidAnchor;

    private void Awake()
    {
        playerInteraction = GetComponent<PlayerInteraction>();
        mouseController = GetComponent<MouseController>();

        FindAnchor();
    }

    /// <summary>
    /// 開始照片對焦與擺放。
    /// 沒有 Anchor 也允許進入。
    /// </summary>
    public bool BeginPlacement(Transform photo)
    {
        if (IsPlacing)
        {
            Debug.LogWarning("照片已經在擺放模式中。", this);
            return false;
        }

        if (photo == null)
        {
            Debug.LogError("無法開始對焦：照片不存在。", this);
            return false;
        }

        activePhoto = photo;

        // 重新確認場景中是否有有效 Anchor
        hasValidAnchor = FindAnchor();

        if (hasValidAnchor)
        {
            // 先解除與 FocusPosition 的父子關係
            // 保留目前世界座標，再套用 Anchor 的世界座標
            activePhoto.SetParent(null, true);

            anchor.ApplyInitialPose(activePhoto);

            Debug.Log("找到 Anchor，照片已完成初始定位。", this);
        }
        else
        {
            // 沒有 Anchor 時，不移動照片
            // 照片維持在 FocusPosition
            Debug.LogWarning(
                "目前沒有有效 Anchor，照片維持在對焦位置，無法確認擺放。",
                this
            );
        }

        // 暫停鏡頭 Look
        if (mouseController != null)
        {
            wasMouseControllerEnabled = mouseController.enabled;
            mouseController.enabled = false;
        }
        else
        {
            wasMouseControllerEnabled = false;

            Debug.LogWarning(
                "找不到 MouseController，無法暫停鏡頭 Look。",
                this
            );
        }

        state = PlacementState.Placing;

        Debug.Log("進入照片對焦模式。", this);

        return true;
    }

    /// <summary>
    /// 確認照片擺放。
    /// 沒有有效 Anchor 時禁止確認。
    /// </summary>
    public void ConfirmPlacement()
    {
        if (!IsPlacing || activePhoto == null)
            return;

        if (!hasValidAnchor || anchor == null)
        {
            Debug.LogWarning(
                "沒有有效 Anchor，無法確認照片擺放。",
                this
            );

            return;
        }

        Transform confirmedPhoto = activePhoto;

        if (playerInteraction == null ||
            !playerInteraction.ReleasePhotoAtPlacement())
        {
            Debug.LogError(
                "照片釋放失敗，維持目前對焦狀態。",
                this
            );

            return;
        }

        EndPlacement();

        Debug.Log("照片擺放確認完成。", this);

        PlacementConfirmed?.Invoke(confirmedPhoto);
    }

    /// <summary>
    /// 取消擺放，照片回到 HoldPosition。
    /// </summary>
    public void CancelPlacement()
    {
        if (!IsPlacing)
            return;

        if (playerInteraction == null)
        {
            Debug.LogError(
                "找不到 PlayerInteraction，無法恢復照片。",
                this
            );

            return;
        }

        // 明確指定目前正在處理的照片
        bool restored =
            playerInteraction.ReturnPhotoToHoldPosition(activePhoto);

        if (!restored)
        {
            Debug.LogError(
                "照片無法返回 HoldPosition，保留目前擺放狀態。",
                this
            );

            return;
        }

        EndPlacement();

        Debug.Log("取消擺放，照片已返回 HoldPosition。", this);
    }

    /// <summary>
    /// 結束擺放並恢復鏡頭。
    /// </summary>
    private void EndPlacement()
    {
        activePhoto = null;
        state = PlacementState.Idle;

        if (mouseController != null)
            mouseController.enabled = wasMouseControllerEnabled;

        hasValidAnchor = false;
    }

    /// <summary>
    /// 尋找場景中唯一的 Anchor。
    /// </summary>
    private bool FindAnchor()
    {
        PhotoPlacementAnchor[] anchors =
            FindObjectsByType<PhotoPlacementAnchor>(
                FindObjectsSortMode.None
            );

        if (anchors.Length == 1)
        {
            anchor = anchors[0];
            return true;
        }

        anchor = null;

        if (anchors.Length == 0)
        {
            Debug.LogWarning(
                "場景中沒有 PhotoPlacementAnchor。",
                this
            );
        }
        else
        {
            Debug.LogError(
                "場景中存在多個 PhotoPlacementAnchor，無法判斷使用哪一個。",
                this
            );
        }

        return false;
    }
}
