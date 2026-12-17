
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 暫時恢復舊版 B2 完整切割流程，用於診斷。
/// 不使用新版 Snapshot、MeshFrustumCutter 或相機座標轉換。
/// 原始場景物件不會被刪除或隱藏。
/// </summary>
[DisallowMultipleComponent]
public class PhotoFrustumSceneCutLegacyDiagnostic : MonoBehaviour
{
    [Header("Phase A Detector")]
    [SerializeField] private PhotoFrustumDetector frustumDetector;

    [Header("Cap Material (falls back to source material 0)")]
    [SerializeField] private Material capMaterial;

    private readonly HashSet<GameObject> candidates =
        new HashSet<GameObject>();

    private readonly List<GameObject> generatedObjects =
        new List<GameObject>();

    private static readonly string[] PlaneNames =
    {
        "Left", "Right", "Top", "Bottom"
    };

    [ContextMenu("Legacy B2 / Cut All Detected Candidates")]
    public void CutAllDetectedCandidates()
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
            Debug.LogError("Legacy Scene Cut 失敗：找不到 PhotoFrustumDetector。", this);
            return;
        }

        if (generatedObjects.Count > 0)
        {
            Debug.LogWarning(
                "已有上一輪輸出，請先執行 Legacy B2 / Clear Results。",
                this);
            return;
        }

        // 直接使用 Detector 目前已建立的四個世界平面。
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
                    "Legacy Scene Cut 失敗：四個數學平面尚未建立。請先執行 Phase A 偵測。",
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

            MeshFilter sourceFilter =
                candidate.GetComponent<MeshFilter>();

            MeshRenderer sourceRenderer =
                candidate.GetComponent<MeshRenderer>();

            if (sourceFilter == null ||
                sourceRenderer == null ||
                sourceFilter.sharedMesh == null)
            {
                unsupportedCount++;

                Debug.LogWarning(
                    $"Legacy Scene Cut 略過 {candidate.name}：需要同一個 GameObject 上有有效的 MeshFilter 與 MeshRenderer。",
                    candidate);

                continue;
            }

            if (TryCutCandidate(
                candidate,
                sourceFilter,
                sourceRenderer,
                worldPlanes,
                out int candidateInsideCount,
                out int candidateOutsideCount))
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
            $"Legacy Scene Cut 完成：候選 {candidates.Count} 個，" +
            $"成功 {successCount} 個，失敗 {failedCount} 個，" +
            $"不支援 {unsupportedCount} 個；" +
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

        Mesh sourceMesh = sourceFilter.sharedMesh;

        // 舊版流程：先複製來源 Mesh，再對複製品進行切割。
        Debug.Log(
            $"[Legacy Mesh Check] {source.name}：" +
            $"Source Readable = {sourceMesh.isReadable}",
            source);

        Mesh currentInside = Instantiate(sourceMesh);
        currentInside.name = sourceMesh.name + "_Legacy_SceneCut_Working";

        Debug.Log(
            $"[Legacy Mesh Check] {source.name}：" +
            $"Clone Readable = {currentInside.isReadable}",
            source);

        var outsideMeshes = new List<Mesh>();

        for (int i = 0; i < worldPlanes.Length; i++)
        {
            Plane localPlane =
                TransformPlaneToLocal(worldPlanes[i], source.transform);

            int side = ClassifyMeshSide(currentInside, localPlane);

            if (side == 0)
            {
                if (!MeshPlaneCutter.TryCut(
                    currentInside,
                    localPlane,
                    out Mesh positiveMesh,
                    out Mesh negativeMesh,
                    out string error))
                {
                    DestroyTemporaryMeshes(outsideMeshes);

                    if (currentInside != null)
                        Destroy(currentInside);

                    Debug.LogError(
                        $"Legacy Scene Cut：{source.name} 在 {PlaneNames[i]} 平面切割失敗：{error}",
                        source);

                    return false;
                }

                outsideMeshes.Add(negativeMesh);

                Destroy(currentInside);
                currentInside = positiveMesh;
            }
            else if (side < 0)
            {
                // 整個 Mesh 位於目前平面的外側。
                outsideMeshes.Add(currentInside);
                currentInside = null;
                break;
            }

            // side > 0：整個 Mesh 位於目前平面的內側。
        }

        if (currentInside != null)
        {
            CreateResult(
                source,
                "Inside_Final",
                currentInside,
                sourceRenderer);

            insideCount = 1;
        }

        for (int i = 0; i < outsideMeshes.Count; i++)
        {
            CreateResult(
                source,
                $"Outside_{i + 1}",
                outsideMeshes[i],
                sourceRenderer);

            outsideCount++;
        }

        Debug.Log(
            $"{source.name}：Outside {outsideCount} 個，Inside {insideCount} 個。",
            source);

        return true;
    }

    /// <summary>
    /// 1：全部頂點在正側
    /// -1：全部頂點在負側
    /// 0：平面穿過 Mesh
    /// </summary>
    private static int ClassifyMeshSide(Mesh mesh, Plane plane)
    {
        bool hasPositive = false;
        bool hasNegative = false;

        Vector3[] vertices = mesh.vertices;

        for (int i = 0; i < vertices.Length; i++)
        {
            float distance =
                plane.GetDistanceToPoint(vertices[i]);

            if (distance > 0.00001f)
                hasPositive = true;
            else if (distance < -0.00001f)
                hasNegative = true;

            if (hasPositive && hasNegative)
                return 0;
        }

        if (hasNegative && !hasPositive)
            return -1;

        return 1;
    }

    /// <summary>
    /// 將世界座標平面轉換成目標 Mesh 的局部座標。
    /// </summary>
    private static Plane TransformPlaneToLocal(
        Plane worldPlane,
        Transform target)
    {
        Vector3 worldPoint =
            -worldPlane.distance * worldPlane.normal;

        Vector3 localPoint =
            target.InverseTransformPoint(worldPoint);

        Matrix4x4 normalMatrix =
            target.localToWorldMatrix.transpose;

        Vector3 localNormal =
            normalMatrix.MultiplyVector(worldPlane.normal).normalized;

        return new Plane(localNormal, localPoint);
    }

    private void CreateResult(
        GameObject source,
        string suffix,
        Mesh mesh,
        MeshRenderer sourceRenderer)
    {
        if (mesh == null)
            return;

        GameObject result =
            new GameObject(source.name + "_Legacy_SceneCut_" + suffix);

        result.transform.SetParent(source.transform.parent, false);
        result.transform.localPosition = source.transform.localPosition;
        result.transform.localRotation = source.transform.localRotation;
        result.transform.localScale = source.transform.localScale;

        MeshFilter filter = result.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = result.AddComponent<MeshRenderer>();

        Material[] sourceMaterials =
            sourceRenderer.sharedMaterials;

        Material[] outputMaterials =
            new Material[mesh.subMeshCount];

        for (int i = 0; i < outputMaterials.Length; i++)
        {
            if (i < sourceMaterials.Length &&
                sourceMaterials[i] != null)
            {
                outputMaterials[i] = sourceMaterials[i];
            }
            else if (capMaterial != null)
            {
                outputMaterials[i] = capMaterial;
            }
            else if (sourceMaterials.Length > 0)
            {
                outputMaterials[i] = sourceMaterials[0];
            }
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

    [ContextMenu("Legacy B2 / Clear Results")]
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

        Debug.Log(
            "Legacy Scene Cut 輸出已清除；原始場景物件未受影響。",
            this);
    }

    private static void DestroyTemporaryMeshes(List<Mesh> meshes)
    {
        for (int i = 0; i < meshes.Count; i++)
        {
            if (meshes[i] != null)
                Destroy(meshes[i]);
        }
    }
}
