using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 將封閉 Mesh 依「物件局部座標」中的單一平面分成正、負兩側。
/// 目前 B1 原型限定：封閉、凸 Mesh；每個切面截線需形成單一凸多邊形。
/// </summary>
public static class MeshPlaneCutter
{
    private const float Epsilon = 0.00001f;

    private sealed class VertexData
    {
        public Vector3 position;
        public Vector3 normal;
        public Vector2 uv;

        public VertexData(Vector3 p, Vector3 n, Vector2 t)
        {
            position = p;
            normal = n;
            uv = t;
        }

        public static VertexData Lerp(VertexData a, VertexData b, float t)
        {
            return new VertexData(
                Vector3.Lerp(a.position, b.position, t),
                Vector3.Lerp(a.normal, b.normal, t).normalized,
                Vector2.Lerp(a.uv, b.uv, t));
        }
    }

    public static bool TryCut(
        Mesh source,
        Plane localPlane,
        out Mesh positiveMesh,
        out Mesh negativeMesh,
        out string error)
    {
        positiveMesh = null;
        negativeMesh = null;
        error = null;

        if (source == null || source.vertexCount == 0)
        {
            error = "來源 Mesh 為空。";
            return false;
        }

        Vector3[] vertices = source.vertices;
        Vector3[] normals = source.normals;
        Vector2[] uvs = source.uv;

        if (normals == null || normals.Length != vertices.Length)
        {
            error = "來源 Mesh 缺少完整法線資料；請先在匯入設定或 Mesh 上產生 Normals。";
            return false;
        }

        if (uvs == null || uvs.Length != vertices.Length)
        {
            uvs = new Vector2[vertices.Length];
        }

        // * 切割平面必須真正穿過 Mesh 體積：至少有頂點位於平面兩側。
        // 僅貼住表面或完全位於物件外部時，不應建立任何輸出 Mesh。
        if (localPlane.normal.sqrMagnitude < Epsilon * Epsilon)
        {
            error = "切割平面法線無效。";
            return false;
        }

        bool hasPositiveSide = false;
        bool hasNegativeSide = false;

        for (int i = 0; i < vertices.Length; i++)
        {
            float distance = localPlane.GetDistanceToPoint(vertices[i]);

            if (distance > Epsilon)
                hasPositiveSide = true;
            else if (distance < -Epsilon)
                hasNegativeSide = true;

            if (hasPositiveSide && hasNegativeSide)
                break;
        }

        if (!hasPositiveSide || !hasNegativeSide)
        {
            error = "切割平面未同時穿過 Mesh 的正、負兩側；平面可能只接觸表面或位於物件外部。";
            return false;
        }

        var positive = new MeshBuilder(source.subMeshCount + 1);
        var negative = new MeshBuilder(source.subMeshCount + 1);
        var cutSegments = new List<Vector3>();

        for (int sub = 0; sub < source.subMeshCount; sub++)
        {
            int[] indices = source.GetTriangles(sub);
            for (int i = 0; i < indices.Length; i += 3)
            {
                VertexData a = GetVertex(indices[i], vertices, normals, uvs);
                VertexData b = GetVertex(indices[i + 1], vertices, normals, uvs);
                VertexData c = GetVertex(indices[i + 2], vertices, normals, uvs);

                ClipTriangle(a, b, c, localPlane, sub, true, positive, cutSegments);
                ClipTriangle(a, b, c, localPlane, sub, false, negative, null);
            }
        }

        List<Vector3> loop = BuildIntersectionLoop(cutSegments, localPlane.normal);
        if (loop.Count < 3)
        {
            error = "切割平面沒有形成有效的封閉截面。請確認平面確實穿過封閉 Mesh。";
            return false;
        }

        // 正側區域的封口朝向負法線；負側區域的封口朝向正法線。
        AddCap(loop, -localPlane.normal, positive, source.subMeshCount);
        AddCap(loop, localPlane.normal, negative, source.subMeshCount);

        positiveMesh = positive.Build(source.name + "_Positive");
        negativeMesh = negative.Build(source.name + "_Negative");

        if (positiveMesh.vertexCount == 0 || negativeMesh.vertexCount == 0)
        {
            UnityEngine.Object.Destroy(positiveMesh);
            UnityEngine.Object.Destroy(negativeMesh);
            positiveMesh = null;
            negativeMesh = null;
            error = "切割後其中一側沒有有效三角形。";
            return false;
        }

        return true;
    }

    private static VertexData GetVertex(int index, Vector3[] v, Vector3[] n, Vector2[] uv)
    {
        return new VertexData(v[index], n[index], uv[index]);
    }

