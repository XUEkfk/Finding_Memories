using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Issue #15 A 端場景切割準備器。
/// 只建立暫存切割結果，不刪除、不替換原始場景物件。
/// </summary>
public class PhotoPlacementSceneCutter : MonoBehaviour
{
    public enum CandidateResult
    {
        FullyInside,
        FullyOutside,
        CrossesBoundary
    }

    private sealed class StagedObject
    {
        public MeshFilter sourceFilter;
        public MeshRenderer sourceRenderer;
        public CandidateResult result;
        public readonly List<Mesh> outsideMeshes = new List<Mesh>();
    }

    [Header("候選物件篩選")]
    [SerializeField] private LayerMask candidateLayers = ~0;
    [SerializeField] private Transform[] excludedRoots;

    private readonly List<StagedObject> stagedObjects = new List<StagedObject>();
    private readonly List<Mesh> ownedMeshes = new List<Mesh>();

    public int CandidateCount { get; private set; }
    public int FullyInsideCount { get; private set; }
    public int FullyOutsideCount { get; private set; }
    public int BoundaryCount { get; private set; }
    public bool HasPreparedResult { get; private set; }

    /// <summary>
    /// 使用照片 Capture Camera 的投影尺寸，以及玩家相機的世界姿態，
    /// 準備 A 場景的 Inside / Outside 切割結果。
    /// </summary>
    public bool TryPrepare(
        Camera projectionSource,
        Transform placementCamera,
        Transform photoTransform)
    {
        ClearPreparedResults();

        if (!Application.isPlaying)
        {
            Debug.LogWarning("PhotoPlacementSceneCutter 只能在 Play Mode 執行。", this);
            return false;
        }

        if (projectionSource == null || placementCamera == null)
        {
            Debug.LogError("PhotoPlacementSceneCutter：Capture Camera 或玩家 Camera 不存在。", this);
            return false;
        }

        if (!PhotoPlacementFrustumUtility.TryBuildWorldPlanes(
            projectionSource,
            placementCamera,
            out Plane[] worldPlanes,
            out string planeError))
        {
            Debug.LogError("PhotoPlacementSceneCutter：建立虛擬視錐失敗。" + planeError, this);
            return false;
        }

        Plane[] boundsPlanes = worldPlanes;
        MeshFilter[] meshFilters = FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);

        for (int i = 0; i < meshFilters.Length; i++)
        {
            MeshFilter filter = meshFilters[i];
            if (!IsValidCandidate(filter, photoTransform))
                continue;

            MeshRenderer meshRenderer = filter.GetComponent<MeshRenderer>();
            Mesh sourceMesh = filter.sharedMesh;

            // Bounds 僅作為粗略篩選；最終分類仍由實際 Mesh 六平面切割結果決定。
            if (!GeometryUtility.TestPlanesAABB(boundsPlanes, meshRenderer.bounds))
                continue;

            CandidateCount++;

            if (!MeshFrustumCutter.TryCut(
                sourceMesh,
                filter.transform,
                worldPlanes,
                MeshCutRetainSide.Both,
                out MeshFrustumCutResult cutResult,
                out string cutError))
            {
                Debug.LogError(
                    $"PhotoPlacementSceneCutter：切割「{filter.name}」失敗：{cutError}",
                    filter);
                ClearPreparedResults();
                return false;
            }

            StagedObject staged = new StagedObject
            {
                sourceFilter = filter,
                sourceRenderer = meshRenderer
            };

            if (cutResult.InsideMesh == null && cutResult.OutsideMeshes.Count > 0)
            {
                // 整個 Mesh 都在視錐外，原始物件不需要替換。
                staged.result = CandidateResult.FullyOutside;
                FullyOutsideCount++;
                DestroyOwnedMesh(cutResult.OutsideMeshes);
            }
            else if (cutResult.InsideMesh != null && cutResult.OutsideMeshes.Count == 0)
            {
                // 整個 Mesh 都在視錐內；目前只記錄，尚不刪除原物件。
                staged.result = CandidateResult.FullyInside;
                FullyInsideCount++;
                DestroyOwnedMesh(cutResult.InsideMesh);
            }
            else if (cutResult.InsideMesh != null && cutResult.OutsideMeshes.Count > 0)
            {
                // 跨越邊界：保留 Outside 幾何，Inside 暫存結果不再需要。
                staged.result = CandidateResult.CrossesBoundary;
                BoundaryCount++;
                DestroyOwnedMesh(cutResult.InsideMesh);

                for (int meshIndex = 0; meshIndex < cutResult.OutsideMeshes.Count; meshIndex++)
                {
                    Mesh outsideMesh = cutResult.OutsideMeshes[meshIndex];
                    if (outsideMesh == null)
                        continue;

                    staged.outsideMeshes.Add(outsideMesh);
                    ownedMeshes.Add(outsideMesh);
                }
            }
            else
            {
                // 沒有任何可用輸出，視為準備失敗，避免錯誤地提交空結果。
                DestroyOwnedMesh(cutResult.InsideMesh);
                DestroyOwnedMesh(cutResult.OutsideMeshes);
                Debug.LogError(
                    $"PhotoPlacementSceneCutter：「{filter.name}」沒有產生有效的 Inside / Outside 結果。",
                    filter);
                ClearPreparedResults();
                return false;
            }

            stagedObjects.Add(staged);
        }

