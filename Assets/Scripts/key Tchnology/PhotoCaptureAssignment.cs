using UnityEngine;

/// <summary>
/// 照片對應的任務階段。
/// </summary>
public enum PhotoTaskStage
{
    None = 0,
    Kettle = 1,
    Fruit = 2,
    Wardrobe = 3
}

/// <summary>
/// 將照片物件指派給所屬的 Capture Camera 來源與任務階段。
/// 掛在照片根物件，並於 Inspector 指定 PhotoCaptureSource 及 Task Stage。
/// </summary>
[DisallowMultipleComponent]
public class PhotoCaptureAssignment : MonoBehaviour
{
    [SerializeField] private PhotoCaptureSource captureSource;

    [Header("任務流程")]
    [SerializeField] private PhotoTaskStage taskStage = PhotoTaskStage.None;

    public PhotoCaptureSource CaptureSource => captureSource;
    public PhotoTaskStage TaskStage => taskStage;
}
