using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase B：接收 Phase A 產生的 Capture Camera 局部座標幾何，
/// 將 Mesh 複製到玩家 B Camera 底下呈現。
/// 不讀取照片 Mapping，也不使用預製 Geometry Package。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    [Header("Phase A 幾何來源")]
    [SerializeField] private PhotoFrustumSceneCutTest captureResults;

    private readonly List<GameObject> generatedRoots = new List<GameObject>();

    /// <summary>
    /// 將目前 Phase A 的切割結果複製到指定的 B Camera。
    /// 複製 Mesh 會建立獨立實例，避免 Phase A 清理輸出時破壞 B Camera 的呈現。
    /// </summary>
    public bool TryGenerate(Transform destinationCamera)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("B Camera 幾何複製需要在 Play Mode 執行。", this);
            return false;
        }

        if (destinationCamera == null)
        {
            Debug.LogError("PhotoSceneGenerator：沒有指定 B Camera。", this);
            return false;
        }

        if (captureResults == null)
            captureResults = FindFirstObjectByType<PhotoFrustumSceneCutTest>();

        if (captureResults == null)
        {
            Debug.LogError("PhotoSceneGenerator：找不到 PhotoFrustumSceneCutTest 幾何來源。", this);
            return false;
        }

        IReadOnlyList<GameObject> sourceResults = captureResults.GeneratedResults;
        if (sourceResults == null || sourceResults.Count == 0)
        {
            Debug.LogError("PhotoSceneGenerator：目前沒有可複製的 Capture Camera 切割結果。", this);
            return false;
        }

        // 先完整驗證來源，避免只複製一部分就留下不完整結果。
        for (int i = 0; i < sourceResults.Count; i++)
        {
            GameObject source = sourceResults[i];
            if (source == null ||
                source.GetComponent<MeshFilter>() == null ||
                source.GetComponent<MeshRenderer>() == null ||
                source.GetComponent<MeshFilter>().sharedMesh == null)
            {
                Debug.LogError($"PhotoSceneGenerator：第 {i + 1} 個來源結果缺少有效 MeshFilter／MeshRenderer。", this);
                return false;
            }
        }

        GameObject generatedRoot = new GameObject("Photo_Geometry_BCamera");
        generatedRoot.transform.SetParent(destinationCamera, false);
        generatedRoot.transform.localPosition = Vector3.zero;
        generatedRoot.transform.localRotation = Quaternion.identity;
        generatedRoot.transform.localScale = Vector3.one;

        try
        {
            for (int i = 0; i < sourceResults.Count; i++)
            {
                GameObject source = sourceResults[i];
                MeshFilter sourceFilter = source.GetComponent<MeshFilter>();
                MeshRenderer sourceRenderer = source.GetComponent<MeshRenderer>();

                GameObject copy = new GameObject(source.name + "_BCameraCopy");
                copy.layer = source.layer;
                copy.transform.SetParent(generatedRoot.transform, false);
                copy.transform.localPosition = source.transform.localPosition;
                copy.transform.localRotation = source.transform.localRotation;
                copy.transform.localScale = source.transform.localScale;

                MeshFilter copyFilter = copy.AddComponent<MeshFilter>();
                Mesh copiedMesh = Instantiate(sourceFilter.sharedMesh);
                copiedMesh.name = sourceFilter.sharedMesh.name + "_BCameraCopy";
                copyFilter.sharedMesh = copiedMesh;

                MeshRenderer copyRenderer = copy.AddComponent<MeshRenderer>();
                copyRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
                copyRenderer.shadowCastingMode = sourceRenderer.shadowCastingMode;
                copyRenderer.receiveShadows = sourceRenderer.receiveShadows;
                copyRenderer.lightProbeUsage = sourceRenderer.lightProbeUsage;
                copyRenderer.reflectionProbeUsage = sourceRenderer.reflectionProbeUsage;
                copyRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
                copyRenderer.sortingOrder = sourceRenderer.sortingOrder;
                copyRenderer.renderingLayerMask = sourceRenderer.renderingLayerMask;
            }

            generatedRoots.Add(generatedRoot);
            Debug.Log(
                $"PhotoSceneGenerator：已將 {sourceResults.Count} 個相機空間幾何複製至 B Camera「{destinationCamera.name}」。",
                this);
            return true;
        }
        catch (System.Exception exception)
        {
            DestroyGeneratedRoot(generatedRoot);
            Debug.LogError("PhotoSceneGenerator：複製 B Camera 幾何時發生例外，已清除本次半成品。", this);
            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// 清除所有 B Camera 複製結果，不影響 Capture Camera 的來源切割結果。
    /// </summary>
    [ContextMenu("Phase B / Clear B Camera Copies")]
    public void ClearGeneratedResults()
    {
        for (int i = generatedRoots.Count - 1; i >= 0; i--)
            DestroyGeneratedRoot(generatedRoots[i]);

        generatedRoots.Clear();
    }

    private void DestroyGeneratedRoot(GameObject root)
    {
        if (root == null)
            return;

        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            if (filters[i] == null || filters[i].sharedMesh == null)
                continue;

            if (Application.isPlaying)
                Destroy(filters[i].sharedMesh);
            else
                DestroyImmediate(filters[i].sharedMesh);
        }

        if (Application.isPlaying)
            Destroy(root);
        else
            DestroyImmediate(root);
    }
}
