using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 將 #13 在 Capture Camera 座標系產生的 Inside 切割結果，
/// 複製到玩家 B Camera 底下。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    private readonly HashSet<int> generatedPhotoIds = new HashSet<int>();
    private readonly List<GameObject> generatedRoots = new List<GameObject>();
    private readonly List<Mesh> generatedMeshes = new List<Mesh>();

    /// <summary>
    /// 將 #13 的 Inside 結果複製到 B Camera。
    /// 副本保留來源相對於 Capture Camera 的 Local Transform。
    /// </summary>
    public bool TryGenerateCutResults(
        IReadOnlyList<GameObject> sourceResults,
        Transform targetCamera,
        Transform sourcePhoto)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("複製切割結果只能在 Play Mode 執行。", this);
            return false;
        }

        if (targetCamera == null || sourcePhoto == null)
        {
            Debug.LogError("PhotoSceneGenerator：B Camera 或來源照片不存在。", this);
            return false;
        }

        int photoId = sourcePhoto.GetInstanceID();
        if (generatedPhotoIds.Contains(photoId))
        {
            Debug.LogWarning("PhotoSceneGenerator：這張照片已經複製過切割結果。", sourcePhoto);
            return false;
        }

        if (sourceResults == null || sourceResults.Count == 0)
        {
            Debug.LogError("PhotoSceneGenerator：#13 尚未提供 Inside 切割結果。", this);
            return false;
        }

        int validCount = 0;
        for (int i = 0; i < sourceResults.Count; i++)
        {
            GameObject source = sourceResults[i];
            if (source == null)
                continue;

            MeshFilter filter = source.GetComponent<MeshFilter>();
            MeshRenderer renderer = source.GetComponent<MeshRenderer>();
            if (filter != null && filter.sharedMesh != null && renderer != null)
                validCount++;
        }

        if (validCount == 0)
        {
            Debug.LogError("PhotoSceneGenerator：Inside 結果沒有有效的 MeshFilter / MeshRenderer。", this);
            return false;
        }

        GameObject newRoot = new GameObject("Generated Cut Results - B Camera");
        newRoot.transform.SetParent(targetCamera, false);
        newRoot.transform.localPosition = Vector3.zero;
        newRoot.transform.localRotation = Quaternion.identity;
        newRoot.transform.localScale = Vector3.one;

        List<Mesh> copiedMeshes = new List<Mesh>();

        try
        {
            int copiedCount = 0;

            for (int i = 0; i < sourceResults.Count; i++)
            {
                GameObject source = sourceResults[i];
                if (source == null)
                    continue;

                MeshFilter sourceFilter = source.GetComponent<MeshFilter>();
                MeshRenderer sourceRenderer = source.GetComponent<MeshRenderer>();

                if (sourceFilter == null || sourceFilter.sharedMesh == null || sourceRenderer == null)
                    continue;

                // false：保留來源相對於 Capture Camera 的 Local Transform。
                GameObject clone = Instantiate(source, newRoot.transform, false);
                clone.name = source.name + "_B_Camera";

                // 複製 Mesh 本體，避免清除 #13 來源時影響 B Camera 副本。
                Mesh copiedMesh = Instantiate(sourceFilter.sharedMesh);
                copiedMesh.name = sourceFilter.sharedMesh.name + "_B_CameraCopy";
                clone.GetComponent<MeshFilter>().sharedMesh = copiedMesh;
                copiedMeshes.Add(copiedMesh);

                copiedCount++;
            }

            if (copiedCount == 0)
            {
                Debug.LogError("PhotoSceneGenerator：沒有成功複製任何切割結果。", this);
                Destroy(newRoot);
                for (int i = 0; i < copiedMeshes.Count; i++)
                    Destroy(copiedMeshes[i]);
                return false;
            }

            generatedRoots.Add(newRoot);
            generatedMeshes.AddRange(copiedMeshes);
            generatedPhotoIds.Add(photoId);

            Debug.Log(
                $"PhotoSceneGenerator：已將 {copiedCount} 個 Inside 結果複製到 B Camera「{targetCamera.name}」底下。",
                this
            );
            return true;
        }
        catch (System.Exception exception)
        {
            Destroy(newRoot);
            for (int i = 0; i < copiedMeshes.Count; i++)
            {
                if (copiedMeshes[i] != null)
                    Destroy(copiedMeshes[i]);
            }

            Debug.LogException(exception, this);
            return false;
        }
    }

    [ContextMenu("Clear Generated Cut Results")]
    public void ClearGeneratedScenes()
    {
        for (int i = generatedRoots.Count - 1; i >= 0; i--)
        {
            if (generatedRoots[i] != null)
                Destroy(generatedRoots[i]);
        }
        generatedRoots.Clear();

        for (int i = generatedMeshes.Count - 1; i >= 0; i--)
        {
            if (generatedMeshes[i] != null)
                Destroy(generatedMeshes[i]);
        }
        generatedMeshes.Clear();

        generatedPhotoIds.Clear();
        Debug.Log("PhotoSceneGenerator：已清除生成結果。", this);
    }
}
