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
    /// 使用外部提供的世界位置與旋轉生成物件。
    /// 不需要移動照片。
    /// </summary>
    public bool TryGenerate(Vector3 spawnPosition, Quaternion spawnRotation)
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
                instance.transform.localScale = objectMapping.LocalScale;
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
