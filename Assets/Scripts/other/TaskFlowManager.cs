using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 管理三張照片的共用任務順序、語音門檻與階段解鎖。
/// 各互動物件完成條件成立後，呼叫 ReportTaskCompleted。
/// </summary>
public class TaskFlowManager : MonoBehaviour
{
    [Header("照片語音")]
    [SerializeField] private AudioSource voiceAudioSource;
    [SerializeField] private AudioClip kettleVoice;
    [SerializeField] private AudioClip fruitVoice;
    [SerializeField] private AudioClip wardrobeVoice;

    [Header("照片顯示")]
    [SerializeField] private GameObject fruitPhotoObject;

    // 指定各階段唯一允許回報完成的任務元件，避免其他物件冒充。
    [Header("任務完成回報者")]
    [SerializeField] private MonoBehaviour kettleTaskReporter;
    [SerializeField] private MonoBehaviour fruitTaskReporter;
    [SerializeField] private MonoBehaviour wardrobeTaskReporter;

    private PhotoPlacementController placementController;
    private Coroutine voiceRoutine;

    private PhotoTaskStage currentStage = PhotoTaskStage.Kettle;
    private bool isWaitingForVoice;
    private bool isInteractionUnlocked;
    private bool isFlowCompleted;
    // * 記錄玩家是否已完成穿衣服互動。
    private bool hasWornClothes;

    public PhotoTaskStage CurrentStage => currentStage;
    public bool IsWaitingForVoice => isWaitingForVoice;
    public bool IsFlowCompleted => isFlowCompleted;
    // * 其他系統可讀取玩家的穿衣服狀態。
    public bool HasWornClothes => hasWornClothes;

    public event Action<PhotoTaskStage> InteractionUnlocked;
    public event Action<PhotoTaskStage> NextPhotoHintUnlocked;
    public event Action FlowCompleted;

    private void Awake()
    {
        // 遊戲開始時先隱藏水果照片，避免玩家在熱水壺任務前取得。
        if (fruitPhotoObject != null)
            fruitPhotoObject.SetActive(false);
        else
            Debug.LogWarning("TaskFlowManager：尚未指定水果照片物件。", this);
    }

    private void Start()
    {
        placementController = FindFirstObjectByType<PhotoPlacementController>();

        if (placementController == null)
        {
            Debug.LogError("TaskFlowManager：找不到 PhotoPlacementController。", this);
            return;
        }

        placementController.PlacementConfirmedStage += HandlePhotoPlacementConfirmed;
    }

    private void OnDestroy()
    {
        if (placementController != null)
            placementController.PlacementConfirmedStage -= HandlePhotoPlacementConfirmed;
    }

    /// <summary>
    /// 只有目前階段的照片成功完成場景置換後，才播放該階段語音。
    /// </summary>
    private void HandlePhotoPlacementConfirmed(PhotoTaskStage photoStage)
    {
        if (isFlowCompleted || photoStage != currentStage)
        {
            Debug.LogWarning(
                $"TaskFlowManager：忽略非目前階段的照片生成通知。收到 {photoStage}，目前為 {currentStage}。",
                this);
            return;
        }

        if (isWaitingForVoice || isInteractionUnlocked)
        {
            Debug.LogWarning("TaskFlowManager：目前階段已經啟動，不重複播放語音。", this);
            return;
        }

        AudioClip clip = GetVoiceClip(photoStage);

        if (voiceAudioSource == null || clip == null)
        {
            Debug.LogError(
                $"TaskFlowManager：{photoStage} 尚未指定 AudioSource 或語音檔，互動保持鎖定。",
                this);
            return;
        }

        if (voiceRoutine != null)
            StopCoroutine(voiceRoutine);

        voiceRoutine = StartCoroutine(PlayVoiceAndUnlock(photoStage, clip));
    }

