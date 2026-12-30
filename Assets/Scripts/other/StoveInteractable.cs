using UnityEngine;

/// <summary>
/// 爐灶互動與熱水壺任務狀態。
/// 請掛在具有 InteractionObject 的爐灶根物件上。
/// </summary>
public class StoveInteractable : MonoBehaviour, IInteractable
{
    [Header("任務參考")]
    [SerializeField] private TaskFlowManager taskFlowManager;
    [SerializeField] private PlacementPoint kettlePlacementPoint;

    [Header("爐火表現")]
    [SerializeField] private GameObject fireEffect;

    private PlacementPreviewController placementPreviewController;
    private bool kettlePlaced;
    private bool stoveTurnedOn;
    private bool taskReported;

    public bool KettlePlaced => kettlePlaced;
    public bool StoveTurnedOn => stoveTurnedOn;

    private void Start()
    {
        if (taskFlowManager == null)
            taskFlowManager = FindFirstObjectByType<TaskFlowManager>();

        placementPreviewController =
            FindFirstObjectByType<PlacementPreviewController>();

        if (placementPreviewController == null)
        {
            Debug.LogError("StoveInteractable：找不到 PlacementPreviewController。", this);
            return;
        }

        placementPreviewController.PlacementConfirmed += HandlePlacementConfirmed;

        if (fireEffect != null)
            fireEffect.SetActive(false);
        else
            Debug.LogWarning("StoveInteractable：尚未指定 Fire Effect。", this);
    }

    private void OnDestroy()
    {
        if (placementPreviewController != null)
            placementPreviewController.PlacementConfirmed -= HandlePlacementConfirmed;
    }

    /// <summary>
    /// 只接受指定爐灶放置點上的熱水壺。
    /// </summary>
    private void HandlePlacementConfirmed(
        PlaceableObject placedObject,
        PlacementPoint placementPoint)
    {
        if (taskReported ||
            placedObject == null ||
            placementPoint == null ||
            placementPoint != kettlePlacementPoint ||
            placedObject.PlacementId != "Kettle")
        {
            return;
        }

        kettlePlaced = true;
        Debug.Log("StoveInteractable：熱水壺已放到指定位置。", this);
    }

    /// <summary>
    /// 由 PlayerInteraction 的共用互動入口呼叫。
    /// </summary>
    public void Interact()
    {
        if (taskFlowManager == null ||
            !taskFlowManager.IsInteractionUnlocked(PhotoTaskStage.Kettle))
        {
            Debug.Log("StoveInteractable：熱水壺階段尚未解鎖。", this);
            return;
        }

        if (stoveTurnedOn || taskReported)
            return;

        if (!kettlePlaced)
        {
            Debug.Log("StoveInteractable：請先將熱水壺放到爐灶上。", this);
            return;
        }

        if (fireEffect == null)
        {
            Debug.LogError("StoveInteractable：未指定 Fire Effect，無法開啟爐火。", this);
            return;
        }

        fireEffect.SetActive(true);
        stoveTurnedOn = true;

        Debug.Log("StoveInteractable：爐火已開啟。", this);
        TryCompleteKettleTask();
    }

    /// <summary>
    /// 放置與開火兩個條件都成立時，只回報一次。
    /// </summary>
    private void TryCompleteKettleTask()
    {
        if (taskReported || !kettlePlaced || !stoveTurnedOn)
            return;

        if (taskFlowManager == null ||
            !taskFlowManager.ReportTaskCompleted(PhotoTaskStage.Kettle, this))
        {
            return;
        }

        taskReported = true;
        Debug.Log("StoveInteractable：熱水壺任務完成。", this);
    }
}
