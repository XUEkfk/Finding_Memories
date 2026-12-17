using System;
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
    private readonly Dictionary<GameObject, Matrix4x4> capturedCandidateMatrices =
        new Dictionary<GameObject, Matrix4x4>();
    private readonly Dictionary<GameObject, Mesh> capturedCandidateMeshes =
        new Dictionary<GameObject, Mesh>();
    private readonly List<GameObject> generatedObjects = new List<GameObject>();
    private Coroutine captureRoutine;

    // 偵測完成時凍結候選物件、四個世界平面及相機座標基準。
    private Plane[] capturedWorldPlanes;
    private Transform capturedCaptureCameraTransform;
    private Matrix4x4 capturedWorldToCameraMatrix;

    public IReadOnlyList<GameObject> GeneratedResults => generatedObjects;

    // 拿起照片只完成偵測；進入 B 相機對準模式後才允許切割。
    private bool detectionReady;
    private bool cutRequested;
    private bool cutStarted;

    /// <summary>
    /// 玩家拿起照片時，只執行 A Capture Camera 偵測，不執行 Mesh Cutting。
    /// 偵測完成後保留候選物件與四個數學平面，等待 B 相機進入對準模式。
    /// </summary>
    public void CaptureOnPhotoPickup()
    {
        StartCaptureDetection(false);
    }

    /// <summary>
    /// B 相機進入對準模式時呼叫。若 A 相機偵測仍在執行，會等偵測完成後再切割。
    /// 同一張照片只會啟動一次切割。
    /// </summary>
    public void CutDetectedCandidatesOnAim()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("照片切割流程需要在 Play Mode 執行。", this);
            return;
        }

        if (cutStarted || cutRequested)
            return;

        cutRequested = true;

        if (captureRoutine == null)
        {
            if (!detectionReady)
            {
                cutRequested = false;
                Debug.LogError("照片切割失敗：尚未取得 A Capture Camera 的有效偵測結果。", this);
                return;
            }

            CutAllDetectedCandidatesInternal();
        }
    }

    // 手動測試也走相同的「偵測 → 等待 → 切割」流程，避免使用舊的候選集合。
    [ContextMenu("B2 / Detect And Cut All Scene Candidates")]
    public void CutAllDetectedCandidates()
    {
        StartCaptureDetection(true);
    }

    private void OnDestroy()
    {
        // 切割結果的 Mesh 由本元件建立並持有；元件銷毀時同步清理。
        ClearGeneratedResults();
    }

    private void StartCaptureDetection(bool cutAfterDetection)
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

        detectionReady = false;
        cutRequested = cutAfterDetection;
        cutStarted = false;
        candidates.Clear();
        capturedCandidateMatrices.Clear();
        capturedCandidateMeshes.Clear();
        capturedWorldPlanes = null;
        capturedCaptureCameraTransform = null;
        capturedWorldToCameraMatrix = Matrix4x4.identity;

        captureRoutine = StartCoroutine(CaptureDetectionRoutine());
    }

    private IEnumerator CaptureDetectionRoutine()
    {
        // 清除上一張照片的暫存輸出；原始場景物件不受影響。
        ClearGeneratedResults();

        // Destroy 會在本幀結束時執行；先讓舊輸出完成銷毀。
        yield return null;

        if (frustumDetector == null)
        {
            Debug.LogError("照片擷取失敗：PhotoFrustumDetector 已不存在。", this);
            captureRoutine = null;
            yield break;
        }

        if (frustumDetector.IsDetecting)
        {
            Debug.LogWarning("照片擷取失敗：PhotoFrustumDetector 正在執行其他偵測。", this);
            captureRoutine = null;
            cutRequested = false;
            yield break;
        }

        frustumDetector.RunDetection();

        // 等待 A 相機完成 Trigger 候選收集；此階段不進行 Mesh Cutting。
        while (frustumDetector != null && frustumDetector.IsDetecting)
            yield return null;

        if (frustumDetector == null || !frustumDetector.DetectionSucceeded)
        {
            Debug.LogError("照片擷取失敗：Capture Camera 偵測未成功完成。", this);
            captureRoutine = null;
            cutRequested = false;
            yield break;
        }

        if (!CaptureDetectionSnapshot())
        {
            captureRoutine = null;
            cutRequested = false;
            yield break;
        }

        detectionReady = true;
        Debug.Log(
            $"A Capture Camera 偵測完成：已固定 {candidates.Count} 個候選物件、四個切割平面與相機座標基準，等待 B 相機對準。",
            this);

        // 若玩家在偵測尚未完成時已進入對準模式，現在才執行切割。
        if (cutRequested && !cutStarted)
            CutAllDetectedCandidatesInternal();

        captureRoutine = null;
    }

    private void CutAllDetectedCandidatesInternal()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請在 Play Mode 執行場景切割測試。", this);
            return;
        }

        if (!detectionReady || cutStarted)
            return;

        if (capturedCaptureCameraTransform == null ||
            capturedWorldPlanes == null ||
            capturedWorldPlanes.Length != 4)
        {
            cutRequested = false;
            Debug.LogError("Scene Cut 失敗：沒有完整的 A Capture Camera 偵測快照。", this);
            return;
        }

        // 切割前再次驗證相機仍處於建立偵測平面時的座標基準。
        // 若相機已移動，禁止將舊座標的 Mesh 掛到新的 Camera Transform。
        if (!MatricesApproximatelyEqual(
            capturedCaptureCameraTransform.worldToLocalMatrix,
            capturedWorldToCameraMatrix))
        {
            cutRequested = false;
            detectionReady = false;
            Debug.LogError(
                "Scene Cut 取消：Capture Camera 在偵測快照建立後已移動或旋轉。" +
                "為避免所有模型錯誤集中到相機附近，請重新執行照片擷取。",
                this);
            return;
        }

        if (generatedObjects.Count > 0)
        {
            cutRequested = false;
            Debug.LogWarning("已有上一輪輸出，請先執行 B2 / Clear Scene Cut Results。", this);
            return;
        }

        cutStarted = true;
        cutRequested = false;

        int successCount = 0;
        int failedCount = 0;
        int unsupportedCount = 0;
        int insideCount = 0;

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

            if (!capturedCandidateMatrices.TryGetValue(candidate, out Matrix4x4 capturedMatrix) ||
                !capturedCandidateMeshes.TryGetValue(candidate, out Mesh capturedMesh) ||
                !MatricesApproximatelyEqual(candidate.transform.localToWorldMatrix, capturedMatrix) ||
                sourceFilter.sharedMesh != capturedMesh)
            {
                failedCount++;
                Debug.LogError(
                    $"Scene Cut：{candidate.name} 在偵測完成後 Transform 或來源 Mesh 已變更；為避免使用過期快照，本物件不進行切割，請重新偵測。",
                    candidate);
                continue;
            }

            if (TryCutCandidate(
                candidate,
                sourceFilter,
                sourceRenderer,
                capturedWorldPlanes,
                capturedCaptureCameraTransform,
                capturedWorldToCameraMatrix,
                out int candidateInsideCount))
            {
                successCount++;
                insideCount += candidateInsideCount;
            }
            else
            {
                failedCount++;
            }
        }

        Debug.Log(
            $"Scene Cut 完成：快照候選 {candidates.Count} 個，成功 {successCount} 個，" +
            $"失敗 {failedCount} 個，不支援 {unsupportedCount} 個；Inside {insideCount} 個。" +
            "本次切割使用偵測完成時保存的候選物件、平面與相機座標基準；原始物件均未刪除或隱藏。",
            this);
    }

    private bool CaptureDetectionSnapshot()
    {
        if (frustumDetector == null || frustumDetector.CaptureCamera == null)
        {
            Debug.LogError("照片擷取失敗：Detector 未指定有效的 Capture Camera。", this);
            return false;
        }

        CollectUniqueCandidates();

        capturedCandidateMatrices.Clear();
        capturedCandidateMeshes.Clear();
        foreach (GameObject candidate in candidates)
        {
            if (candidate == null)
                continue;

            capturedCandidateMatrices[candidate] = candidate.transform.localToWorldMatrix;
            MeshFilter meshFilter = candidate.GetComponent<MeshFilter>();
            capturedCandidateMeshes[candidate] = meshFilter != null ? meshFilter.sharedMesh : null;
        }

        Plane[] planes =
        {
            frustumDetector.LeftBoundaryPlane,
            frustumDetector.RightBoundaryPlane,
            frustumDetector.TopBoundaryPlane,
            frustumDetector.BottomBoundaryPlane
        };

        for (int i = 0; i < planes.Length; i++)
        {
            if (planes[i].normal.sqrMagnitude < 0.9f)
            {
                Debug.LogError(
                    $"照片擷取失敗：第 {i + 1} 個數學平面無效，無法建立偵測快照。",
                    this);
                candidates.Clear();
                return false;
            }
        }

        Transform captureCameraTransform = frustumDetector.CaptureCamera.transform;
        Matrix4x4 detectedWorldToCameraMatrix =
            frustumDetector.CaptureCameraWorldToLocalMatrix;

        // Trigger 收集期間若 Capture Camera 移動，候選平面與相機座標基準就不再一致。
        // 必須拒絕這次快照，不能把舊平面轉出的頂點掛到新位置的 Camera。
        if (!MatricesApproximatelyEqual(
            captureCameraTransform.worldToLocalMatrix,
            detectedWorldToCameraMatrix))
        {
            Debug.LogError(
                "照片擷取失敗：Capture Camera 在建立偵測體積後發生位移或旋轉，" +
                "本次候選平面與相機座標基準不一致。請固定 Capture Camera 後重新偵測。",
                this);
            candidates.Clear();
            return false;
        }

        capturedCaptureCameraTransform = captureCameraTransform;
        capturedWorldToCameraMatrix = detectedWorldToCameraMatrix;
        capturedWorldPlanes = planes;

        return true;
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

    private static bool MatricesApproximatelyEqual(Matrix4x4 a, Matrix4x4 b)
    {
        const float tolerance = 0.0001f;

        for (int i = 0; i < 16; i++)
        {
            if (Mathf.Abs(a[i] - b[i]) > tolerance)
                return false;
        }

        return true;
    }

    private bool TryCutCandidate(
        GameObject source,
        MeshFilter sourceFilter,
        MeshRenderer sourceRenderer,
        Plane[] worldPlanes,
        Transform captureCameraTransform,
        Matrix4x4 worldToCameraMatrix,
        out int insideCount)
    {
        insideCount = 0;

        if (!MeshFrustumCutter.TryCut(
            sourceFilter.sharedMesh,
            source.transform,
            worldPlanes,
            MeshCutRetainSide.Inside,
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
                worldToCameraMatrix,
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
                captureCameraTransform,
                true);

            insideCount = 1;
        }

        Debug.Log(
            $"{source.name}：Inside {insideCount} 個。",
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

    // 將來源 Mesh 局部座標轉換成 Capture Camera 局部座標。
    private bool TryConvertMeshToCameraSpace(
        Mesh mesh,
        Transform sourceTransform,
        Matrix4x4 worldToCameraMatrix,
        out string error)
    {
        error = null;

        if (mesh == null || sourceTransform == null)
        {
            error = "Mesh 或來源 Transform 為空。";
            return false;
        }

        Matrix4x4 sourceToCamera =
            worldToCameraMatrix *
            sourceTransform.localToWorldMatrix;

        float determinant = sourceToCamera.determinant;
        if (Mathf.Abs(determinant) < 0.00000001f)
        {
            error = "來源到相機的轉換矩陣不可逆，請檢查物件是否有 0 縮放。";
            return false;
        }

        // 不以 isReadable 屬性提前判定失敗；直接嘗試存取資料。
        // 若 Unity 實際禁止讀寫，會由例外提供確切錯誤。
        try
        {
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
        catch (Exception exception)
        {
            error =
                $"Mesh「{mesh.name}」在相機座標轉換時，Unity 不允許讀寫所需資料。" +
                $"實際錯誤：{exception.GetType().Name}: {exception.Message}";
            return false;
        }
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
            {
                if (Application.isPlaying)
                    Destroy(filter.sharedMesh);
                else
                    DestroyImmediate(filter.sharedMesh);
            }

            if (Application.isPlaying)
                Destroy(result);
            else
                DestroyImmediate(result);
        }

        generatedObjects.Clear();
        Debug.Log("Scene Cut 測試輸出已清除；原始場景物件未受影響。", this);
    }
}
