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
            // * Mesh 保持來源物件的局部座標；CreateResult 會將完整物件階層
            // * 以世界座標不變的方式掛到 Capture Camera，避免 Rigidbody / 子 Collider 位移。
            GameObject insideObject = CreateResult(
                source,
                "Inside_CameraSpace",
                cutResult.InsideMesh,
                sourceRenderer,
                frustumDetector.CaptureCamera.transform);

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
        Transform resultParent = null)
    {
        if (mesh == null)
            return null;

        // * 先在 inactive staging parent 底下複製，避免 Instantiate 時
        // * Dynamic Rigidbody 與來源 Concave MeshCollider 先被物理系統註冊。
        Transform targetParent = resultParent != null ? resultParent : source.transform.parent;
        GameObject stagingRoot = new GameObject(source.name + "_Cut_Staging");
        stagingRoot.transform.SetParent(targetParent, false);
        stagingRoot.SetActive(false);

        // * 使用 worldPositionStays=true 保留來源的世界 Transform。
        // * Mesh 維持來源局部座標，因此根 Rigidbody、根 Collider 與子物件 Collider
        // * 都會留在原本相對位置，不再把整個物件壓到 Capture Camera 原點。
        GameObject result = Instantiate(source, stagingRoot.transform, true);
        result.name = source.name + "_SceneCut_" + suffix;

        // * 對焦期間的切割結果只供視覺預覽，不可參與場景碰撞或玩家互動。
        DisableTemporaryPhysicsAndInteraction(result);

        // * #13 暫存副本繼承來源的原始物理狀態，但維持偵測期間的凍結狀態。
        IPhysicsStateControl sourceState = source.GetComponent<PhysicsStateController>();
        IPhysicsStateControl resultState = result.GetComponent<PhysicsStateController>();
        if (sourceState != null && resultState != null)
            resultState.InitializeAsCopy(sourceState.OriginalIsKinematic, true);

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
            IPhysicsStateControl bodyState = attachedBody != null
                ? attachedBody.GetComponent<PhysicsStateController>()
                : null;
            bool hasDynamicBody = attachedBody != null &&
                (bodyState != null ? !bodyState.OriginalIsKinematic : !attachedBody.isKinematic);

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

        // * 移出 staging 時保留世界 Transform，讓結果在 Capture Camera 下取得正確的相對座標。
        result.transform.SetParent(targetParent, true);
        Destroy(stagingRoot);

        generatedObjects.Add(result);
        return result;
    }


    // * 暫存幾何副本不能推動原始物件，也不能被 PlayerInteraction 射線選中。
    private static void DisableTemporaryPhysicsAndInteraction(GameObject result)
    {
        Collider[] colliders = result.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        MonoBehaviour[] behaviours = result.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null)
                continue;

            if (behaviour is InteractionObject || behaviour is IInteractable)
                behaviour.enabled = false;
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

            // * Destroy 會延遲到 frame 結束；先停用整個副本，立即移除碰撞與互動。
            result.SetActive(false);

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
