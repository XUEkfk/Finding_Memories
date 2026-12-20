using UnityEngine;

/// <summary>
/// 將照片物件指派給所屬的 Capture Camera 來源。
/// 掛在照片根物件，並於 Inspector 指定 PhotoCaptureSource。
/// </summary>
[DisallowMultipleComponent]
public class PhotoCaptureAssignment : MonoBehaviour
{
    [SerializeField] private PhotoCaptureSource captureSource;

    public PhotoCaptureSource CaptureSource => captureSource;
}
