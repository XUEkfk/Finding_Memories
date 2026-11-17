using UnityEngine;

/// <summary>
/// 依照指定的生成位置與方向，生成照片對應的 3D 物件群組。
/// 生成根物件不會成為照片的子物件。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    [Header("照片映射資料")]
    [SerializeField] private PhotoSceneMapping mapping;

    [Header("距離縮放設定")]
    [SerializeField, Min(0.01f)] private float referenceDistance = 5f;
    [SerializeField, Min(0.01f)] private float minimumMultiplier = 0.5f;
    [SerializeField, Min(0.01f)] private float maximumMultiplier = 2f;

    [Header("測試用照片位置")]
    [SerializeField] private Transform testPhotoTransform;

    private GameObject generatedRoot;

    private void OnValidate()
    {
        referenceDistance = Mathf.Max(0.01f, referenceDistance);
        minimumMultiplier = Mathf.Max(0.01f, minimumMultiplier);
        maximumMultiplier = Mathf.Max(minimumMultiplier, maximumMultiplier);
    }

    [ContextMenu("測試 / Generate Photo Scene")]
    private void TestGenerate()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請先進入 Play Mode 再執行測試。", this);
            return;
        }

        if (testPhotoTransform == null)
        {
            Debug.LogError("尚未指定測試照片物件。", this);
            return;
        }

        if (TryGenerate(testPhotoTransform.position, testPhotoTransform.rotation))
        {
            Debug.Log("測試物件生成成功！", this);
        }
    }

    [ContextMenu("測試 / Generate And Consume Photo")]
    private void TestGenerateAndConsumePhoto()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請先進入 Play Mode 再執行測試。", this);
            return;
        }

        if (testPhotoTransform == null)
        {
            Debug.LogError("尚未指定測試照片物件。", this);
            return;
        }

        TryGenerateAndConsumePhoto(testPhotoTransform);
    }

    /// <summary>
    /// 舊版測試介面：直接使用指定照片的 Transform。
    /// 此介面不套用相機距離縮放。
    /// </summary>
    public bool TryGenerate(Transform confirmedPhotoTransform)
    {
        if (confirmedPhotoTransform == null)
        {
            Debug.LogError("沒有提供確認後的照片 Transform。", this);
            return false;
        }

        return TryGenerate(
            confirmedPhotoTransform.position,
            confirmedPhotoTransform.rotation
        );
    }

    /// <summary>
    /// 舊版生成介面：不提供相機時，保留 Mapping 原始尺寸。
    /// </summary>
    public bool TryGenerate(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        return TryGenerateInternal(spawnPosition, spawnRotation, null);
    }

    /// <summary>
    /// 正式生成介面：額外傳入玩家相機，生成時依各物件與相機的距離計算尺寸。
    /// </summary>
    public bool TryGenerate(
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Transform cameraReference)
    {
        if (cameraReference == null)
        {
            Debug.LogError("PhotoSceneGenerator：沒有提供玩家相機，無法計算距離縮放。", this);
            return false;
        }

        return TryGenerateInternal(spawnPosition, spawnRotation, cameraReference);
    }

    /// <summary>
    /// 共用生成流程。每個物件完成局部位置設定後，再計算其世界位置與相機距離。
    /// </summary>
    private bool TryGenerateInternal(
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Transform cameraReference)
    {
        if (mapping == null)
        {
            Debug.LogError("PhotoSceneGenerator：尚未指定 PhotoSceneMapping。", this);
            return false;
        }

        if (!mapping.TryValidate(out string errorMessage))
        {
            Debug.LogError($"PhotoSceneGenerator：{errorMessage}", this);
            return false;
        }

        if (generatedRoot != null)
        {
            Debug.LogWarning(
                "PhotoSceneGenerator：這份映射資料已經生成，避免重複生成。",
                this
            );
            return false;
        }

        GameObject newRoot = new GameObject("Generated Photo Scene");

        newRoot.transform.SetPositionAndRotation(
            spawnPosition,
            spawnRotation
        );

        try
        {
            PhotoObjectMapping[] objectMappings = mapping.Objects;

            for (int i = 0; i < objectMappings.Length; i++)
            {
                PhotoObjectMapping objectMapping = objectMappings[i];

                GameObject instance = Instantiate(
                    objectMapping.Prefab,
                    newRoot.transform,
                    false
                );

                instance.transform.localPosition = objectMapping.LocalPosition;
                instance.transform.localRotation = objectMapping.LocalRotation;

                // 先取得 Mapping 原始尺寸，避免縮放倍率累積。
                Vector3 finalScale = objectMapping.LocalScale;

                if (cameraReference != null)
                {
                    // 使用物件設定完成後的世界座標，而不是生成原點。
                    float cameraDistance = Vector3.Distance(
                        cameraReference.position,
                        instance.transform.position
                    );

                    float safeDistance = Mathf.Max(cameraDistance, 0.001f);

                    float multiplier = referenceDistance / safeDistance;
                    multiplier = Mathf.Clamp(
                        multiplier,
                        minimumMultiplier,
                        maximumMultiplier
                    );

                    finalScale *= multiplier;
                }

                instance.transform.localScale = finalScale;
            }

            generatedRoot = newRoot;

            Debug.Log(
                $"PhotoSceneGenerator：成功生成 {objectMappings.Length} 個物件。",
                this
            );

            return true;
        }
        catch (System.Exception exception)
        {
            // 生成失敗，清除已經建立的物件。
            if (Application.isPlaying)
                Destroy(newRoot);
            else
                DestroyImmediate(newRoot);

            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// 測試用：生成成功後刪除照片。
    /// </summary>
    public bool TryGenerateAndConsumePhoto(Transform photoTransform)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("TryGenerateAndConsumePhoto 只能在 Play Mode 執行。", this);
            return false;
        }

        if (photoTransform == null)
        {
            Debug.LogError("照片不存在，無法生成場景。", this);
            return false;
        }

        GameObject photoObject = photoTransform.gameObject;

        if (!TryGenerate(photoTransform))
            return false;

        Destroy(photoObject);

        Debug.Log("照片生成成功，照片已進入刪除流程。", this);
        return true;
    }
}
