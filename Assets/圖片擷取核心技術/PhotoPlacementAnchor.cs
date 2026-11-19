using UnityEngine;

/// <summary>
/// 有效照片生成區域標記。
/// Raycast 命中此元件或其子物件的 Collider，
/// 就代表玩家目前瞄準有效生成區域。
///
/// 不負責設定照片位置、旋轉或吸附。
/// </summary>
public class PhotoPlacementAnchor : MonoBehaviour
{
    private void Awake()
    {
        if (GetComponentInChildren<Collider>() == null)
        {
            Debug.LogWarning(
                "PhotoPlacementAnchor 找不到 Collider，無法被 Raycast 命中。",
                this
            );
        }
    }
}
