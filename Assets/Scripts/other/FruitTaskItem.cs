using UnityEngine;

/// <summary>
/// 水果單次互動任務。
/// 請與 InteractionObject 掛在同一個水果物件上，並將水果設定為「可互動」。
/// </summary>
[DisallowMultipleComponent]
public class FruitTaskItem : MonoBehaviour, IInteractable
{
    [Header("任務參考")]
    [SerializeField] private TaskFlowManager taskFlowManager;

    private bool taskCompleted;

    private void Awake()
    {
        if (taskFlowManager == null)
            taskFlowManager = FindFirstObjectByType<TaskFlowManager>();

        if (taskFlowManager == null)
            Debug.LogError("FruitTaskItem：找不到 TaskFlowManager。", this);
    }

    /// <summary>
    /// 由 PlayerInteraction 的共用互動入口呼叫。
    /// </summary>
    public void Interact()
    {
        if (taskCompleted)
            return;

        if (taskFlowManager == null)
        {
            Debug.LogError("FruitTaskItem：無法回報任務，TaskFlowManager 未設定。", this);
            return;
        }

        // 水果照片生成成功且語音播放完成後，水果階段才會解鎖。
        if (!taskFlowManager.IsInteractionUnlocked(PhotoTaskStage.Fruit))
        {
            Debug.Log("FruitTaskItem：水果階段尚未解鎖，這次互動不會推進任務。", this);
            return;
        }

        // 只有 TaskFlowManager 確認接受回報後，才鎖定本物件。
        // * 場景生成副本是新的元件實例，改由 TaskFlowManager 使用已登記的原始回報者驗證。
        if (!taskFlowManager.ReportFruitTaskCompleted())
            return;

        taskCompleted = true;
        Debug.Log("FruitTaskItem：水果互動完成，已解鎖衣櫃照片提示。", this);
        Destroy(this.gameObject);
    }
}
