using System;
using UnityEngine;

/// <summary>
/// 管理照片擺放流程的進入、確認與取消。
/// 照片實際移動、旋轉由後續 PhotoPlacementManipulator 負責。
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

    /// <summary>
    /// 照片確認擺放時觸發，傳出最後的 Transform。
    /// 後續 Issue 可在此銜接範圍驗證與 3D 生成。
    /// </summary>
    public event Action<Transform> PlacementConfirmed;

    public bool IsPlacing => state == PlacementState.Placing;

    private void Awake()
    {
        playerInteraction = GetComponent<PlayerInteraction>();
        mouseController = GetComponent<MouseController>();
        FindAnchor();
    }

    /// <summary>
    /// 開始照片擺放。找不到唯一 Anchor 時會拒絕進入。
    /// </summary>
    public bool BeginPlacement(Transform photo)
    {
        if (IsPlacing)
        {
            Debug.LogWarning("照片擺放流程已經啟動。", this);
            return false;
        }

        if (photo == null)
        {
            Debug.LogError("無法開始照片擺放：照片 Transform 不存在。", this);
            return false;
        }

        if (anchor == null)
            FindAnchor();

        if (anchor == null)
        {
            Debug.LogError(
                "無法開始照片擺放：場景中必須有且只有一個 PhotoPlacementAnchor。",
                this
            );
            return false;
        }

        activePhoto = photo;
        anchor.ApplyInitialPose(activePhoto);

        // 暫停滑鼠與手把鏡頭 Look；不直接修改 Cinemachine Target。
        if (mouseController != null)
        {
            wasMouseControllerEnabled = mouseController.enabled;
            mouseController.enabled = false;
        }
        else
        {
            wasMouseControllerEnabled = false;
            Debug.LogWarning("玩家身上找不到 MouseController，鏡頭 Look 無法由本流程暫停。", this);
        }

        state = PlacementState.Placing;
        Debug.Log("照片擺放流程已開始。", this);
        return true;
    }

    /// <summary>
    /// 確認目前照片位置，釋放照片並傳出最後 Transform。
    /// 本階段尚未執行 Anchor 範圍／碰撞驗證或 3D 生成。
    /// </summary>
    public void ConfirmPlacement()
    {
        if (!IsPlacing || activePhoto == null)
            return;

        Transform confirmedPhoto = activePhoto;

        if (playerInteraction == null ||
            !playerInteraction.ReleasePhotoAtPlacement())
        {
            Debug.LogError("確認照片擺放失敗：無法釋放目前持有的照片。", this);
            return;
        }

        EndPlacement();

        Debug.Log("照片擺放已確認。", this);
        PlacementConfirmed?.Invoke(confirmedPhoto);
    }

    /// <summary>
    /// 取消擺放，照片回到 HoldPosition，不刪除照片。
    /// </summary>
    public void CancelPlacement()
    {
        if (!IsPlacing)
            return;

        if (playerInteraction != null)
            playerInteraction.ReturnPhotoToHoldPosition();

        EndPlacement();
        Debug.Log("照片擺放已取消，照片已回到持有位置。", this);
    }

    private void EndPlacement()
    {
        activePhoto = null;
        state = PlacementState.Idle;

        if (mouseController != null)
            mouseController.enabled = wasMouseControllerEnabled;
    }

    private void FindAnchor()
    {
        PhotoPlacementAnchor[] anchors =
            FindObjectsByType<PhotoPlacementAnchor>(FindObjectsSortMode.None);

        if (anchors.Length == 1)
        {
            anchor = anchors[0];
            return;
        }

        anchor = null;

        if (anchors.Length > 1)
        {
            Debug.LogError(
                "目前 PhotoPlacementController 只支援一個預設 Anchor，請確認場景中的 PhotoPlacementAnchor 數量。",
                this
            );
        }
    }
}
