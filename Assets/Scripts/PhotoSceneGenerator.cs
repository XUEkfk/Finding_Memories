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
    /// 舊版生成介面：不提供相機時，保留 Mapping 原始尺寸。
    /// </summary>
    public bool TryGenerate(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        return TryGenerateInternal(spawnPosition, spawnRotation, null, null);
    }

    /// <summary>
    /// 正式生成介面：傳入玩家相機與對焦照片，使用照片距離作為透視尺寸基準。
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
    /// 共用生成流程。以相機到照片的距離作基準，
    /// 再依相機到每個生成物件的距離計算實際尺寸。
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

        float photoDistance = 0f;

        if (cameraReference != null && photoReference != null)
        {
            photoDistance = Vector3.Distance(
                cameraReference.position,
                photoReference.position
            );

            if (photoDistance < 0.001f)
            {
                Debug.LogError("PhotoSceneGenerator：照片與相機距離過近，無法計算透視尺寸。", this);
                return false;
            }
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

                if (cameraReference != null && photoReference != null)
                {
                    // 以相機到物件的距離除以相機到照片的固定距離。
                    // 背景物件越遠，為維持照片中的視覺比例，實際尺寸就越大。
                    float objectDistance = Vector3.Distance(
                        cameraReference.position,
                        instance.transform.position
                    );

                    float multiplier = objectDistance / photoDistance;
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