    private static void ClipTriangle(
        VertexData a, VertexData b, VertexData c,
        Plane plane, int submesh, bool keepPositive,
        MeshBuilder output, List<Vector3> intersections)
    {
        var input = new List<VertexData> { a, b, c };
        var polygon = new List<VertexData>();

        for (int i = 0; i < input.Count; i++)
        {
            VertexData current = input[i];
            VertexData next = input[(i + 1) % input.Count];
            float dc = plane.GetDistanceToPoint(current.position);
            float dn = plane.GetDistanceToPoint(next.position);
            bool currentInside = keepPositive ? dc >= -Epsilon : dc <= Epsilon;
            bool nextInside = keepPositive ? dn >= -Epsilon : dn <= Epsilon;

            if (currentInside)
                polygon.Add(current);

            if (currentInside != nextInside)
            {
                float t = dc / (dc - dn);
                VertexData intersection = VertexData.Lerp(current, next, Mathf.Clamp01(t));
                polygon.Add(intersection);

                if (intersections != null)
                    AddUniquePoint(intersections, intersection.position);
            }
            else if (Mathf.Abs(dc) <= Epsilon && intersections != null)
            {
                AddUniquePoint(intersections, current.position);
            }
        }

        if (polygon.Count >= 3)
            output.AddPolygon(polygon, submesh);
    }

    private static void AddUniquePoint(List<Vector3> points, Vector3 point)
    {
        for (int i = 0; i < points.Count; i++)
        {
            if ((points[i] - point).sqrMagnitude <= Epsilon * Epsilon)
                return;
        }
        points.Add(point);
    }

    private static List<Vector3> BuildIntersectionLoop(List<Vector3> points, Vector3 planeNormal)
    {
        // 將同一個截面點整理成一個環；B1 先支援單一凸截面。
        if (points.Count < 3)
            return new List<Vector3>();

        Vector3 center = Vector3.zero;
        foreach (Vector3 p in points) center += p;
        center /= points.Count;

        Vector3 normal = planeNormal.normalized;
        if (normal.sqrMagnitude < Epsilon * Epsilon)
            return new List<Vector3>();

        Vector3 axisX = (points[0] - center).normalized;
        Vector3 axisY = Vector3.Cross(normal, axisX).normalized;

        points.Sort((p1, p2) =>
        {
            Vector3 d1 = p1 - center;
            Vector3 d2 = p2 - center;
            float angle1 = Mathf.Atan2(Vector3.Dot(d1, axisY), Vector3.Dot(d1, axisX));
            float angle2 = Mathf.Atan2(Vector3.Dot(d2, axisY), Vector3.Dot(d2, axisX));
            return angle1.CompareTo(angle2);
        });

        // * 排序後檢查截面面積，避免三個以上共線點被誤認為有效封口。
        float twiceArea = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 current = points[i] - center;
            Vector3 next = points[(i + 1) % points.Count] - center;
            twiceArea += Vector3.Dot(Vector3.Cross(current, next), normal);
        }

        if (Mathf.Abs(twiceArea) <= Epsilon * Epsilon)
            return new List<Vector3>();

        return points;
    }

    private static void AddCap(List<Vector3> loop, Vector3 normal, MeshBuilder output, int submesh)
    {
        Vector3 center = Vector3.zero;
        foreach (Vector3 p in loop) center += p;
        center /= loop.Count;

        Vector3 axisX = (loop[0] - center).normalized;
        Vector3 axisY = Vector3.Cross(normal, axisX).normalized;

        for (int i = 0; i < loop.Count; i++)
        {
            Vector3 p0 = loop[i];
            Vector3 p1 = loop[(i + 1) % loop.Count];

            // 確保封口三角形繞序與指定法線方向一致。
            if (Vector3.Dot(Vector3.Cross(p0 - center, p1 - center), normal) < 0f)
            {
                Vector3 temp = p0;
                p0 = p1;
                p1 = temp;
            }

            // * 略過零面積封口三角形，避免共線截面點產生破損幾何。
            if (Vector3.Cross(p0 - center, p1 - center).sqrMagnitude <= Epsilon * Epsilon)
                continue;

            Vector2 uv0 = new Vector2(
                0.5f + Vector3.Dot(p0 - center, axisX),
                0.5f + Vector3.Dot(p0 - center, axisY));
            Vector2 uv1 = new Vector2(
                0.5f + Vector3.Dot(p1 - center, axisX),
                0.5f + Vector3.Dot(p1 - center, axisY));

            output.AddTriangle(
                new VertexData(center, normal, new Vector2(0.5f, 0.5f)),
                new VertexData(p0, normal, uv0),
                new VertexData(p1, normal, uv1),
                submesh);
        }
    }

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int>[] triangles;

        public MeshBuilder(int submeshCount)
        {
            triangles = new List<int>[submeshCount];
            for (int i = 0; i < submeshCount; i++)
                triangles[i] = new List<int>();
        }

        public void AddPolygon(List<VertexData> polygon, int submesh)
        {
            for (int i = 1; i < polygon.Count - 1; i++)
                AddTriangle(polygon[0], polygon[i], polygon[i + 1], submesh);
        }

        public void AddTriangle(VertexData a, VertexData b, VertexData c, int submesh)
        {
            int start = vertices.Count;
            AddVertex(a);
            AddVertex(b);
            AddVertex(c);
            triangles[submesh].Add(start);
            triangles[submesh].Add(start + 1);
            triangles[submesh].Add(start + 2);
        }

        private void AddVertex(VertexData v)
        {
            vertices.Add(v.position);
            normals.Add(v.normal);
            uvs.Add(v.uv);
        }

        public Mesh Build(string meshName)
        {
            Mesh mesh = new Mesh { name = meshName };
            if (vertices.Count > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++)
                mesh.SetTriangles(triangles[i], i);

            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
