using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Editor-only POC：將不可讀取的模型 Mesh 複製成 Runtime 可讀取的獨立 Mesh Asset。
/// 目前只複製本專案切割核心會使用的資料：Vertices、Normals、UV0、SubMesh indices。
/// </summary>
public sealed class UnreadableMeshAssetExporter : EditorWindow
{
    private Mesh sourceMesh;

    [MenuItem("Tools/Finding Memories/Export Readable Cutting Mesh")]
    private static void OpenWindow()
    {
        GetWindow<UnreadableMeshAssetExporter>("Readable Mesh Exporter");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "選取 Project 視窗中的 Mesh 資產（可直接選 FBX 內的 Mesh 子資產），" +
            "工具會使用 Editor 專用 API 讀取資料，另存成獨立 .asset。\n" +
            "不會修改原始模型或 Import Settings。",
            MessageType.Info);

        sourceMesh = (Mesh)EditorGUILayout.ObjectField(
            "來源 Mesh",
            sourceMesh,
            typeof(Mesh),
            false);

        using (new EditorGUI.DisabledScope(sourceMesh == null))
        {
            if (GUILayout.Button("產生可讀取 Mesh Asset"))
                ExportSelectedMesh();
        }
    }

    private void ExportSelectedMesh()
    {
        if (sourceMesh == null)
            return;

        string defaultName = sourceMesh.name + "_ReadableForCutting";
        string assetPath = EditorUtility.SaveFilePanelInProject(
            "儲存切割專用 Mesh",
            defaultName,
            "asset",
            "選擇新 Mesh Asset 的儲存位置。");

        if (string.IsNullOrEmpty(assetPath))
            return;

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath) != null)
        {
            EditorUtility.DisplayDialog(
                "無法輸出",
                "指定位置已經存在資產。請選擇新的檔名，避免覆蓋既有資料。",
                "確定");
            return;
        }

        Mesh exportedMesh = null;

        try
        {
            exportedMesh = CreateReadableCopy(sourceMesh);

            if (exportedMesh == null || !exportedMesh.isReadable)
                throw new InvalidOperationException("輸出 Mesh 未通過 isReadable 驗證。");

            AssetDatabase.CreateAsset(exportedMesh, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (savedMesh == null || !savedMesh.isReadable)
                throw new InvalidOperationException("Asset 建立後重新載入失敗，或重新載入後不可讀取。");

            Selection.activeObject = savedMesh;
            EditorGUIUtility.PingObject(savedMesh);

            Debug.Log(
                $"[Readable Mesh Export] 完成\n" +
                $"Source: {sourceMesh.name}, IsReadable={sourceMesh.isReadable}\n" +
                $"Output: {savedMesh.name}, IsReadable={savedMesh.isReadable}\n" +
                $"Vertices: {savedMesh.vertexCount}, SubMeshes: {savedMesh.subMeshCount}\n" +
                $"Asset: {assetPath}",
                savedMesh);

            EditorUtility.DisplayDialog(
                "輸出完成",
                $"已建立獨立 Mesh Asset。\n\n" +
                $"來源 IsReadable：{sourceMesh.isReadable}\n" +
                $"輸出 IsReadable：{savedMesh.isReadable}\n" +
                $"頂點數：{savedMesh.vertexCount}\n" +
                $"SubMesh：{savedMesh.subMeshCount}",
                "確定");
        }
        catch (Exception exception)
        {
            if (exportedMesh != null && AssetDatabase.GetAssetPath(exportedMesh) == string.Empty)
                DestroyImmediate(exportedMesh);

            Debug.LogException(exception);
            EditorUtility.DisplayDialog(
                "輸出失敗",
                exception.Message,
                "確定");
        }
    }

    private static Mesh CreateReadableCopy(Mesh source)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));

        Mesh output = new Mesh
        {
            name = source.name + "_ReadableForCutting",
            indexFormat = source.indexFormat,
            bounds = source.bounds
        };

        try
        {
            // MeshUtility 是 UnityEditor API，可在 Editor 讀取 isReadable=false 的 Mesh。
            using (Mesh.MeshDataArray dataArray = MeshUtility.AcquireReadOnlyMeshData(source))
            {
                Mesh.MeshData data = dataArray[0];

                if (data.vertexCount <= 0)
                    throw new InvalidOperationException("來源 Mesh 沒有頂點資料。");

                if (!data.HasVertexAttribute(VertexAttribute.Position))
                    throw new InvalidOperationException("來源 Mesh 缺少 Position 頂點資料。");

                if (!data.HasVertexAttribute(VertexAttribute.Normal))
                    throw new InvalidOperationException(
                        "來源 Mesh 缺少 Normals。現有 MeshPlaneCutter 需要完整法線，不能用自動補值掩蓋來源資料問題。");

                // 讀取頂點位置。
                var nativeVertices = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                data.GetVertices(nativeVertices);
                Vector3[] vertices = nativeVertices.ToArray();
                nativeVertices.Dispose();

                // 讀取法線。
                var nativeNormals = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                data.GetNormals(nativeNormals);
                Vector3[] normals = nativeNormals.ToArray();
                nativeNormals.Dispose();

                output.SetVertices(vertices);
                output.SetNormals(normals);

                // 現有切割核心使用 UV0；來源沒有 UV0 時，沿用切割器的零 UV 行為。
                if (data.HasVertexAttribute(VertexAttribute.TexCoord0))
                {
                    var nativeUV0 = new NativeArray<Vector2>(data.vertexCount, Allocator.Temp);
                    data.GetUVs(0, nativeUV0);
                    Vector2[] uv0 = nativeUV0.ToArray();
                    nativeUV0.Dispose();
                    output.SetUVs(0, new List<Vector2>(uv0));
                }

                output.subMeshCount = data.subMeshCount;

                for (int subMesh = 0; subMesh < data.subMeshCount; subMesh++)
                {
                    SubMeshDescriptor descriptor = data.GetSubMesh(subMesh);

                    // 現有 MeshPlaneCutter 使用 GetTriangles；非三角形拓樸不能直接交給它。
                    if (descriptor.topology != MeshTopology.Triangles)
                    {
                        throw new InvalidOperationException(
                            $"SubMesh {subMesh} 的拓樸為 {descriptor.topology}，" +
                            "目前切割核心只支援 Triangles。");
                    }

                    // MeshData 沒有 GetIndexCount；索引數量由 SubMeshDescriptor.indexCount 提供。
                    int indexCount = descriptor.indexCount;
                    int[] indices = new int[indexCount];

                    // 讀取索引時使用與來源 IndexFormat 相同的元素型別。
                    // applyBaseVertex=true，轉成 int 後即可直接寫入新 Mesh。
                    if (source.indexFormat == IndexFormat.UInt16)
                    {
                        var nativeIndices = new NativeArray<ushort>(indexCount, Allocator.Temp);
                        data.GetIndices(nativeIndices, subMesh, true);

                        for (int i = 0; i < indexCount; i++)
                            indices[i] = nativeIndices[i];

                        nativeIndices.Dispose();
                    }
                    else
                    {
                        // Unity 2022.3 的 MeshData.GetIndices 使用 NativeArray<int>，不接受 uint。
                        var nativeIndices = new NativeArray<int>(indexCount, Allocator.Temp);
                        data.GetIndices(nativeIndices, subMesh, true);

                        for (int i = 0; i < indexCount; i++)
                            indices[i] = nativeIndices[i];

                        nativeIndices.Dispose();
                    }

                    output.SetIndices(
                        indices,
                        MeshTopology.Triangles,
                        subMesh,
                        false);
                }
            }

            output.bounds = source.bounds;
            output.UploadMeshData(false);

            if (!output.isReadable)
                throw new InvalidOperationException("新 Mesh 建立後仍不可讀取。");

            if (output.vertexCount != source.vertexCount ||
                output.subMeshCount != source.subMeshCount)
            {
                throw new InvalidOperationException(
                    "輸出 Mesh 的頂點數或 SubMesh 數量與來源不一致。");
            }

            return output;
        }
        catch
        {
            DestroyImmediate(output);
            throw;
        }
    }
}
