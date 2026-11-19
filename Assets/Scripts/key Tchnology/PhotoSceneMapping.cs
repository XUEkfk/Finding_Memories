using System;
using UnityEngine;

/// <summary>
/// 一張照片對應的一組 3D 物件資料。
/// 所有位置都以照片自身的局部座標設定：
/// X/Y 為照片平面位置，Z 為開發者手動設定的深度。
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

    [Header("照片對應的 3D 物件")]
    [SerializeField] private PhotoObjectMapping[] objects;

    public Texture2D PhotoTexture => photoTexture;
    public float VerticalFieldOfView => verticalFieldOfView;
    public float AspectRatio => photoTexture != null
        ? (float)photoTexture.width / photoTexture.height
        : aspectRatio;
    public float NearDistance => nearDistance;
    public float FarDistance => farDistance;
    public PhotoObjectMapping[] Objects => objects;

    /// <summary>
    /// 生成前先檢查所有資料，避免因缺少 Prefab 或無效尺寸而只生成部分物件。
    /// </summary>
    public bool TryValidate(out string errorMessage)
    {
        if (objects == null || objects.Length == 0)
        {
            errorMessage = "PhotoSceneMapping 沒有設定任何物件。";
            return false;
        }

        if (verticalFieldOfView <= 0f || verticalFieldOfView >= 179f)
        {
            errorMessage = "照片垂直視角必須介於 0 至 179 度之間。";
            return false;
        }

        if (AspectRatio <= 0f || nearDistance <= 0f || farDistance <= nearDistance)
        {
            errorMessage = "照片比例或 Near/Far 透視距離設定無效。";
            return false;
        }

        for (int i = 0; i < objects.Length; i++)
        {
            // 先確認資料項目存在，避免後續存取屬性時發生 NullReferenceException。
            if (objects[i] == null)
            {
                errorMessage = $"PhotoSceneMapping 的第 {i + 1} 筆物件資料為空。";
                return false;
            }

            if (objects[i].Prefab == null)
            {
                errorMessage = $"PhotoSceneMapping 的第 {i + 1} 筆資料沒有指定 Prefab。";
                return false;
            }

            Vector3 scale = objects[i].LocalScale;

            // 尺寸必須為正值，並排除 NaN 與 Infinity。
            if (!IsValidScaleValue(scale.x) ||
                !IsValidScaleValue(scale.y) ||
                !IsValidScaleValue(scale.z))
            {
                errorMessage = $"Mapping 第 {i + 1} 個物件的尺寸無效，Scale 三軸必須是有限且大於 0 的數值。";
                return false;
            }
        }

        errorMessage = string.Empty;
        return true;
    }

    private static bool IsValidScaleValue(float value)
    {
        return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

/// <summary>
/// 單一 3D 物件相對於照片的預先配置資料。
/// </summary>
[Serializable]
public class PhotoObjectMapping
{
    [Header("物件")]
    [SerializeField] private GameObject prefab;

    [Header("相對照片的局部位置（Z 為手動深度）")]
    [SerializeField] private Vector3 localPosition;

    [Header("物件相對照片的局部旋轉")]
    [SerializeField] private Vector3 localEulerAngles;

    [Header("物件局部比例")]
    [SerializeField] private Vector3 localScale = Vector3.one;

    public GameObject Prefab => prefab;
    public Vector3 LocalPosition => localPosition;
    public Quaternion LocalRotation => Quaternion.Euler(localEulerAngles);
    public Vector3 LocalScale => localScale;
}
