using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Scene-level B2 integration test.
/// Collects and deduplicates candidates, then delegates geometry cutting
/// to MeshFrustumCutter. Original scene objects are never hidden or deleted.
/// </summary>
[DisallowMultipleComponent]
public class PhotoFrustumSceneCutTest : MonoBehaviour
{
    [Header("Phase A Detector")]
    [SerializeField] private PhotoFrustumDetector frustumDetector;

    [Header("Cap Material (falls back to source material 0)")]
    [SerializeField] private Material capMaterial;

    private readonly HashSet<GameObject> candidates = new HashSet<GameObject>();
    private readonly List<GameObject> generatedObjects = new List<GameObject>();
    private Coroutine captureRoutine;

    /// <summary>
    /// 照片拿取成功後，自動清除上一輪測試輸出、執行偵測並切割 Inside 幾何。
    /// 此流程不建立 Outside 副本，避免原始場景物件出現重疊。
    /// </summary>
    public void CaptureOnPhotoPickup()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("照片擷取流程需要在 Play Mode 執行。", this);
            return;
        }

        if (captureRoutine != null)
        {
            Debug.LogWarning("照片擷取流程正在執行，忽略重複呼叫。", this);
            return;
        }

        if (frustumDetector == null)
            frustumDetector = GetComponent<PhotoFrustumDetector>();

        if (frustumDetector == null)
        {
            Debug.LogError("照片擷取失敗：找不到 PhotoFrustumDetector。", this);
            return;
        }

        captureRoutine = StartCoroutine(CaptureOnPhotoPickupRoutine());
    }

    private IEnumerator CaptureOnPhotoPickupRoutine()
    {
        // 清除上一張照片的暫存幾何，避免被下一輪偵測到。
        ClearGeneratedResults();

        // Destroy 會在本幀結束時執行；先讓舊輸出完成銷毀。
        yield return null;

        if (frustumDetector == null)
        {
            captureRoutine = null;
            yield break;
        }

        if (frustumDetector.IsDetecting)
        {
            Debug.LogWarning("照片擷取失敗：PhotoFrustumDetector 正在執行其他偵測。", this);
            captureRoutine = null;
            yield break;
        }

        frustumDetector.RunDetection();

        // RunDetection 使用 Coroutine，必須等 Trigger 收集完成才能開始切割。
        while (frustumDetector != null && frustumDetector.IsDetecting)
            yield return null;

        if (frustumDetector == null || !frustumDetector.DetectionSucceeded)
        {
            Debug.LogError("照片擷取失敗：Capture Camera 偵測未成功完成，因此不執行切割。", this);
            captureRoutine = null;
            yield break;
        }

        CutAllDetectedCandidatesInternal(false);
        captureRoutine = null;
    }

    [ContextMenu("B2 / Cut All Detected Scene Candidates")]
    public void CutAllDetectedCandidates()
    {
        CutAllDetectedCandidatesInternal(true);
    }

    private void CutAllDetectedCandidatesInternal(bool createOutsideResults)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請在 Play Mode 執行場景切割測試。", this);
            return;
        }

        if (frustumDetector == null)
            frustumDetector = GetComponent<PhotoFrustumDetector>();

        if (frustumDetector == null)
        {
            Debug.LogError("Scene Cut 失敗：找不到 PhotoFrustumDetector。", this);
            return;
        }

        // * 相機座標轉換需要明確的 Capture Camera。
        if (frustumDetector.CaptureCamera == null)
        {
            Debug.LogError("Scene Cut 失敗：PhotoFrustumDetector 尚未指定 Capture Camera。", this);
            return;
        }

        if (generatedObjects.Count > 0)
        {
            Debug.LogWarning("已有上一輪輸出，請先執行 B2 / Clear Scene Cut Results。", this);
            return;
        }

        Plane[] worldPlanes =
        {
            frustumDetector.LeftBoundaryPlane,
            frustumDetector.RightBoundaryPlane,
            frustumDetector.TopBoundaryPlane,
            frustumDetector.BottomBoundaryPlane
        };

        for (int i = 0; i < worldPlanes.Length; i++)
        {
            if (worldPlanes[i].normal.sqrMagnitude < 0.9f)
            {
                Debug.LogError(
                    "Scene Cut 失敗：四個數學平面尚未建立。請先在 PhotoFrustumDetector 執行 Phase A 偵測。",
                    this);
                return;
            }
        }

        CollectUniqueCandidates();

        int successCount = 0;
        int failedCount = 0;
        int unsupportedCount = 0;
        int insideCount = 0;
        int outsideCount = 0;

        foreach (GameObject candidate in candidates)
        {
            if (candidate == null)
                continue;

            MeshFilter sourceFilter = candidate.GetComponent<MeshFilter>();
            MeshRenderer sourceRenderer = candidate.GetComponent<MeshRenderer>();

            if (sourceFilter == null || sourceRenderer == null || sourceFilter.sharedMesh == null)
            {
                unsupportedCount++;
                Debug.LogWarning(
                    $"Scene Cut 略過 {candidate.name}：需要同一個 GameObject 上有有效的 MeshFilter 與 MeshRenderer。",
                    candidate);
                continue;
            }

            if (TryCutCandidate(candidate, sourceFilter, sourceRenderer,
                worldPlanes, createOutsideResults, out int candidateInsideCount, out int candidateOutsideCount))
            {
                successCount++;
                insideCount += candidateInsideCount;
                outsideCount += candidateOutsideCount;
            }
            else
            {
                failedCount++;
            }
        }

        Debug.Log(
            $"Scene Cut 完成：候選 {candidates.Count} 個，成功 {successCount} 個，" +
            $"失敗 {failedCount} 個，不支援 {unsupportedCount} 個；" +
            $"Inside {insideCount} 個，Outside {outsideCount} 個。原始物件均未刪除或隱藏。",
            this);
    }

    private void CollectUniqueCandidates()
    {
        candidates.Clear();

        AddCandidates(frustumDetector.LeftCandidates);
        AddCandidates(frustumDetector.RightCandidates);
        AddCandidates(frustumDetector.TopCandidates);
        AddCandidates(frustumDetector.BottomCandidates);
        AddCandidates(frustumDetector.InteriorCandidates);
    }

    private void AddCandidates(IEnumerable<GameObject> source)
    {
        foreach (GameObject candidate in source)
        {
            if (candidate != null)
                candidates.Add(candidate);
        }
    }

    private bool TryCutCandidate(
        GameObject source,
        MeshFilter sourceFilter,
        MeshRenderer sourceRenderer,
        Plane[] worldPlanes,
        bool createOutsideResults,
        out int insideCount,
        out int outsideCount)
    {
        insideCount = 0;
        outsideCount = 0;

        if (!MeshFrustumCutter.TryCut(
            sourceFilter.sharedMesh,
            source.transform,
            worldPlanes,
            MeshCutRetainSide.Both,
            out MeshFrustumCutResult cutResult,
            out string error))
        {
            Debug.LogError($"Scene Cut：{source.name} 切割失敗：{error}", source);
            return false;
        }

        if (cutResult.InsideMesh != null)
        {
            // * 將 Inside Mesh 頂點轉換到 Capture Camera 局部座標。
            if (!TryConvertMeshToCameraSpace(
                cutResult.InsideMesh,
                source.transform,
                frustumDetector.CaptureCamera.transform,
                out string conversionError))
            {
                Destroy(cutResult.InsideMesh);
                Debug.LogError($"Scene Cut：{source.name} 相機座標轉換失敗：{conversionError}", source);
                return false;
            }

            // * 預覽物件直接掛在 Capture Camera 下，Transform 使用 Identity。
            CreateResult(
                source,
                "Inside_CameraSpace",
                cutResult.InsideMesh,
                sourceRenderer,
                frustumDetector.CaptureCamera.transform,
                true);

            insideCount = 1;
        }

        for (int i = 0; i < cutResult.OutsideMeshes.Count; i++)
        {
            if (createOutsideResults)
            {
                CreateResult(source, "Outside_" + (i + 1), cutResult.OutsideMeshes[i], sourceRenderer);
                outsideCount++;
            }
            else if (cutResult.OutsideMeshes[i] != null)
            {
                Destroy(cutResult.OutsideMeshes[i]);
            }
        }

        Debug.Log(
            $"{source.name}：Outside {outsideCount} 個，Inside {insideCount} 個。",
            source);

        return true;
    }

    private void CreateResult(
        GameObject source,
        string suffix,
        Mesh mesh,
        MeshRenderer sourceRenderer,
        Transform resultParent = null,
        bool useIdentityTransform = false)
    {
        if (mesh == null)
            return;

        GameObject result = new GameObject(source.name + "_SceneCut_" + suffix);
        result.transform.SetParent(
            resultParent != null ? resultParent : source.transform.parent,
            false);

        if (useIdentityTransform)
        {
            result.transform.localPosition = Vector3.zero;
            result.transform.localRotation = Quaternion.identity;
            result.transform.localScale = Vector3.one;
        }
        else
        {
            result.transform.localPosition = source.transform.localPosition;
            result.transform.localRotation = source.transform.localRotation;
            result.transform.localScale = source.transform.localScale;
        }

        MeshFilter filter = result.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = result.AddComponent<MeshRenderer>();
        Material[] sourceMaterials = sourceRenderer.sharedMaterials;
        Material[] outputMaterials = new Material[mesh.subMeshCount];

        for (int i = 0; i < outputMaterials.Length; i++)
        {
            if (i < sourceMaterials.Length && sourceMaterials[i] != null)
                outputMaterials[i] = sourceMaterials[i];
            else if (capMaterial != null)
                outputMaterials[i] = capMaterial;
            else if (sourceMaterials.Length > 0)
                outputMaterials[i] = sourceMaterials[0];
        }

        renderer.sharedMaterials = outputMaterials;
        renderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
        renderer.receiveShadows = sourceRenderer.receiveShadows;
        renderer.lightProbeUsage = sourceRenderer.lightProbeUsage;
        renderer.reflectionProbeUsage = sourceRenderer.reflectionProbeUsage;
        renderer.sortingLayerID = sourceRenderer.sortingLayerID;
        renderer.sortingOrder = sourceRenderer.sortingOrder;

        generatedObjects.Add(result);
    }

    // * 將來源 Mesh 局部座標轉換成 Capture Camera 局部座標。
    private bool TryConvertMeshToCameraSpace(
        Mesh mesh,
        Transform sourceTransform,
        Transform captureCameraTransform,
        out string error)
    {
        error = null;

        if (mesh == null || sourceTransform == null || captureCameraTransform == null)
        {
            error = "Mesh、來源 Transform 或 Capture Camera Transform 為空。";
            return false;
        }

        Matrix4x4 sourceToCamera =
            captureCameraTransform.worldToLocalMatrix *
            sourceTransform.localToWorldMatrix;

        float determinant = sourceToCamera.determinant;
        if (Mathf.Abs(determinant) < 0.00000001f)
        {
            error = "來源到相機的轉換矩陣不可逆，請檢查物件是否有 0 縮放。";
            return false;
        }

        Vector3[] vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = sourceToCamera.MultiplyPoint3x4(vertices[i]);

        mesh.vertices = vertices;

        // 法線需使用逆轉置矩陣，避免非等比縮放造成方向錯誤。
        Vector3[] normals = mesh.normals;
        if (normals != null && normals.Length == vertices.Length)
        {
            Matrix4x4 normalMatrix = sourceToCamera.inverse.transpose;

            for (int i = 0; i < normals.Length; i++)
                normals[i] = normalMatrix.MultiplyVector(normals[i]).normalized;

            mesh.normals = normals;
        }

        // 若轉換包含鏡射，反轉三角形繞序以維持正面方向。
        if (determinant < 0f)
        {
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                int[] triangles = mesh.GetTriangles(subMesh);
                for (int i = 0; i + 2 < triangles.Length; i += 3)
                {
                    int temp = triangles[i + 1];
                    triangles[i + 1] = triangles[i + 2];
                    triangles[i + 2] = temp;
                }

                mesh.SetTriangles(triangles, subMesh);
            }
        }

        mesh.RecalculateBounds();
        return true;
    }

    [ContextMenu("B2 / Clear Scene Cut Results")]
    public void ClearGeneratedResults()
    {
        for (int i = generatedObjects.Count - 1; i >= 0; i--)
        {
            GameObject result = generatedObjects[i];
            if (result == null)
                continue;

            MeshFilter filter = result.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                Destroy(filter.sharedMesh);

            Destroy(result);
        }

        generatedObjects.Clear();
        Debug.Log("Scene Cut 測試輸出已清除；原始場景物件未受影響。", this);
    }
}
