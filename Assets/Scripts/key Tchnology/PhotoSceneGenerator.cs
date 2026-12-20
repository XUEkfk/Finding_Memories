using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 將 #13 在 Capture Camera 座標系產生的 Inside 切割結果，
/// 複製到玩家 B Camera 當下瞄準的位置，生成後獨立留在世界座標。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    // 只記錄執行期間各張照片生成的 Root 與 Mesh 資源，不建立序列化資料容器。
    private readonly Dictionary<int, GameObject> generatedRootsByPhotoId =
        new Dictionary<int, GameObject>();
    private readonly Dictionary<int, List<Mesh>> generatedMeshesByPhotoId =
        new Dictionary<int, List<Mesh>>();

    /// <summary>
    /// 將 #13 的 Inside 結果複製到 B Camera 當下的位置。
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
        if (generatedRootsByPhotoId.ContainsKey(photoId))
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

        GameObject newRoot = new GameObject("Generated Cut Results - World");
        newRoot.transform.SetParent(targetCamera, false);
        newRoot.transform.localPosition = Vector3.zero;
        newRoot.transform.localRotation = Quaternion.identity;
        newRoot.transform.localScale = Vector3.one;

        // * WorldCopy 必須先在 inactive Root 下完成 Mesh / Collider / Rigidbody 配置，
        // * 避免 Instantiate 時先將不相容的 Concave Collider 註冊進物理系統。
        newRoot.SetActive(false);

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
                clone.name = source.name + "_WorldCopy";

                // * #15 副本接收來源物件真正的原始狀態，而不是讀取 #13 暫存物件目前的凍結狀態。
                // * 原本 Dynamic 的副本在此恢復 Dynamic；原本 Kinematic 的副本維持 Kinematic。
                IPhysicsStateControl sourceState = source.GetComponent<PhysicsStateController>();
                IPhysicsStateControl cloneState = clone.GetComponent<PhysicsStateController>();
                if (sourceState != null && cloneState != null)
                    cloneState.InitializeAsCopy(sourceState.OriginalIsKinematic, false);

                // 複製 Mesh 本體，避免清除 #13 來源時影響生成副本。
                Mesh copiedMesh = Instantiate(sourceFilter.sharedMesh);
                copiedMesh.name = sourceFilter.sharedMesh.name + "_WorldCopy";
                clone.GetComponent<MeshFilter>().sharedMesh = copiedMesh;

                // * 讓根物件 MeshCollider 使用獨立複製的 Mesh，避免 #13 清除來源 Mesh 後失效。
                // * 只有實際附屬於 Dynamic Rigidbody 的 MeshCollider 才使用 Convex。
                // * 固定物件保留非凸面碰撞；不新增 Rigidbody，也不修改視覺 Mesh。
                MeshCollider[] meshColliders = clone.GetComponentsInChildren<MeshCollider>(true);
                for (int colliderIndex = 0; colliderIndex < meshColliders.Length; colliderIndex++)
                {
                    MeshCollider meshCollider = meshColliders[colliderIndex];

                    Rigidbody attachedBody = meshCollider.attachedRigidbody;
                    IPhysicsStateControl bodyState = attachedBody != null
                        ? attachedBody.GetComponent<PhysicsStateController>()
                        : null;
                    bool hasDynamicBody = attachedBody != null &&
                        (bodyState != null ? !bodyState.OriginalIsKinematic : !attachedBody.isKinematic);

                    // * 先設定 Convex，再指派 Mesh；固定物件維持非凸面碰撞。
                    if (hasDynamicBody)
                        meshCollider.convex = true;

                    if (meshCollider.gameObject == clone)
                    {
                        meshCollider.sharedMesh = null;
                        meshCollider.sharedMesh = copiedMesh;
                    }
                }

                copiedMeshes.Add(copiedMesh);

                copiedCount++;
            }

            if (copiedCount == 0)
            {
                    Debug.LogError("PhotoSceneGenerator：沒有成功複製任何切割結果。", this);
                    Destroy(newRoot);
                DestroyCopiedMeshes(copiedMeshes);
                return false;
            }

            // * 保留目前相機座標轉換後的世界位置與旋轉，再解除 B Camera 父子關係。
            // * 後續鏡頭移動或旋轉，不會再帶動已生成的物件。
            newRoot.transform.SetParent(null, true);

            // * 所有 WorldCopy 都完成碰撞器配置後，才啟用整個生成階層。
            newRoot.SetActive(true);

            generatedRootsByPhotoId.Add(photoId, newRoot);
            generatedMeshesByPhotoId.Add(photoId, copiedMeshes);

            Debug.Log(
                $"PhotoSceneGenerator：已將 {copiedCount} 個 Inside 結果生成於 B Camera「{targetCamera.name}」當下的位置，並解除相機父子關係。",
                this
            );
            return true;
        }
        catch (System.Exception exception)
        {
            Destroy(newRoot);
            DestroyCopiedMeshes(copiedMeshes);
            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// 移除指定照片生成的結果，保留其他照片。
    /// 必須在來源照片尚未 Destroy 時呼叫。
    /// </summary>
    public bool RemoveGeneratedScene(Transform sourcePhoto)
    {
        if (sourcePhoto == null)
            return false;

        int photoId = sourcePhoto.GetInstanceID();
        if (!generatedRootsByPhotoId.TryGetValue(photoId, out GameObject root))
            return false;

        if (root != null)
            Destroy(root);

        if (generatedMeshesByPhotoId.TryGetValue(photoId, out List<Mesh> meshes))
            DestroyCopiedMeshes(meshes);

        generatedRootsByPhotoId.Remove(photoId);
        generatedMeshesByPhotoId.Remove(photoId);
        return true;
    }

    private void DestroyCopiedMeshes(List<Mesh> meshes)
    {
        for (int i = meshes.Count - 1; i >= 0; i--)
        {
            if (meshes[i] != null)
                Destroy(meshes[i]);
        }

        meshes.Clear();
    }

    [ContextMenu("Clear Generated Cut Results")]
    public void ClearGeneratedScenes()
    {
        foreach (GameObject root in generatedRootsByPhotoId.Values)
        {
            if (root != null)
                Destroy(root);
        }

        foreach (List<Mesh> meshes in generatedMeshesByPhotoId.Values)
            DestroyCopiedMeshes(meshes);

        generatedRootsByPhotoId.Clear();
        generatedMeshesByPhotoId.Clear();
        Debug.Log("PhotoSceneGenerator：已清除所有照片的生成結果。", this);
    }

    private void OnDestroy()
    {
        ClearGeneratedScenes();
    }
}
