using UnityEngine;

/// <summary>
/// B1 測試器：以物件局部座標的平面切割本物件 Mesh，並生成正、負兩側結果。
/// 建議只在獨立測試場景與封閉 Cube 上使用。
/// </summary>
[DisallowMultipleComponent]
public class MeshPlaneCutTest : MonoBehaviour
{
    [Header("切割平面（物件局部座標）")]
    [SerializeField] private Vector3 localPlanePoint = Vector3.zero;
    [SerializeField] private Vector3 localPlaneNormal = Vector3.right;

    [Header("封口材質（未指定時使用原物件第一個材質）")]
    [SerializeField] private Material capMaterial;

    [ContextMenu("B1 / Cut Mesh By Plane")]
    public void CutMeshByPlane()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("請在 Play Mode 執行 B1 切割測試。", this);
            return;
        }

        MeshFilter sourceFilter = GetComponent<MeshFilter>();
        MeshRenderer sourceRenderer = GetComponent<MeshRenderer>();

        if (sourceFilter == null || sourceRenderer == null || sourceFilter.sharedMesh == null)
        {
            Debug.LogError("測試物件需要 MeshFilter、MeshRenderer 與有效 Mesh。", this);
            return;
        }

        Plane plane = new Plane(localPlaneNormal.normalized, localPlanePoint);
        if (!MeshPlaneCutter.TryCut(
            sourceFilter.sharedMesh, plane,
            out Mesh positive, out Mesh negative, out string error))
        {
            Debug.LogError("B1 Mesh Cutting 失敗：" + error, this);
            return;
        }

        Material[] sourceMaterials = sourceRenderer.sharedMaterials;
        Material cap = capMaterial != null
            ? capMaterial
            : (sourceMaterials.Length > 0 ? sourceMaterials[0] : null);

        Material[] outputMaterials = new Material[positive.subMeshCount];
        for (int i = 0; i < sourceFilter.sharedMesh.subMeshCount; i++)
            outputMaterials[i] = i < sourceMaterials.Length ? sourceMaterials[i] : cap;
        outputMaterials[outputMaterials.Length - 1] = cap;

        CreateResult("Cut_Positive", positive, outputMaterials);
        CreateResult("Cut_Negative", negative, outputMaterials);

        Debug.Log("B1 Mesh Cutting 完成：已生成 Positive 與 Negative 兩個切割結果。", this);
    }

    private void CreateResult(string objectName, Mesh mesh, Material[] materials)
    {
        GameObject result = new GameObject(name + "_" + objectName);
        result.transform.SetPositionAndRotation(transform.position, transform.rotation);
        result.transform.localScale = transform.localScale;

        MeshFilter filter = result.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = result.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = GetComponent<MeshRenderer>().shadowCastingMode;
        renderer.receiveShadows = GetComponent<MeshRenderer>().receiveShadows;
    }
}
