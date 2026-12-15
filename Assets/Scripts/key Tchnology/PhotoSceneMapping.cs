using UnityEngine;

/// <summary>
/// 一張照片使用的透視設定。
/// Geometry Package 由場景中的 PhotoSceneGenerator 配對，不放在 ScriptableObject 裡。
/// </summary>
[CreateAssetMenu(
    fileName = "PhotoSceneMapping",
    menuName = "Finding Memories/Photo Scene Mapping"
)]
public class PhotoSceneMapping : ScriptableObject
{
    [Header("照片來源與透視設定")]
    [SerializeField] private Texture2D photoTexture;
    [SerializeField, Range(1f, 179f)] private float verticalFieldOfView = 60f;
    [SerializeField, Min(0.01f)] private float aspectRatio = 16f / 9f;
    [SerializeField, Min(0.001f)] private float nearDistance = 0.1f;
    [SerializeField, Min(0.01f)] private float farDistance = 10f;

    public Texture2D PhotoTexture => photoTexture;
    public float VerticalFieldOfView => verticalFieldOfView;
    public float AspectRatio => photoTexture != null
        ? (float)photoTexture.width / photoTexture.height
        : aspectRatio;
    public float NearDistance => nearDistance;
    public float FarDistance => farDistance;

    /// <summary>
    /// 只驗證照片透視資料，不檢查 Geometry Package。
    /// Package 由 PhotoSceneGenerator 的場景配對清單另外驗證。
    /// </summary>
    public bool TryValidate(out string errorMessage)
    {
        if (!IsFinite(verticalFieldOfView) ||
            verticalFieldOfView <= 0f ||
            verticalFieldOfView >= 179f)
        {
            errorMessage = "照片垂直視角必須是有限數值，且介於 0 至 179 度之間。";
            return false;
        }

        float currentAspectRatio = AspectRatio;
        if (!IsFinite(currentAspectRatio) || currentAspectRatio <= 0f)
        {
            errorMessage = "照片比例必須是大於 0 的有限數值。";
            return false;
        }

        if (!IsFinite(nearDistance) ||
            !IsFinite(farDistance) ||
            nearDistance <= 0f ||
            farDistance <= nearDistance)
        {
            errorMessage = "Near/Far 透視距離設定無效；Near 必須大於 0，Far 必須大於 Near。";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
