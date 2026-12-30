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

    private PhotoPlacementController placementController;
    private Coroutine voiceRoutine;

    private PhotoTaskStage currentStage = PhotoTaskStage.Kettle;
    private bool isWaitingForVoice;
    private bool isInteractionUnlocked;
    private bool isFlowCompleted;

    public PhotoTaskStage CurrentStage => currentStage;
    public bool IsWaitingForVoice => isWaitingForVoice;
    public bool IsFlowCompleted => isFlowCompleted;

    // * 各任務物件可訂閱此事件，接收自己的解鎖狀態。
    public event Action<PhotoTaskStage> InteractionUnlocked;
    // * 目前階段完成後，通知 UI／提示系統解鎖下一張照片提示。
    public event Action<PhotoTaskStage> NextPhotoHintUnlocked;
    public event Action FlowCompleted;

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

        // 使用語音長度等待播放完成；不依賴音檔事件或額外套件。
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

    /// <summary>
    /// 供各任務物件查詢目前階段是否已通過語音門檻。
    /// </summary>
    public bool IsInteractionUnlocked(PhotoTaskStage stage)
    {
        return !isFlowCompleted &&
            stage == currentStage &&
            isInteractionUnlocked &&
            !isWaitingForVoice;
    }

    /// <summary>
    /// 由熱水壺／水果／衣櫃任務元件回報完成。
    /// 同一階段只接受一次，並由此處統一推進順序。
    /// </summary>
    public bool ReportTaskCompleted(PhotoTaskStage completedStage)
    {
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
            isFlowCompleted = true;
            FlowCompleted?.Invoke();
            Debug.Log("TaskFlowManager：三階段互動任務全部完成。", this);
            return true;
        }

        currentStage = completedStage == PhotoTaskStage.Kettle
            ? PhotoTaskStage.Fruit
            : PhotoTaskStage.Wardrobe;

        NextPhotoHintUnlocked?.Invoke(currentStage);
        Debug.Log($"TaskFlowManager：已解鎖下一張照片提示：{currentStage}。", this);
        return true;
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
