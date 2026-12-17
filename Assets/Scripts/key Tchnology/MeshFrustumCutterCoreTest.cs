using UnityEngine;

/// <summary>
/// 共用四平面核心的獨立 Play Mode 測試器。
/// 驗證 Inside、Outside、Both 三種回傳模式一致，且不修改來源 Mesh。
/// </summary>
[DisallowMultipleComponent]
public class MeshFrustumCutterCoreTest : MonoBehaviour
{
    [Header("測試輸入")]
    [SerializeField] private PhotoFrustumDetector frustumDetector;
    [SerializeField] private MeshFilter sourceFilter;

    [ContextMenu("Core Test / Verify Retain Modes")]
    public void VerifyRetainModes()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請在 Play Mode 執行共用核心測試。", this);
            return;
        }

        if (frustumDetector == null || sourceFilter == null || sourceFilter.sharedMesh == null)
        {
            Debug.LogError("Core Test 失敗：請指定 Detector 與有效的來源 MeshFilter。", this);
            return;
        }

        Plane[] worldPlanes =
        {
            frustumDetector.LeftBoundaryPlane,
            frustumDetector.RightBoundaryPlane,
            frustumDetector.TopBoundaryPlane,
            frustumDetector.BottomBoundaryPlane
        };

        Mesh originalMesh = sourceFilter.sharedMesh;
        int originalVertexCount = originalMesh.vertexCount;

        if (!RunMode(MeshCutRetainSide.Inside, out bool hasInside, out int insideOutsideCount))
            return;

        if (!RunMode(MeshCutRetainSide.Outside, out bool outsideHasInside, out int outsideCount))
            return;

        if (!RunMode(MeshCutRetainSide.Both, out bool bothHasInside, out int bothOutsideCount))
            return;

        if (insideOutsideCount != 0 || outsideHasInside ||
            hasInside != bothHasInside || outsideCount != bothOutsideCount)
        {
            Debug.LogError("Core Test 失敗：Inside／Outside／Both 的輸出內容不一致。", this);
            return;
        }

        if (sourceFilter.sharedMesh != originalMesh ||
            originalMesh == null ||
            originalMesh.vertexCount != originalVertexCount)
        {
            Debug.LogError("Core Test 失敗：來源 Mesh 在測試後發生變更。", this);
            return;
        }

        Debug.Log(
            $"Core Test 通過：Inside 有結果={hasInside}；Outside 片段={outsideCount}；Both 與單側模式一致；來源 Mesh 未被替換或改動。",
            this);

        bool RunMode(
            MeshCutRetainSide mode,
            out bool modeHasInside,
            out int modeOutsideCount)
        {
            modeHasInside = false;
            modeOutsideCount = 0;

            if (!MeshFrustumCutter.TryCut(
                originalMesh,
                sourceFilter.transform,
                worldPlanes,
                mode,
                out MeshFrustumCutResult result,
                out string error))
            {
                Debug.LogError($"Core Test {mode} 失敗：{error}", this);
                return false;
            }

            modeHasInside = result.InsideMesh != null;
            modeOutsideCount = result.OutsideMeshes.Count;

            if (mode != MeshCutRetainSide.Outside && result.InsideMesh != null)
                Destroy(result.InsideMesh);

            for (int i = 0; i < result.OutsideMeshes.Count; i++)
                Destroy(result.OutsideMeshes[i]);

            if (mode == MeshCutRetainSide.Inside && modeOutsideCount != 0)
            {
                Debug.LogError("Core Test Inside 模式不應回傳 Outside Mesh。", this);
                return false;
            }

            if (mode == MeshCutRetainSide.Outside && modeHasInside)
            {
                Debug.LogError("Core Test Outside 模式不應回傳 Inside Mesh。", this);
                return false;
            }

            return true;
        }
    }
}
