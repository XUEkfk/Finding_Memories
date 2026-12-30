using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理拿取物件的放置預視。
/// 玩家必須先進入 PlacementPoint 的感測範圍，再瞄準其 Aim Collider。
/// </summary>
public class PlacementPreviewController : MonoBehaviour
{
    [Header("預視設定")]
    [SerializeField] private Material previewMaterial;
    [SerializeField] private float aimDistance = 4f;
    [SerializeField] private Color validColor = new Color(0.2f, 1f, 0.25f, 0.45f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.15f, 0.15f, 0.45f);

    private readonly HashSet<PlacementPoint> nearbyPoints =
        new HashSet<PlacementPoint>();

    private PlayerInteraction playerInteraction;
    private TaskFlowManager taskFlowManager;
    private Transform cameraTransform;
    private PlaceableObject heldPlaceable;
    private GameObject previewObject;
    private Renderer[] previewRenderers;
    private MaterialPropertyBlock propertyBlock;
    private bool ownsPreviewMaterial;

    private PlacementPoint currentTarget;
    private bool canPlace;

    public event Action<PlaceableObject, PlacementPoint> PlacementConfirmed;

    private void Awake()
    {
        // 若 Inspector 未指定，載入 Resources 中的預設材質，確保 Shader 會被打包。
        if (previewMaterial == null)
            previewMaterial = Resources.Load<Material>("Materials/M_PlacementPreview");

        // 資源遺失時才建立執行期材質作為備援。
        if (previewMaterial == null)
        {
            Shader shader = Shader.Find("FindingMemories/PlacementPreview");
            if (shader != null)
            {
                previewMaterial = new Material(shader);
                previewMaterial.name = "Runtime_PlacementPreview";
                ownsPreviewMaterial = true;
            }
            else
            {
                Debug.LogError("找不到 FindingMemories/PlacementPreview Shader 或預設材質。", this);
            }
        }
    }

    public bool HasValidPreview => previewObject != null && canPlace;
    public bool ShouldCaptureInteractInput =>
        heldPlaceable != null && nearbyPoints.Count > 0;

    public void Initialize(
        PlayerInteraction interaction,
        Transform cameraReference)
    {
        playerInteraction = interaction;
        cameraTransform = cameraReference;
        taskFlowManager = FindFirstObjectByType<TaskFlowManager>();
    }

    private void OnDestroy()
    {
        if (ownsPreviewMaterial && previewMaterial != null)
            Destroy(previewMaterial);
    }

    private void Update()
    {
        if (heldPlaceable == null)
            return;

        UpdatePreviewTarget();
    }

