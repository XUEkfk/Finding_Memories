using UnityEngine;

/// <summary>
/// 照片擺放的初始定位參考。
/// 將此元件掛在場景中指定的 Anchor 物件上。
/// </summary>
public class PhotoPlacementAnchor : MonoBehaviour
{
    /// <summary>
    /// 將照片放到 Anchor 的初始位置與方向。
    /// 不修改照片尺寸，也不改變照片的父物件。
    /// </summary>
    public void ApplyInitialPose(Transform photo)
    {
        if (photo == null)
        {
            Debug.LogError("PhotoPlacementAnchor：照片 Transform 不可為空。", this);
            return;
        }

        photo.SetPositionAndRotation(transform.position, transform.rotation);
    }
}
