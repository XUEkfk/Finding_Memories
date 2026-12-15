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

    [ContextMenu("B2 / Cut All Detected Scene Candidates")]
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
            Debug.LogError("Scene Cut 失敗：找不到 PhotoFrustumDetector。", this);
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
            CreateResult(source, "Inside_Final", cutResult.InsideMesh, sourceRenderer);
            insideCount = 1;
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

    private void CreateResult(
        GameObject source,
        string suffix,
        Mesh mesh,
        MeshRenderer sourceRenderer)
    {
        if (mesh == null)
            return;

        GameObject result = new GameObject(source.name + "_SceneCut_" + suffix);
        result.transform.SetParent(source.transform.parent, false);
        result.transform.localPosition = source.transform.localPosition;
        result.transform.localRotation = source.transform.localRotation;
        result.transform.localScale = source.transform.localScale;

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