        HasPreparedResult = true;

        Debug.Log(
            $"#15 A 端切割準備完成：候選 {CandidateCount}，" +
            $"視錐內 {FullyInsideCount}，視錐外 {FullyOutsideCount}，跨界 {BoundaryCount}。" +
            "目前只保存暫存結果，尚未修改原始場景。",
            this);

        return true;
    }

    private bool IsValidCandidate(MeshFilter filter, Transform photoTransform)
    {
        if (filter == null || !filter.gameObject.activeInHierarchy)
            return false;

        if ((candidateLayers.value & (1 << filter.gameObject.layer)) == 0)
            return false;

        MeshRenderer meshRenderer = filter.GetComponent<MeshRenderer>();
        if (meshRenderer == null || !meshRenderer.enabled || filter.sharedMesh == null)
            return false;

        Transform candidate = filter.transform;

        if (photoTransform != null &&
            (candidate == photoTransform || candidate.IsChildOf(photoTransform) ||
             photoTransform.IsChildOf(candidate)))
            return false;

        if (IsUnderExcludedRoot(candidate))
            return false;

        // 不把系統自己的偵測體積、生成結果或玩家本體當成可切割場景物件。
        if (filter.GetComponentInParent<PhotoFrustumDetector>() != null ||
            filter.GetComponentInParent<PhotoSceneGenerator>() != null ||
            filter.GetComponentInParent<PhotoPlacementSceneCutter>() != null)
            return false;

        return true;
    }

    private bool IsUnderExcludedRoot(Transform candidate)
    {
        if (excludedRoots == null)
            return false;

        for (int i = 0; i < excludedRoots.Length; i++)
        {
            Transform excluded = excludedRoots[i];
            if (excluded == null)
                continue;

            if (candidate == excluded || candidate.IsChildOf(excluded))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 清除本元件持有的暫存 Mesh，不影響場景原始 Mesh。
    /// </summary>
    public void ClearPreparedResults()
    {
        for (int i = 0; i < ownedMeshes.Count; i++)
        {
            if (ownedMeshes[i] != null)
                Destroy(ownedMeshes[i]);
        }

        ownedMeshes.Clear();
        stagedObjects.Clear();

        CandidateCount = 0;
        FullyInsideCount = 0;
        FullyOutsideCount = 0;
        BoundaryCount = 0;
        HasPreparedResult = false;
    }

    private void DestroyOwnedMesh(Mesh mesh)
    {
        if (mesh != null)
            Destroy(mesh);
    }

    private void DestroyOwnedMesh(List<Mesh> meshes)
    {
        for (int i = 0; i < meshes.Count; i++)
            DestroyOwnedMesh(meshes[i]);
    }

    private void OnDestroy()
    {
        ClearPreparedResults();
    }
}
