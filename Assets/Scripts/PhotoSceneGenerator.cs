using UnityEngine;

/// <summary>
/// 依照指定的生成位置與方向，生成照片對應的 3D 物件群組。
/// 生成根物件不會成為照片的子物件。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    [Header("照片映射資料")]
    [SerializeField] private PhotoSceneMapping mapping;

    [Header("測試用照片位置")]
    [SerializeField] private Transform testPhotoTransform;

    private GameObject generatedRoot;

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
    /// 舊版生成介面：不提供相機時，保留 Prefab 原始尺寸並套用 Mapping 倍率。
    /// </summary>
    public bool TryGenerate(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        return TryGenerateInternal(spawnPosition, spawnRotation, null, null);
    }

    /// <summary>
    /// 正式生成介面：以相機視線方向的深度比例計算透視尺寸。
    /// </summary>
    public bool TryGenerate(
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Transform cameraReference,
        Transform photoReference)
    {
        if (cameraReference == null || photoReference == null)
        {
            Debug.LogError("PhotoSceneGenerator：玩家相機或對焦照片不存在，無法計算透視尺寸。", this);
            return false;
        }

        return TryGenerateInternal(
            spawnPosition,
            spawnRotation,
            cameraReference,
            photoReference
        );
    }

    /// <summary>
    /// 共用生成流程。
    /// 最終尺寸 = Prefab 原始 Root Scale × Mapping 相對倍率 × 透視倍率。
    /// 透視倍率使用相機 forward 方向的深度，不使用歐氏距離。
    /// </summary>
    private bool TryGenerateInternal(
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Transform cameraReference,
        Transform photoReference)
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

        float photoDepth = 0f;

        if (cameraReference != null && photoReference != null)
        {
            // 只計算相機視線方向上的深度，排除左右與上下偏移造成的距離誤差。
            photoDepth = Vector3.Dot(
                photoReference.position - cameraReference.position,
                cameraReference.forward
            );

            if (photoDepth <= 0.001f)
            {
                Debug.LogError("PhotoSceneGenerator：照片位於相機後方或深度過近，無法計算透視尺寸。", this);
                return false;
            }
        }

        GameObject newRoot = new GameObject("Generated Photo Scene");

        // 生成根物件保持單位縮放，避免額外影響子物件尺寸。
        newRoot.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        newRoot.transform.localScale = Vector3.one;

        try
        {
            PhotoObjectMapping[] objectMappings = mapping.Objects;

            for (int i = 0; i < objectMappings.Length; i++)
            {
                PhotoObjectMapping objectMapping = objectMappings[i];

                GameObject prefab = objectMapping.Prefab;

                GameObject instance = Instantiate(
                    prefab,
                    newRoot.transform,
                    false
                );

                instance.transform.localPosition = objectMapping.LocalPosition;
                instance.transform.localRotation = objectMapping.LocalRotation;

                // Mapping LocalScale 是相對於 Prefab 原始 Root Scale 的倍率。
                Vector3 finalScale = Vector3.Scale(
                    prefab.transform.localScale,
                    objectMapping.LocalScale
                );

                if (cameraReference != null && photoReference != null)
                {
                    // 使用物件實際生成位置計算相機視線方向深度。
                    float objectDepth = Vector3.Dot(
                        instance.transform.position - cameraReference.position,
                        cameraReference.forward
                    );

                    if (objectDepth <= 0.001f)
                    {
                        throw new System.InvalidOperationException(
                            $"第 {i + 1} 個物件位於相機後方或深度過近，無法計算透視尺寸。"
                        );
                    }

                    // 遠離相機的物件依深度比例放大；靠近相機的物件依比例縮小。
                    float perspectiveMultiplier = objectDepth / photoDepth;
                    finalScale *= perspectiveMultiplier;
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
