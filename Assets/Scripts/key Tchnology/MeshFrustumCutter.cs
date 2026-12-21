using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 指定四平面或六平面切割後要保留的區域。
/// Plane 正側定義為 Inside，負側定義為 Outside。
/// </summary>
public enum MeshCutRetainSide
{
    Inside,
    Outside,
    Both
}

/// <summary>
/// 視錐切割結果。呼叫端負責使用完畢後 Destroy 回傳的 Mesh。
/// </summary>
public sealed class MeshFrustumCutResult
{
    public Mesh InsideMesh { get; internal set; }
    public List<Mesh> OutsideMeshes { get; } = new List<Mesh>();
}

/// <summary>
/// 共用四／六平面 Runtime Mesh Cutting 核心。
/// 輸入平面為世界座標；核心會依來源 Transform 轉成 Mesh 局部座標。
/// 不建立或修改任何場景 GameObject。
/// </summary>
public static class MeshFrustumCutter
{
    private const float Epsilon = 0.00001f;
    private static readonly string[] PlaneNames = { "Left", "Right", "Top", "Bottom", "Near", "Far" };

    /// <summary>
    /// 依 Left、Right、Top、Bottom（可選 Near、Far）順序切割來源 Mesh。
    /// 成功但沒有指定保留側的幾何時，對應輸出為 null／空 List。
    /// </summary>
    public static bool TryCut(
        Mesh source,
        Transform meshTransform,
        Plane[] worldPlanes,
        MeshCutRetainSide retainSide,
        out MeshFrustumCutResult result,
        out string error)
    {
        result = null;
        error = null;

        // * 先檢查 null，避免在 source 為空時讀取 isReadable 或 name。
        if (source == null || source.vertexCount == 0)
        {
            error = "來源 Mesh 為空。";
            return false;
        }

        if (meshTransform == null)
        {
            error = "來源 Mesh Transform 為空。";
            return false;
        }

        if (worldPlanes == null || (worldPlanes.Length != 4 && worldPlanes.Length != 6))
        {
            error = "必須提供四個側面平面，或依序提供 Left、Right、Top、Bottom、Near、Far 六個世界座標平面。";
            return false;
        }

        if (retainSide != MeshCutRetainSide.Inside &&
            retainSide != MeshCutRetainSide.Outside &&
            retainSide != MeshCutRetainSide.Both)
        {
            error = "保留側設定無效。";
            return false;
        }

        for (int i = 0; i < worldPlanes.Length; i++)
        {
            if (worldPlanes[i].normal.sqrMagnitude < 0.9f)
            {
                error = PlaneNames[i] + " 平面尚未建立或法線無效。";
                return false;
            }
        }

        // * 參考 TNTC 使用 MeshFilter.mesh 取得獨立 Mesh 的做法。
        // 這裡明確複製來源，避免切割流程直接修改共用來源 Mesh。
        Mesh workingMesh = Object.Instantiate(source);
        if (workingMesh == null)
        {
            error = $"Mesh {source.name} 無法建立工作副本。";
            return false;
        }

        // * 不預先假設複製後一定可讀取；以 Runtime 實際狀態為準。
        // Instantiate 若保留來源的不可讀取狀態，就必須在讀取 vertices 前停止。
        if (!workingMesh.isReadable)
        {
            error =
                $"Mesh {source.name} 不可讀取；" +
                $"來源 IsReadable={source.isReadable}，" +
                $"工作副本 IsReadable={workingMesh.isReadable}。" +
                "建立獨立副本沒有取得 CPU Mesh 資料，請使用可讀取的切割來源 Mesh。";
            DestroyMesh(workingMesh);
            return false;
        }

        workingMesh.name = source.name + "_FrustumCut_Working";
        var outsideMeshes = new List<Mesh>();

        for (int i = 0; i < worldPlanes.Length; i++)
        {
            Plane localPlane = TransformPlaneToLocal(worldPlanes[i], meshTransform);
            int side = ClassifyMeshSide(workingMesh, localPlane);

            if (side == 0)
            {
                if (!MeshPlaneCutter.TryCut(
                    workingMesh, localPlane,
                    out Mesh positiveMesh, out Mesh negativeMesh, out error))
                {
                    DestroyMesh(workingMesh);
                    DestroyMeshes(outsideMeshes);
                    error = PlaneNames[i] + " 平面切割失敗：" + error;
                    return false;
                }

                if (retainSide != MeshCutRetainSide.Inside)
                    outsideMeshes.Add(negativeMesh);
                else
                    DestroyMesh(negativeMesh);

                DestroyMesh(workingMesh);
                workingMesh = positiveMesh;
            }
            else if (side < 0)
            {
                // 整塊 Mesh 已位於目前平面的 Outside 側，不必再套用後續平面。
                if (retainSide != MeshCutRetainSide.Inside)
                    outsideMeshes.Add(workingMesh);
                else
                    DestroyMesh(workingMesh);

                workingMesh = null;
                break;
            }
            // side > 0：整塊仍在目前平面的 Inside 側，繼續下一個平面。
        }

        result = new MeshFrustumCutResult();

        if (workingMesh != null)
        {
            if (retainSide != MeshCutRetainSide.Outside)
                result.InsideMesh = workingMesh;
            else
                DestroyMesh(workingMesh);
        }

        if (retainSide != MeshCutRetainSide.Inside)
            result.OutsideMeshes.AddRange(outsideMeshes);
        else
            DestroyMeshes(outsideMeshes);

        return true;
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
            if (distance > Epsilon) hasPositive = true;
            else if (distance < -Epsilon) hasNegative = true;

            if (hasPositive && hasNegative)
                return 0;
        }

        if (hasNegative && !hasPositive) return -1;
        return 1;
    }

    /// <summary>
    /// 將世界座標平面轉為 Mesh 局部座標。
    /// 法線使用 localToWorldMatrix 的轉置矩陣，以支援非等比縮放。
    /// </summary>
    private static Plane TransformPlaneToLocal(Plane worldPlane, Transform target)
    {
        Vector3 worldPoint = -worldPlane.distance * worldPlane.normal;
        Vector3 localPoint = target.InverseTransformPoint(worldPoint);

        Matrix4x4 normalMatrix = target.localToWorldMatrix.transpose;
        Vector3 localNormal = normalMatrix.MultiplyVector(worldPlane.normal).normalized;

        return new Plane(localNormal, localPoint);
    }

    private static void DestroyMesh(Mesh mesh)
    {
        if (mesh != null)
            Object.Destroy(mesh);
    }

    private static void DestroyMeshes(List<Mesh> meshes)
    {
        for (int i = 0; i < meshes.Count; i++)
            DestroyMesh(meshes[i]);
    }
}