    public void BeginHolding(PlaceableObject placeable)
    {
        ClearPreview();

        if (placeable == null)
            return;

        heldPlaceable = placeable;
        previewObject = Instantiate(placeable.gameObject);
        previewObject.name = placeable.name + "_PlacementPreview";
        // 原物件此時已掛在 HoldPosition 下，預視副本改用原物件的世界尺寸。
        previewObject.transform.localScale = placeable.transform.lossyScale;

        // 預視模型不應參與互動、物理或其他遊戲邏輯。
        MonoBehaviour[] behaviours =
            previewObject.GetComponentsInChildren<MonoBehaviour>(true);

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour != this)
                behaviour.enabled = false;
        }

        Collider[] colliders =
            previewObject.GetComponentsInChildren<Collider>(true);

        foreach (Collider item in colliders)
            item.enabled = false;

        Rigidbody[] rigidbodies =
            previewObject.GetComponentsInChildren<Rigidbody>(true);

        foreach (Rigidbody body in rigidbodies)
            body.isKinematic = true;

        previewRenderers =
            previewObject.GetComponentsInChildren<Renderer>(true);

        if (previewMaterial == null)
        {
            Debug.LogError(
                "PlacementPreviewController 尚未指定 Preview Material。",
                this);
            Destroy(previewObject);
            previewObject = null;
            heldPlaceable = null;
            return;
        }

        foreach (Renderer item in previewRenderers)
            item.sharedMaterial = previewMaterial;

        propertyBlock = new MaterialPropertyBlock();
        previewObject.SetActive(false);
    }

    public void SetPlacementPointNearby(
        PlacementPoint point,
        bool isNearby)
    {
        if (point == null)
            return;

        if (isNearby)
            nearbyPoints.Add(point);
        else
            nearbyPoints.Remove(point);
    }

    private void UpdatePreviewTarget()
    {
        currentTarget = null;
        canPlace = false;

        if (previewObject == null ||
            cameraTransform == null ||
            nearbyPoints.Count == 0)
        {
            HidePreview();
            return;
        }

        Ray ray = new Ray(
            cameraTransform.position,
            cameraTransform.forward);

        float nearestDistance = float.MaxValue;

        foreach (PlacementPoint point in nearbyPoints)
        {
            if (point == null ||
                !point.isActiveAndEnabled ||
                point.AimCollider == null ||
                point.PlacementAnchor == null)
            {
                continue;
            }

            if (!point.AimCollider.Raycast(
                ray,
                out RaycastHit hit,
                aimDistance))
            {
                continue;
            }

            if (hit.distance >= nearestDistance)
                continue;

            nearestDistance = hit.distance;
            currentTarget = point;
        }

        if (currentTarget == null)
        {
            HidePreview();
            return;
        }

        bool taskUnlocked = !heldPlaceable.RequireTaskUnlock ||
            (taskFlowManager != null &&
             taskFlowManager.IsInteractionUnlocked(heldPlaceable.RequiredTaskStage));

        canPlace =
            currentTarget.AcceptedPlacementId == heldPlaceable.PlacementId &&
            !currentTarget.IsOccupied &&
            taskUnlocked;

        Transform anchor = currentTarget.PlacementAnchor;
        previewObject.transform.SetPositionAndRotation(
            anchor.TransformPoint(heldPlaceable.LocalPositionOffset),
            anchor.rotation * heldPlaceable.LocalRotationOffset);

        previewObject.SetActive(true);
        SetPreviewColor(canPlace ? validColor : invalidColor);
    }

    private void SetPreviewColor(Color color)
    {
        if (previewRenderers == null || propertyBlock == null)
            return;

        propertyBlock.SetColor("_BaseColor", color);
        propertyBlock.SetColor("_Color", color);

        foreach (Renderer item in previewRenderers)
            item.SetPropertyBlock(propertyBlock);
    }

    private void HidePreview()
    {
        if (previewObject != null)
            previewObject.SetActive(false);

        currentTarget = null;
        canPlace = false;
    }

    /// <summary>
    /// 由 PlayerInteraction 在玩家按下互動鍵時呼叫。
    /// 只有瞄準有效放置點時才會正式放置。
    /// </summary>
    public bool TryConfirmPlacement()
    {
        // 確認當下重新檢查距離、瞄準方向與放置點狀態。
        UpdatePreviewTarget();

        if (!HasValidPreview ||
            heldPlaceable == null ||
            currentTarget == null ||
            playerInteraction == null)
        {
            return false;
        }

        PlacementPoint confirmedPoint = currentTarget;
        PlaceableObject confirmedObject = heldPlaceable;

        if (!playerInteraction.PlaceHeldObject(
            confirmedPoint.PlacementAnchor,
            confirmedObject.LocalPositionOffset,
            confirmedObject.LocalRotationOffset))
        {
            return false;
        }

        confirmedPoint.MarkOccupied();
        PlacementConfirmed?.Invoke(confirmedObject, confirmedPoint);
        ClearPreview();

        Debug.Log(
            "物件已放置於指定位置：" + confirmedPoint.name,
            this);

        return true;
    }

    public void CancelHolding()
    {
        ClearPreview();
    }

    private void ClearPreview()
    {
        if (previewObject != null)
            Destroy(previewObject);

        previewObject = null;
        previewRenderers = null;
        propertyBlock = null;
        heldPlaceable = null;
        currentTarget = null;
        canPlace = false;
    }
}
