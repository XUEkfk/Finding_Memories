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
    private readonly List<GameObject> generatedInsideObjects = new List<GameObject>();

    // * 提供給 #15 的切割結果；內容只包含 Capture Camera 座標系的 Inside 物件。
    public IReadOnlyList<GameObject> GeneratedInsideObjects => generatedInsideObjects;
    public PhotoFrustumDetector Detector => frustumDetector;

    [ContextMenu("B2 / Cut All Detected Scene Candidates")]
    public void CutAllDetectedCandidates()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請在 Play Mode 執行場景切割測試。", this);
            return;
        }

        // 不可在多 Capture Camera 場景中全域尋找，必須由所屬 PhotoCaptureSource 明確指定。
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
                worldPlanes, out int candidateInsideCount, out int candidateOutsideCount))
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
            GameObject insideObject = CreateResult(
                source,
                "Inside_CameraSpace",
                cutResult.InsideMesh,
                sourceRenderer,
                frustumDetector.CaptureCamera.transform,
                true);

            if (insideObject != null)
                generatedInsideObjects.Add(insideObject);

            insideCount = insideObject != null ? 1 : 0;
        }

        for (int i = 0; i < cutResult.OutsideMeshes.Count; i++)
        {
            CreateResult(source, "Outside_" + (i + 1), cutResult.OutsideMeshes[i], sourceRenderer);
            outsideCount++;
        }

        Debug.Log(
            $"{source.name}：Outside {outsideCount} 個，Inside {insideCount} 個。",
            source);

        return true;
    }

    private GameObject CreateResult(
        GameObject source,
        string suffix,
        Mesh mesh,
        MeshRenderer sourceRenderer,
        Transform resultParent = null,
        bool useIdentityTransform = false)
    {
        if (mesh == null)
            return null;

        // * 先在 inactive staging parent 底下複製，避免 Instantiate 時
        // * Dynamic Rigidbody 與來源 Concave MeshCollider 先被物理系統註冊。
        Transform targetParent = resultParent != null ? resultParent : source.transform.parent;
        GameObject stagingRoot = new GameObject(source.name + "_Cut_Staging");
        stagingRoot.transform.SetParent(targetParent, false);
        stagingRoot.SetActive(false);

        // * 完整保留來源 Component 與子物件階層；此時結果仍不會啟用物理碰撞。
        GameObject result = Instantiate(source, stagingRoot.transform, false);
        result.name = source.name + "_SceneCut_" + suffix;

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

        // * 只替換複製物件的切割 Mesh，不動來源物件。
        MeshFilter filter = result.GetComponent<MeshFilter>();
        if (filter == null)
            filter = result.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = result.GetComponent<MeshRenderer>();
        if (renderer == null)
            renderer = result.AddComponent<MeshRenderer>();

        // * 若來源有 MeshCollider，讓碰撞網格同步使用切割後的 Mesh。
        // * 固定物件保留非凸面碰撞；只有實際受 Dynamic Rigidbody 驅動的 MeshCollider 才改為 Convex。
        // * 不新增 Rigidbody，也不改變視覺 Mesh。
        MeshCollider[] meshColliders = result.GetComponentsInChildren<MeshCollider>(true);
        for (int i = 0; i < meshColliders.Length; i++)
        {
            MeshCollider meshCollider = meshColliders[i];

            Rigidbody attachedBody = meshCollider.attachedRigidbody;
            bool hasDynamicBody = attachedBody != null && !attachedBody.isKinematic;

            // * 先設定 Convex，再指派 Mesh，確保啟用物理前完成碰撞器配置。
            if (hasDynamicBody)
                meshCollider.convex = true;

            // 根物件使用切割後的 Mesh；子物件的碰撞網格維持來源設定。
            if (meshCollider.gameObject == result)
            {
                meshCollider.sharedMesh = null;
                meshCollider.sharedMesh = mesh;
            }
        }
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

        // * staging parent 與正式 parent 使用相同座標基準；設定完成後再移出 staging。
        result.transform.SetParent(targetParent, false);
        Destroy(stagingRoot);

        generatedObjects.Add(result);
        return result;
    }

    // * 將來源 Mesh 局部座標轉換成 Capture Camera 局部座標。
    private bool TryConvertMeshToCameraSpace(
        Mesh mesh,
        Transform sourceTransform,
        Transform captureCameraTransform,
        out string error)
    {
        Debug.Log(
            $"[Mesh Debug] " +
            $"Name={mesh.name}, " +
            $"InstanceID={mesh.GetInstanceID()}, " +
            $"IsReadable={mesh.isReadable}, " +
            $"IsPlaying={Application.isPlaying}, " +
            $"Frame={Time.frameCount}"
        );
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
        generatedInsideObjects.Clear();
        Debug.Log("Scene Cut 測試輸出已清除；原始場景物件未受影響。", this);
    }
}
