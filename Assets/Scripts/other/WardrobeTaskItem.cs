using UnityEngine;

/// <summary>
/// 衣櫃內的衣服互動。
/// 玩家互動任一件衣服後，記錄已穿衣服並完成 Wardrobe 任務。
/// </summary>
[DisallowMultipleComponent]
public class WardrobeTaskItem : MonoBehaviour, IInteractable
{
    [Header("任務參考")]
    [SerializeField] private TaskFlowManager taskFlowManager;

    private bool hasBeenUsed;

    private void Awake()
    {
        if (taskFlowManager == null)
            taskFlowManager = FindFirstObjectByType<TaskFlowManager>();

        if (taskFlowManager == null)
            Debug.LogError("WardrobeTaskItem：找不到 TaskFlowManager。", this);
    }

    /// <summary>
    /// 由 PlayerInteraction 的共用互動入口呼叫。
    /// </summary>
    public void Interact()
    {
        if (hasBeenUsed)
            return;

        if (taskFlowManager == null)
        {
            Debug.LogError("WardrobeTaskItem：無法回報任務，TaskFlowManager 未設定。", this);
            return;
        }

        // 衣櫃照片生成且語音播放完成後，才允許穿衣服。
        if (!taskFlowManager.IsInteractionUnlocked(PhotoTaskStage.Wardrobe))
        {
            Debug.Log("WardrobeTaskItem：衣櫃階段尚未解鎖。", this);
            return;
        }

        // * 使用 TaskFlowManager 登記的原始回報者驗證生成副本。
        if (!taskFlowManager.ReportWardrobeTaskCompleted())
            return;

        hasBeenUsed = true;
        Debug.Log("WardrobeTaskItem：已記錄玩家穿上衣服，衣櫃任務完成。", this);

        // 只移除照片生成的衣服副本，不會刪除原始場景物件。
        Destroy(gameObject);
    }
}
