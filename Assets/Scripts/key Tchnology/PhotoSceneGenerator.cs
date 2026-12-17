using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 依照片指定的 Mapping，複製對應的完整 Geometry Package。
/// 生成根物件不會成為照片的子物件。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    [System.Serializable]
    private class MappingPackageBinding
    {
        [Tooltip("照片物件上的 PhotoSceneMappingReference 所指定的 Mapping。")]
        public PhotoSceneMapping mapping;

        [Tooltip("此 Mapping 對應的場景 GeometryPackage 根物件。")]
        public GameObject geometryPackage;
    }

    [Header("Mapping 與 Geometry Package 配對")]
    [SerializeField] private MappingPackageBinding[] packageBindings;

    [Header("測試用照片物件（需掛上 PhotoSceneMappingReference）")]
    [SerializeField] private Transform testPhotoTransform;

    private readonly HashSet<int> generatedPhotoIds = new HashSet<int>();
    private readonly List<GameObject> generatedRoots = new List<GameObject>();
    private readonly List<Mesh> generatedMeshes = new List<Mesh>();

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

        if (TryGenerate(testPhotoTransform))
            Debug.Log("測試物件生成成功！", this);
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
    /// 不套用相機透視倍率，直接使用照片物件指定的 Mapping。
    /// </summary>
    public bool TryGenerate(Transform confirmedPhotoTransform)
    {
        if (confirmedPhotoTransform == null)
        {
            Debug.LogError("沒有提供確認後的照片 Transform。", this);
            return false;
        }

        PhotoSceneMappingReference mappingReference =
            confirmedPhotoTransform.GetComponent<PhotoSceneMappingReference>();

        if (mappingReference == null ||
            !mappingReference.TryGetMapping(out PhotoSceneMapping selectedMapping))
        {
            Debug.LogError(
                "PhotoSceneGenerator：照片物件缺少有效的 PhotoSceneMappingReference。",
                this
            );
            return false;
        }

        return TryGenerateInternal(
            confirmedPhotoTransform.position,
            confirmedPhotoTransform.rotation,
            null,
            null,
            selectedMapping,
            confirmedPhotoTransform
        );
    }

    /// <summary>
    /// 舊版位置介面：只有配對清單恰好只有一筆時，才可安全判定使用哪個 Package。
    /// 多筆配對時必須從照片物件取得 Mapping，避免生成錯誤場景。
    /// </summary>
    public bool TryGenerate(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        if (packageBindings == null || packageBindings.Length != 1 ||
            packageBindings[0] == null || packageBindings[0].mapping == null)
        {
            Debug.LogError(
                "PhotoSceneGenerator：目前有多筆或無效的 Mapping 配對，請改用帶有 PhotoSceneMappingReference 的照片物件生成。",
                this
            );
            return false;
        }

        return TryGenerateInternal(
            spawnPosition,
            spawnRotation,
            null,
            null,
            packageBindings[0].mapping,
            null
        );
    }

    /// <summary>
    /// 正式生成介面：使用照片指定的 Mapping，並保留相機與照片深度檢查。
    /// Geometry Package 是完整場景，因此不再對各子物件個別套用透視縮放。
    /// </summary>
    public bool TryGenerate(
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Transform cameraReference,
        Transform photoReference)
    {
        if (cameraReference == null || photoReference == null)
        {
            Debug.LogError(
                "PhotoSceneGenerator：玩家相機或對焦照片不存在，無法確認生成透視位置。",
                this
            );
            return false;
        }

        PhotoSceneMappingReference mappingReference =
            photoReference.GetComponent<PhotoSceneMappingReference>();

        if (mappingReference == null ||
            !mappingReference.TryGetMapping(out PhotoSceneMapping selectedMapping))
        {
            Debug.LogError(
                "PhotoSceneGenerator：對焦照片缺少有效的 PhotoSceneMappingReference。",
                this
            );
            return false;
        }

        return TryGenerateInternal(
            spawnPosition,
            spawnRotation,
            cameraReference,
            photoReference,
            selectedMapping,
            photoReference
        );
    }

    /// <summary>
    /// * #13 → #15：將 Capture Camera 座標系的 Inside 切割結果複製到玩家 B Camera 底下。
    /// 不經過 Mapping / Geometry Package；複製物件保留原本的相機局部座標。
    /// </summary>
    public bool TryGenerateCutResults(
        IReadOnlyList<GameObject> sourceResults,
        Transform targetCamera,
        Transform sourcePhoto)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("複製切割結果只能在 Play Mode 執行。", this);
            return false;
        }

        if (targetCamera == null)
        {
            Debug.LogError("PhotoSceneGenerator：沒有指定 B Camera。", this);
            return false;
        }

        if (sourcePhoto == null)
        {
            Debug.LogError("PhotoSceneGenerator：沒有提供來源照片，無法記錄生成狀態。", this);
            return false;
        }

        int photoId = sourcePhoto.GetInstanceID();
        if (generatedPhotoIds.Contains(photoId))
        {
            Debug.LogWarning("PhotoSceneGenerator：這張照片已經複製過切割結果。", sourcePhoto);
            return false;
        }

        if (sourceResults == null || sourceResults.Count == 0)
        {
            Debug.LogError("PhotoSceneGenerator：#13 尚未提供任何 Inside 切割結果。", this);
            return false;
        }

        int validCount = 0;
        for (int i = 0; i < sourceResults.Count; i++)
        {
            GameObject source = sourceResults[i];
            if (source == null)
                continue;

            MeshFilter filter = source.GetComponent<MeshFilter>();
            MeshRenderer renderer = source.GetComponent<MeshRenderer>();
            if (filter != null && filter.sharedMesh != null && renderer != null)
                validCount++;
        }

        if (validCount == 0)
        {
            Debug.LogError("PhotoSceneGenerator：#13 的 Inside 結果沒有有效的 MeshFilter / MeshRenderer。", this);
            return false;
        }

        GameObject newRoot = new GameObject("Generated Cut Results - B Camera");
        newRoot.transform.SetParent(targetCamera, false);
        newRoot.transform.localPosition = Vector3.zero;
        newRoot.transform.localRotation = Quaternion.identity;
        newRoot.transform.localScale = Vector3.one;

        List<Mesh> copiedMeshes = new List<Mesh>();

        try
        {
            int copiedCount = 0;

            for (int i = 0; i < sourceResults.Count; i++)
            {
                GameObject source = sourceResults[i];
                if (source == null)
                    continue;

                MeshFilter sourceFilter = source.GetComponent<MeshFilter>();
                MeshRenderer sourceRenderer = source.GetComponent<MeshRenderer>();

                if (sourceFilter == null || sourceFilter.sharedMesh == null || sourceRenderer == null)
                    continue;

                // false：保留來源相對於 Capture Camera 的 Local Transform。
                GameObject clone = Instantiate(source, newRoot.transform, false);
                clone.name = source.name + "_B_Camera";

                // * 複製 Mesh 本體，避免 #13 清除來源結果時連帶影響 B Camera 副本。
                Mesh copiedMesh = Instantiate(sourceFilter.sharedMesh);
                copiedMesh.name = sourceFilter.sharedMesh.name + "_B_CameraCopy";
                clone.GetComponent<MeshFilter>().sharedMesh = copiedMesh;
                copiedMeshes.Add(copiedMesh);

                copiedCount++;
            }

            if (copiedCount == 0)
            {
                Debug.LogError("PhotoSceneGenerator：沒有成功複製任何切割結果。", this);
                Destroy(newRoot);
                for (int i = 0; i < copiedMeshes.Count; i++)
                    Destroy(copiedMeshes[i]);
                return false;
            }

            generatedRoots.Add(newRoot);
            generatedMeshes.AddRange(copiedMeshes);
            generatedPhotoIds.Add(photoId);

            Debug.Log(
                $"PhotoSceneGenerator：已將 {copiedCount} 個 #13 Inside 結果複製到 B Camera「{targetCamera.name}」底下。",
                this
            );
            return true;
        }
        catch (System.Exception exception)
        {
            Destroy(newRoot);
            for (int i = 0; i < copiedMeshes.Count; i++)
            {
                if (copiedMeshes[i] != null)
                    Destroy(copiedMeshes[i]);
            }

            Debug.LogException(exception, this);
            return false;
        }
    }

    [ContextMenu("測試 / Clear Generated Scenes")]
    public void ClearGeneratedScenes()
    {
        for (int i = generatedRoots.Count - 1; i >= 0; i--)
        {
            if (generatedRoots[i] != null)
                Destroy(generatedRoots[i]);
        }
        generatedRoots.Clear();

        for (int i = generatedMeshes.Count - 1; i >= 0; i--)
        {
            if (generatedMeshes[i] != null)
                Destroy(generatedMeshes[i]);
        }
        generatedMeshes.Clear();

        generatedPhotoIds.Clear();
        Debug.Log("PhotoSceneGenerator：已清除生成結果。", this);
    }

    private bool TryGenerateInternal(
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Transform cameraReference,
        Transform photoReference,
        PhotoSceneMapping selectedMapping,
        Transform sourcePhoto)
    {
        if (selectedMapping == null)
        {
            Debug.LogError("PhotoSceneGenerator：沒有指定 PhotoSceneMapping。", this);
            return false;
        }

        if (!selectedMapping.TryValidate(out string validationError))
        {
            Debug.LogError($"PhotoSceneGenerator：{validationError}", this);
            return false;
        }

        if (!TryFindPackage(selectedMapping, out GameObject sourcePackage))
            return false;

        if (sourcePhoto != null && generatedPhotoIds.Contains(sourcePhoto.GetInstanceID()))
        {
            Debug.LogWarning("PhotoSceneGenerator：這張照片已經生成過場景。", sourcePhoto);
            return false;
        }

        if (cameraReference != null && photoReference != null)
        {
            float photoDepth = Vector3.Dot(
                photoReference.position - cameraReference.position,
                cameraReference.forward
            );

            if (photoDepth <= 0.001f)
            {
                Debug.LogError(
                    "PhotoSceneGenerator：照片位於相機後方或深度過近，無法生成。",
                    this
                );
                return false;
            }
        }

        GameObject newRoot = new GameObject("Generated Photo Scene");
        newRoot.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        newRoot.transform.localScale = Vector3.one;

        try
        {
            // false 代表保留 Package 根物件原本的 Local Transform。
            // Package 內所有子物件的相對位置、旋轉與縮放都會一併保留。
            GameObject packageClone = Instantiate(
                sourcePackage,
                newRoot.transform,
                false
            );

            packageClone.name = sourcePackage.name + "_Generated";

            // 只移除副本上的 B2 測試元件，不影響來源 Package。
            RemoveSequentialCutTestComponents(packageClone);

            generatedRoots.Add(newRoot);

            if (sourcePhoto != null)
                generatedPhotoIds.Add(sourcePhoto.GetInstanceID());

            Debug.Log(
                $"PhotoSceneGenerator：成功生成 Package「{sourcePackage.name}」，使用 Mapping「{selectedMapping.name}」。",
                this
            );

            return true;
        }
        catch (System.Exception exception)
        {
            if (Application.isPlaying)
                Destroy(newRoot);
            else
                DestroyImmediate(newRoot);

            Debug.LogException(exception, this);
            return false;
        }
    }

    private bool TryFindPackage(
        PhotoSceneMapping selectedMapping,
        out GameObject sourcePackage)
    {
        sourcePackage = null;

        if (packageBindings == null || packageBindings.Length == 0)
        {
            Debug.LogError("PhotoSceneGenerator：尚未設定 Mapping 與 Geometry Package 配對清單。", this);
            return false;
        }

        int matchCount = 0;

        for (int i = 0; i < packageBindings.Length; i++)
        {
            MappingPackageBinding binding = packageBindings[i];

            if (binding == null || binding.mapping == null)
            {
                Debug.LogError($"PhotoSceneGenerator：第 {i + 1} 筆配對缺少 Mapping。", this);
                return false;
            }

            if (binding.geometryPackage == null)
            {
                Debug.LogError($"PhotoSceneGenerator：第 {i + 1} 筆配對缺少 Geometry Package。", this);
                return false;
            }

            if (binding.mapping == selectedMapping)
            {
                matchCount++;
                sourcePackage = binding.geometryPackage;
            }
        }

        if (matchCount == 0)
        {
            Debug.LogError(
                $"PhotoSceneGenerator：配對清單中找不到 Mapping「{selectedMapping.name}」對應的 Geometry Package。",
                this
            );
            return false;
        }

        if (matchCount > 1)
        {
            sourcePackage = null;
            Debug.LogError(
                $"PhotoSceneGenerator：Mapping「{selectedMapping.name}」被重複配對，請保留唯一一筆。",
                this
            );
            return false;
        }

        return true;
    }

    private static void RemoveSequentialCutTestComponents(GameObject packageClone)
    {
        PhotoFrustumSequentialCutTest[] testComponents =
            packageClone.GetComponentsInChildren<PhotoFrustumSequentialCutTest>(true);

        for (int i = 0; i < testComponents.Length; i++)
        {
            if (testComponents[i] == null)
                continue;

            if (Application.isPlaying)
                Destroy(testComponents[i]);
            else
                DestroyImmediate(testComponents[i]);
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
