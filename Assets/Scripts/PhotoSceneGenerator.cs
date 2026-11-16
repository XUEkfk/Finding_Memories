using UnityEngine;

/// <summary>
/// 依照照片最後確認的 Transform，生成對應的 3D 物件群組。
/// 生成根物件不會成為照片的子物件，因此照片後續移動不會帶動已生成內容。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    [Header("照片映射資料")]
    [SerializeField] private PhotoSceneMapping mapping;

    [Header("測試用照片位置")]
    [SerializeField] private Transform testPhotoTransform;

    private GameObject generatedRoot;

    // 測試用：在 Inspector 元件選單中觸發生成
    [ContextMenu("測試 / Generate Photo Scene")]
    private void TestGenerate()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請先進入 Play Mode 再執行測試。", this);
            return;
        }

        if (TryGenerate(testPhotoTransform))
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
    /// 使用照片最後確認的位置與旋轉生成物件。
    /// 傳入的照片 Transform 應已完成玩家的最後一次位置與平面旋轉調整。
    /// </summary>
    public bool TryGenerate(Transform confirmedPhotoTransform)
    {
        if (confirmedPhotoTransform == null)
        {
            Debug.LogError("PhotoSceneGenerator：沒有提供確認後的照片 Transform。", this);
            return false;
        }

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
            Debug.LogWarning("PhotoSceneGenerator：這份映射資料已經生成，避免重複生成。", this);
            return false;
        }

        // 根物件複製照片確認當下的世界位置與完整旋轉。
        // 子物件的局部座標會跟著根物件的照片平面方向排列。
        GameObject newRoot = new GameObject("Generated Photo Scene");
        newRoot.transform.SetPositionAndRotation(
            confirmedPhotoTransform.position,
            confirmedPhotoTransform.rotation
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
            return true;
        }
        catch (System.Exception exception)
        {
            // 若生成過程發生例外，清除已建立的根物件，避免留下不完整場景。
            if (Application.isPlaying)
                Destroy(newRoot);
            else
                DestroyImmediate(newRoot);

            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// 正式使用：生成物件成功後，刪除作為生成媒介的照片。
    /// 此方法只允許在 Play Mode 執行，避免在編輯模式誤刪場景物件。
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

        // 暫存真正的照片物件
        GameObject photoObject = photoTransform.gameObject;

        // 先嘗試生成，失敗就保留照片
        if (!TryGenerate(photoTransform))
        {
            return false;
        }

        // 生成成功後，才刪除照片
        Destroy(photoObject);

        Debug.Log("照片生成成功，照片已進入刪除流程。", this);
        return true;
    }
}
