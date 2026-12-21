using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Issue #15 A 端場景切割與置換準備器。
/// 先建立 Outside 替換物件；只有交易提交時才停用原物件。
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
        public MeshCollider sourceCollider; // * 保留來源 MeshCollider 設定
        public CandidateResult result;
        public bool sourceWasActive;
        public readonly List<Mesh> outsideMeshes = new List<Mesh>();
        public readonly List<GameObject> replacementObjects = new List<GameObject>();
    }

    [Header("替換物件材質")]
    [SerializeField] private Material fallbackMaterial; // * 原物件缺少材質時使用的共用材質

    [Header("候選物件篩選")]
    [SerializeField] private LayerMask candidateLayers = ~0;
    [SerializeField] private Transform[] excludedRoots;

    private readonly List<StagedObject> stagedObjects = new List<StagedObject>();
    private readonly List<Mesh> ownedMeshes = new List<Mesh>();

    private bool replacementsPrepared;
    private bool commitStarted;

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

        MeshFilter[] meshFilters = FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        HashSet<GameObject> processedObjects = new HashSet<GameObject>();

        for (int i = 0; i < meshFilters.Length; i++)
        {
            MeshFilter filter = meshFilters[i];
            if (!IsValidCandidate(filter, photoTransform))
                continue;

            // 目前一個 GameObject 僅支援一組 MeshFilter / MeshRenderer。
            if (!processedObjects.Add(filter.gameObject))
                continue;

            MeshRenderer meshRenderer = filter.GetComponent<MeshRenderer>();
            Mesh sourceMesh = filter.sharedMesh;

            if (!GeometryUtility.TestPlanesAABB(worldPlanes, meshRenderer.bounds))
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
                sourceRenderer = meshRenderer,
                sourceCollider = filter.GetComponent<MeshCollider>(), // * MeshCollider 與 MeshFilter 位於同一物件
                sourceWasActive = filter.gameObject.activeSelf
            };

            if (cutResult.InsideMesh == null && cutResult.OutsideMeshes.Count > 0)
            {
                staged.result = CandidateResult.FullyOutside;
                FullyOutsideCount++;
                DestroyOwnedMesh(cutResult.OutsideMeshes);
            }
            else if (cutResult.InsideMesh != null && cutResult.OutsideMeshes.Count == 0)
            {
                staged.result = CandidateResult.FullyInside;
                FullyInsideCount++;
                DestroyOwnedMesh(cutResult.InsideMesh);
            }
            else if (cutResult.InsideMesh != null && cutResult.OutsideMeshes.Count > 0)
            {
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
            $"視錐內 {FullyInsideCount}，視錐外 {FullyOutsideCount}，跨界 {BoundaryCount}。",
            this);

        return true;
    }

    /// <summary>
    /// 依 Outside Mesh 建立尚未啟用的替換物件。
    /// 複製 MeshFilter、MeshRenderer、材質及來源 MeshCollider 設定，不複製互動腳本。
    /// </summary>
    public bool TryCreateReplacementObjects(out string error)
    {
        error = null;

        if (!HasPreparedResult || commitStarted)
        {
            error = "沒有可用的 A 端切割結果，或提交已經開始。";
            return false;
        }

        if (replacementsPrepared)
            return true;

        try
        {
            for (int i = 0; i < stagedObjects.Count; i++)
            {
                StagedObject staged = stagedObjects[i];
                if (staged.result != CandidateResult.CrossesBoundary)
                    continue;

                if (staged.sourceFilter == null || staged.sourceRenderer == null)
                {
                    error = "跨界來源物件已不存在，無法建立 Outside 替換物件。";
                    DestroyReplacementObjects();
                    return false;
                }

                for (int meshIndex = 0; meshIndex < staged.outsideMeshes.Count; meshIndex++)
                {
                    Mesh outsideMesh = staged.outsideMeshes[meshIndex];
                    if (outsideMesh == null || outsideMesh.vertexCount == 0)
                    {
                        error = "Outside 結果包含空 Mesh。";
                        DestroyReplacementObjects();
                        return false;
                    }

                    GameObject replacement = CreateReplacementObject(staged, outsideMesh, out error);
                    if (replacement == null)
                    {
                        error = "建立 Outside 替換物件失敗。";
                        DestroyReplacementObjects();
                        return false;
                    }

                    staged.replacementObjects.Add(replacement);
                }

                if (staged.replacementObjects.Count == 0)
                {
                    error = "跨界物件沒有可用的 Outside 替換片段。";
                    DestroyReplacementObjects();
                    return false;
                }
            }

            replacementsPrepared = true;
            return true;
        }
        catch (System.Exception exception)
        {
            error = exception.Message;
            DestroyReplacementObjects();
            Debug.LogException(exception, this);
            return false;
        }
    }

    private GameObject CreateReplacementObject(StagedObject staged, Mesh outsideMesh, out string error)
    {
        error = null;
        GameObject sourceObject = staged.sourceFilter.gameObject;
        GameObject replacement = new GameObject(sourceObject.name + "_Outside");

        replacement.SetActive(false);
        replacement.layer = sourceObject.layer;
        replacement.tag = sourceObject.tag;
        replacement.isStatic = sourceObject.isStatic;
        replacement.transform.SetParent(sourceObject.transform.parent, false);
        replacement.transform.localPosition = sourceObject.transform.localPosition;
        replacement.transform.localRotation = sourceObject.transform.localRotation;
        replacement.transform.localScale = sourceObject.transform.localScale;

        MeshFilter filter = replacement.AddComponent<MeshFilter>();
        filter.sharedMesh = outsideMesh;

        MeshRenderer renderer = replacement.AddComponent<MeshRenderer>();
        if (!CopyRendererSettings(staged.sourceRenderer, renderer, outsideMesh.subMeshCount, out string materialError)) // *
        {
            error = materialError;
            Destroy(replacement);
            return null;
        }

        // * 來源有 MeshCollider 時，讓新碰撞體使用相同的 Outside Mesh。
        if (staged.sourceCollider != null)
        {
            MeshCollider targetCollider = replacement.AddComponent<MeshCollider>();
            CopyMeshColliderSettings(staged.sourceCollider, targetCollider, outsideMesh);
        }

        return replacement;
    }

    // * 複製來源 MeshCollider 設定，並將碰撞網格換成切割後的 Outside Mesh。
    private void CopyMeshColliderSettings(
        MeshCollider source,
        MeshCollider target,
        Mesh outsideMesh)
    {
        target.sharedMaterial = source.sharedMaterial;
        target.convex = source.convex;
        target.isTrigger = source.isTrigger;
        target.cookingOptions = source.cookingOptions;
        target.contactOffset = source.contactOffset;
        target.sharedMesh = outsideMesh;
    }

    private bool CopyRendererSettings(
        MeshRenderer source,
        MeshRenderer target,
        int targetSubMeshCount,
        out string error) // *
    {
        error = null;

        target.shadowCastingMode = source.shadowCastingMode;
        target.receiveShadows = source.receiveShadows;
        target.lightProbeUsage = source.lightProbeUsage;
        target.reflectionProbeUsage = source.reflectionProbeUsage;
        target.motionVectorGenerationMode = source.motionVectorGenerationMode;
        target.allowOcclusionWhenDynamic = source.allowOcclusionWhenDynamic;
        target.renderingLayerMask = source.renderingLayerMask;
        target.sortingLayerID = source.sortingLayerID;
        target.sortingOrder = source.sortingOrder;
        target.lightmapIndex = source.lightmapIndex;
        target.lightmapScaleOffset = source.lightmapScaleOffset;
        target.probeAnchor = source.probeAnchor;

        Material[] sourceMaterials = source.sharedMaterials;
        Material[] targetMaterials = new Material[targetSubMeshCount];

        for (int i = 0; i < targetMaterials.Length; i++)
        {
            // * 優先保留來源相同索引的材質。
            if (i < sourceMaterials.Length && sourceMaterials[i] != null)
            {
                targetMaterials[i] = sourceMaterials[i];
            }
            // * 來源缺少材質時，使用 Inspector 指定的共用材質。
            else if (fallbackMaterial != null)
            {
                targetMaterials[i] = fallbackMaterial;
            }
            else
            {
                error =
                    $"物件「{source.name}」的材質槽 {i} 沒有有效材質，" +
                    "而 PhotoPlacementSceneCutter 尚未指定 Fallback Material。";
                return false;
            }
        }

        target.sharedMaterials = targetMaterials;
        return true;
    }

    /// <summary>
    /// 交易提交第一步：停用 A 原物件，再啟用 Outside 替換物件。
    /// 若過程失敗，立即恢復來源物件。
    /// </summary>
    public bool BeginCommit(out string error)
    {
        error = null;

        if (!HasPreparedResult || !replacementsPrepared || commitStarted)
        {
            error = "A 端結果尚未完成準備，不能開始提交。";
            return false;
        }

        commitStarted = true;

        try
        {
            for (int i = 0; i < stagedObjects.Count; i++)
            {
                StagedObject staged = stagedObjects[i];
                if (staged.result == CandidateResult.FullyOutside)
                    continue;

                if (staged.sourceFilter == null)
                    throw new System.InvalidOperationException("A 端來源物件在提交前已不存在。");

                staged.sourceFilter.gameObject.SetActive(false);
            }

            for (int i = 0; i < stagedObjects.Count; i++)
            {
                StagedObject staged = stagedObjects[i];
                for (int j = 0; j < staged.replacementObjects.Count; j++)
                {
                    if (staged.replacementObjects[j] == null)
                        throw new System.InvalidOperationException("Outside 替換物件在提交前已遺失.");

                    staged.replacementObjects[j].SetActive(true);
                }
            }

            return true;
        }
        catch (System.Exception exception)
        {
            error = exception.Message;
            RollbackCommit();
            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// 交易成功後才正式銷毀 A 原物件，並將 Outside Mesh 所有權交給替換物件。
    /// </summary>
    public void CompleteCommit()
    {
        if (!commitStarted)
            return;

        for (int i = 0; i < stagedObjects.Count; i++)
        {
            StagedObject staged = stagedObjects[i];
            if (staged.result == CandidateResult.FullyOutside)
                continue;

            if (staged.sourceFilter != null)
                Destroy(staged.sourceFilter.gameObject);
        }

        // Outside Mesh 現在由替換物件的 MeshFilter 使用，不可再由 Cutter 銷毀。
        ownedMeshes.Clear();
        stagedObjects.Clear();
        ResetState();
    }

    /// <summary>
    /// 交易失敗時重新啟用 A 原物件，並清除替換物件。
    /// </summary>
    public void RollbackCommit()
    {
        if (!commitStarted && !replacementsPrepared)
            return;

        for (int i = 0; i < stagedObjects.Count; i++)
        {
            StagedObject staged = stagedObjects[i];

            if (staged.sourceFilter != null)
                staged.sourceFilter.gameObject.SetActive(staged.sourceWasActive);

            for (int j = 0; j < staged.replacementObjects.Count; j++)
            {
                GameObject replacement = staged.replacementObjects[j];
                if (replacement != null)
                {
                    replacement.SetActive(false);
                    Destroy(replacement);
                }
            }

            staged.replacementObjects.Clear();
        }

        replacementsPrepared = false;
        commitStarted = false;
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
            (candidate == photoTransform || candidate.IsChildOf(photoTransform)))
            return false;

        if (IsUnderExcludedRoot(candidate))
            return false;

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
            if (excluded != null &&
                (candidate == excluded || candidate.IsChildOf(excluded)))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 清除本元件持有的暫存 Mesh 與尚未提交的替換物件。
    /// </summary>
    public void ClearPreparedResults()
    {
        if (commitStarted)
            RollbackCommit();

        DestroyReplacementObjects();

        for (int i = 0; i < ownedMeshes.Count; i++)
        {
            if (ownedMeshes[i] != null)
                Destroy(ownedMeshes[i]);
        }

        ownedMeshes.Clear();
        stagedObjects.Clear();
        ResetState();
    }

    private void DestroyReplacementObjects()
    {
        for (int i = 0; i < stagedObjects.Count; i++)
        {
            StagedObject staged = stagedObjects[i];
            for (int j = 0; j < staged.replacementObjects.Count; j++)
            {
                if (staged.replacementObjects[j] != null)
                    Destroy(staged.replacementObjects[j]);
            }

            staged.replacementObjects.Clear();
        }

        replacementsPrepared = false;
    }

    private void ResetState()
    {
        CandidateCount = 0;
        FullyInsideCount = 0;
        FullyOutsideCount = 0;
        BoundaryCount = 0;
        HasPreparedResult = false;
        replacementsPrepared = false;
        commitStarted = false;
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
