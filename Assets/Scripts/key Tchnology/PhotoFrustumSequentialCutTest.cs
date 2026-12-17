using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B2 測試器：透過共用四平面核心切割單一 Mesh。
/// 本測試保留 Inside 與 Outside 結果，不刪除原物件。
/// </summary>
[DisallowMultipleComponent]
public class PhotoFrustumSequentialCutTest : MonoBehaviour
{
    [Header("Phase A 偵測器")]
    [SerializeField] private PhotoFrustumDetector frustumDetector;

    [Header("封口材質（未指定時使用原物件第一個材質）")]
    [SerializeField] private Material capMaterial;

    [Header("測試輸出")]
    [SerializeField] private bool hideOriginalAfterSuccess = false;

    private readonly List<GameObject> generatedObjects = new List<GameObject>();

    [ContextMenu("B2 / Cut Mesh By Four Frustum Planes")]
    public void CutMeshByFourPlanes()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請在 Play Mode 執行 B2 四平面切割測試。", this);
            return;
        }

        if (frustumDetector == null)
        {
            Debug.LogError("B2 失敗：尚未指定 PhotoFrustumDetector。", this);
            return;
        }

        MeshFilter sourceFilter = GetComponent<MeshFilter>();
        MeshRenderer sourceRenderer = GetComponent<MeshRenderer>();
        if (sourceFilter == null || sourceRenderer == null || sourceFilter.sharedMesh == null)
        {
            Debug.LogError("B2 失敗：測試物件需要有效的 MeshFilter、MeshRenderer 與 Mesh。", this);
            return;
        }

        if (generatedObjects.Count > 0)
        {
            Debug.LogWarning("B2 已有上一輪輸出。請先執行 B2 / Clear Generated Results。", this);
            return;
        }

        Plane[] worldPlanes =
        {
            frustumDetector.LeftBoundaryPlane,
            frustumDetector.RightBoundaryPlane,
            frustumDetector.TopBoundaryPlane,
            frustumDetector.BottomBoundaryPlane
        };

        if (!MeshFrustumCutter.TryCut(
            sourceFilter.sharedMesh,
            transform,
            worldPlanes,
            MeshCutRetainSide.Both,
            out MeshFrustumCutResult cutResult,
            out string error))
        {
            Debug.LogError("B2 四平面切割失敗：" + error, this);
            return;
        }

        if (cutResult.InsideMesh != null)
            CreateResult("Inside_Final", cutResult.InsideMesh, sourceRenderer.sharedMaterials);

        for (int i = 0; i < cutResult.OutsideMeshes.Count; i++)
            CreateResult("Outside_" + (i + 1), cutResult.OutsideMeshes[i], sourceRenderer.sharedMaterials);

        if (hideOriginalAfterSuccess)
            sourceRenderer.enabled = false;

        Debug.Log(
            $"B2 四平面切割完成：Outside {cutResult.OutsideMeshes.Count} 個，Inside {(cutResult.InsideMesh != null ? 1 : 0)} 個。原始物件未刪除。",
            this);
    }

    private void CreateResult(string suffix, Mesh mesh, Material[] sourceMaterials)
    {
        if (mesh == null) return;

        GameObject result = new GameObject(name + "_B2_" + suffix);
        result.transform.SetPositionAndRotation(transform.position, transform.rotation);
        result.transform.localScale = transform.localScale;

        MeshFilter filter = result.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = result.AddComponent<MeshRenderer>();
        Material[] outputMaterials = new Material[mesh.subMeshCount];
        for (int i = 0; i < outputMaterials.Length; i++)
        {
            if (i < sourceMaterials.Length)
                outputMaterials[i] = sourceMaterials[i];
            else if (capMaterial != null)
                outputMaterials[i] = capMaterial;
            else if (sourceMaterials.Length > 0)
                outputMaterials[i] = sourceMaterials[0];
        }
        renderer.sharedMaterials = outputMaterials;
        renderer.shadowCastingMode = GetComponent<MeshRenderer>().shadowCastingMode;
        renderer.receiveShadows = GetComponent<MeshRenderer>().receiveShadows;

        generatedObjects.Add(result);
    }

    [ContextMenu("B2 / Clear Generated Results")]
    public void ClearGeneratedResults()
    {
        for (int i = generatedObjects.Count - 1; i >= 0; i--)
        {
            GameObject result = generatedObjects[i];
            if (result == null) continue;

            MeshFilter filter = result.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                Destroy(filter.sharedMesh);

            Destroy(result);
        }

        generatedObjects.Clear();

        MeshRenderer originalRenderer = GetComponent<MeshRenderer>();
        if (originalRenderer != null)
            originalRenderer.enabled = true;

        Debug.Log("B2 測試輸出已清除，原始物件已恢復顯示。", this);
    }
}
