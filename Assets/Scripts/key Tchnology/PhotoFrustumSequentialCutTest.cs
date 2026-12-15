using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B2 測試器：依序使用 Phase A 的 Left、Right、Top、Bottom 平面切割單一 Mesh。
/// 每一步保留視錐內側（Plane 正側），並累積視錐外側片段。
/// 本測試不刪除原物件、不執行正式場景替換。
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

        string[] planeNames = { "Left", "Right", "Top", "Bottom" };

        for (int i = 0; i < worldPlanes.Length; i++)
        {
            if (worldPlanes[i].normal.sqrMagnitude < 0.9f)
            {
                Debug.LogError("B2 失敗：Phase A 的四個數學平面尚未建立。請先在 PhotoFrustumDetector 執行 Phase A 偵測，再執行 B2。", this);
                return;
            }
        }

        // 使用獨立副本作為工作 Mesh，避免「整塊都在平面一側」時把原始 Mesh 當成輸出並誤刪。
        Mesh currentInside = Instantiate(sourceFilter.sharedMesh);
        currentInside.name = sourceFilter.sharedMesh.name + "_B2_Working";
        var outsideMeshes = new List<Mesh>();

        for (int i = 0; i < worldPlanes.Length; i++)
        {
            Plane localPlane = TransformPlaneToLocal(worldPlanes[i], transform);

            // B1 只處理真正穿過 Mesh 的平面；未穿過時先分類並直接傳遞。
            int side = ClassifyMeshSide(currentInside, localPlane);
            if (side == 0)
            {
                if (!MeshPlaneCutter.TryCut(
                    currentInside, localPlane,
                    out Mesh positiveMesh, out Mesh negativeMesh, out string error))
                {
                    DestroyTemporaryMeshes(outsideMeshes);
                    if (currentInside != null) Destroy(currentInside);
                    Debug.LogError($"B2 在 {planeNames[i]} 平面切割失敗：{error}", this);
                    return;
                }

                outsideMeshes.Add(negativeMesh);
                Destroy(currentInside);
                currentInside = positiveMesh;
            }
            else if (side < 0)
            {
                // 整塊都在平面負側：它已完全位於目前邊界之外，不再進入後續平面。
                outsideMeshes.Add(currentInside);
                currentInside = null;
                break;
            }
            // side > 0：整塊都在正側，完全位於目前邊界內，繼續下一個平面。
        }

        if (currentInside != null)
            CreateResult("Inside_Final", currentInside, sourceRenderer.sharedMaterials);

        for (int i = 0; i < outsideMeshes.Count; i++)
            CreateResult($"Outside_{i + 1}", outsideMeshes[i], sourceRenderer.sharedMaterials);

        if (hideOriginalAfterSuccess)
            sourceRenderer.enabled = false;

        Debug.Log(
            $"B2 四平面切割完成：Outside {outsideMeshes.Count} 個，Inside {(currentInside != null ? 1 : 0)} 個。原始物件未刪除。",
            this);
    }

    /// <summary>
    /// 回傳 1 = 全部在正側，-1 = 全部在負側，0 = 平面穿過 Mesh。
    /// </summary>
    private static int ClassifyMeshSide(Mesh mesh, Plane plane)
    {
        bool hasPositive = false;
        bool hasNegative = false;
        Vector3[] vertices = mesh.vertices;

        for (int i = 0; i < vertices.Length; i++)
        {
            float distance = plane.GetDistanceToPoint(vertices[i]);
            if (distance > 0.00001f) hasPositive = true;
            else if (distance < -0.00001f) hasNegative = true;

            if (hasPositive && hasNegative)
                return 0;
        }

        if (hasNegative && !hasPositive) return -1;
        return 1;
    }

    /// <summary>
    /// 將世界座標平面轉為 Mesh 局部座標。
    /// 法線使用 localToWorldMatrix 的轉置矩陣，才能正確處理非等比縮放。
    /// </summary>
    private static Plane TransformPlaneToLocal(Plane worldPlane, Transform target)
    {
        Vector3 worldPoint = -worldPlane.distance * worldPlane.normal;
        Vector3 localPoint = target.InverseTransformPoint(worldPoint);

        Matrix4x4 normalMatrix = target.localToWorldMatrix.transpose;
        Vector3 localNormal = normalMatrix.MultiplyVector(worldPlane.normal).normalized;

        return new Plane(localNormal, localPoint);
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

    private static void DestroyTemporaryMeshes(List<Mesh> meshes)
    {
        for (int i = 0; i < meshes.Count; i++)
        {
            if (meshes[i] != null)
                Destroy(meshes[i]);
        }
    }
}