    private IEnumerator PlayVoiceAndUnlock(PhotoTaskStage stage, AudioClip clip)
    {
        isWaitingForVoice = true;
        isInteractionUnlocked = false;

        voiceAudioSource.Stop();
        voiceAudioSource.clip = clip;
        voiceAudioSource.Play();

        float duration = clip.length / Mathf.Max(0.01f, Mathf.Abs(voiceAudioSource.pitch));
        yield return new WaitForSecondsRealtime(duration);

        if (stage != currentStage || isFlowCompleted)
            yield break;

        isWaitingForVoice = false;
        isInteractionUnlocked = true;
        voiceRoutine = null;

        InteractionUnlocked?.Invoke(stage);
        Debug.Log($"TaskFlowManager：{stage} 語音播放完成，互動已解鎖。", this);
    }

    public bool IsInteractionUnlocked(PhotoTaskStage stage)
    {
        return !isFlowCompleted &&
            stage == currentStage &&
            isInteractionUnlocked &&
            !isWaitingForVoice;
    }

    /// <summary>
    /// 由 Inspector 指定的任務元件回報完成。
    /// </summary>
    public bool ReportTaskCompleted(
        PhotoTaskStage completedStage,
        MonoBehaviour reporter)
    {
        if (reporter == null)
        {
            Debug.LogWarning("TaskFlowManager：拒絕空白的任務完成回報者。", this);
            return false;
        }

        MonoBehaviour expectedReporter = GetTaskReporter(completedStage);

        if (expectedReporter == null || reporter != expectedReporter)
        {
            Debug.LogWarning(
                $"TaskFlowManager：拒絕未授權的完成回報。階段={completedStage}，回報者={reporter.name}。",
                reporter);
            return false;
        }

        if (isFlowCompleted ||
            completedStage != currentStage ||
            !isInteractionUnlocked ||
            isWaitingForVoice)
        {
            return false;
        }

        isInteractionUnlocked = false;
        Debug.Log($"TaskFlowManager：{completedStage} 任務完成。", this);

        if (completedStage == PhotoTaskStage.Wardrobe)
        {
            // * 先更新穿衣狀態，再通知任務完成事件。
            hasWornClothes = true;
            isFlowCompleted = true;
            FlowCompleted?.Invoke();
            Debug.Log("TaskFlowManager：三階段互動任務全部完成。", this);
            return true;
        }

        currentStage = completedStage == PhotoTaskStage.Kettle
            ? PhotoTaskStage.Fruit
            : PhotoTaskStage.Wardrobe;

        // 熱水壺任務完成後，才顯示水果照片；不改變照片原本 Transform。
        if (currentStage == PhotoTaskStage.Fruit && fruitPhotoObject != null)
            fruitPhotoObject.SetActive(true);

        NextPhotoHintUnlocked?.Invoke(currentStage);
        Debug.Log($"TaskFlowManager：已解鎖下一張照片提示：{currentStage}。", this);
        return true;
    }

    /// <summary>
    /// 水果生成副本使用原始 Inspector 回報者通過身分驗證。
    /// </summary>
    internal bool ReportFruitTaskCompleted()
    {
        return ReportTaskCompleted(PhotoTaskStage.Fruit, fruitTaskReporter);
    }

    /// <summary>
    /// 衣服生成副本使用原始 Inspector 回報者通過身分驗證。
    /// </summary>
    internal bool ReportWardrobeTaskCompleted()
    {
        return ReportTaskCompleted(PhotoTaskStage.Wardrobe, wardrobeTaskReporter);
    }

    private MonoBehaviour GetTaskReporter(PhotoTaskStage stage)
    {
        switch (stage)
        {
            case PhotoTaskStage.Kettle:
                return kettleTaskReporter;
            case PhotoTaskStage.Fruit:
                return fruitTaskReporter;
            case PhotoTaskStage.Wardrobe:
                return wardrobeTaskReporter;
            default:
                return null;
        }
    }

    private AudioClip GetVoiceClip(PhotoTaskStage stage)
    {
        switch (stage)
        {
            case PhotoTaskStage.Kettle:
                return kettleVoice;
            case PhotoTaskStage.Fruit:
                return fruitVoice;
            case PhotoTaskStage.Wardrobe:
                return wardrobeVoice;
            default:
                return null;
        }
    }
}
