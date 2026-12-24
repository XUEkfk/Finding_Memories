using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 將 #13 的 Inside 幾何轉換至玩家放置相機的世界姿態。
/// 支援先建立 inactive 暫存結果，再由 #15 統一提交或回復。
/// </summary>
public class PhotoSceneGenerator : MonoBehaviour
{
    public sealed class PreparedGeneration
    {
        internal int photoId;
        internal GameObject root;
        internal List<Mesh> meshes;
        internal bool committed;
    }

    private readonly Dictionary<int, GameObject> generatedRootsByPhotoId =
        new Dictionary<int, GameObject>();
    private readonly Dictionary<int, List<Mesh>> generatedMeshesByPhotoId =
        new Dictionary<int, List<Mesh>>();

    /// <summary>
    /// 建立未啟用的 B Inside 幾何副本。
    /// 此方法不會將結果正式加入已生成清單，也不會啟用結果。
    /// </summary>
    public bool TryPrepareCutResults(
        IReadOnlyList<GameObject> sourceResults,
        Transform targetCamera,
        Transform sourcePhoto,
        out PreparedGeneration prepared,
        out string error)
    {
        prepared = null;
        error = null;

        if (!Application.isPlaying)
        {
            error = "複製切割結果只能在 Play Mode 執行。";
            return false;
        }

        if (targetCamera == null || sourcePhoto == null)
        {
            error = "PhotoSceneGenerator：B Camera 或來源照片不存在。";
            return false;
        }

        int photoId = sourcePhoto.GetInstanceID();
        if (generatedRootsByPhotoId.ContainsKey(photoId))
        {
            error = "PhotoSceneGenerator：這張照片已經生成過切割結果。";
            return false;
        }

        if (sourceResults == null || sourceResults.Count == 0)
        {
            error = "PhotoSceneGenerator：#13 尚未提供 Inside 切割結果。";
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
            error = "PhotoSceneGenerator：Inside 結果沒有有效的 MeshFilter / MeshRenderer。";
            return false;
        }

        GameObject newRoot = new GameObject("Generated Cut Results - Staged");
        newRoot.SetActive(false);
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

                GameObject clone = Instantiate(source, newRoot.transform, false);
                clone.name = source.name + "_WorldCopy";

                // * #13 暫存副本已停用碰撞與互動；正式 B 世界副本恢復這些能力。
                Collider[] cloneColliders = clone.GetComponentsInChildren<Collider>(true);
                for (int colliderIndex = 0; colliderIndex < cloneColliders.Length; colliderIndex++)
                    cloneColliders[colliderIndex].enabled = true;

                MonoBehaviour[] cloneBehaviours = clone.GetComponentsInChildren<MonoBehaviour>(true);
                for (int behaviourIndex = 0; behaviourIndex < cloneBehaviours.Length; behaviourIndex++)
                {
                    MonoBehaviour behaviour = cloneBehaviours[behaviourIndex];
                    if (behaviour != null &&
                        (behaviour is InteractionObject || behaviour is IInteractable))
                    {
                        behaviour.enabled = true;
                    }
                }

                IPhysicsStateControl sourceState = source.GetComponent<PhysicsStateController>();
                IPhysicsStateControl cloneState = clone.GetComponent<PhysicsStateController>();
                if (sourceState != null && cloneState != null)
                    cloneState.InitializeAsCopy(sourceState.OriginalIsKinematic, false);

                Mesh copiedMesh = Instantiate(sourceFilter.sharedMesh);
                copiedMesh.name = sourceFilter.sharedMesh.name + "_WorldCopy";
                clone.GetComponent<MeshFilter>().sharedMesh = copiedMesh;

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
                throw new System.InvalidOperationException("沒有成功複製任何 Inside 結果。");

            // 先保留目前相機座標轉換後的世界姿態，再解除相機父子關係。
            newRoot.transform.SetParent(null, true);

            prepared = new PreparedGeneration
            {
                photoId = photoId,
                root = newRoot,
                meshes = copiedMeshes,
                committed = false
            };

            Debug.Log(
                $"PhotoSceneGenerator：已準備 {copiedCount} 個 Inside 結果；目前尚未啟用或提交。",
                this);
            return true;
        }
        catch (System.Exception exception)
        {
            Destroy(newRoot);
            DestroyCopiedMeshes(copiedMeshes);
            error = exception.Message;
            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// 啟用暫存結果，並納入此照片的生成資源管理。
    /// </summary>
    public bool CommitPreparedGeneration(
        PreparedGeneration prepared,
        out string error)
    {
        error = null;

        if (prepared == null || prepared.root == null || prepared.meshes == null)
        {
            error = "B 端暫存生成結果不存在。";
            return false;
        }

        if (prepared.committed || generatedRootsByPhotoId.ContainsKey(prepared.photoId))
        {
            error = "B 端生成結果已提交，或此照片已有生成紀錄。";
            return false;
        }

        try
        {
            generatedRootsByPhotoId.Add(prepared.photoId, prepared.root);
            generatedMeshesByPhotoId.Add(prepared.photoId, prepared.meshes);
            prepared.root.SetActive(true);
            prepared.committed = true;
            return true;
        }
        catch (System.Exception exception)
        {
            generatedRootsByPhotoId.Remove(prepared.photoId);
            generatedMeshesByPhotoId.Remove(prepared.photoId);
            error = exception.Message;
            Debug.LogException(exception, this);
            return false;
        }
    }

    /// <summary>
    /// 移除尚未提交或已提交的暫存生成結果，供交易失敗時回復。
    /// </summary>
    public void RollbackPreparedGeneration(PreparedGeneration prepared)
    {
        if (prepared == null)
            return;

        if (prepared.committed)
        {
            generatedRootsByPhotoId.Remove(prepared.photoId);
            generatedMeshesByPhotoId.Remove(prepared.photoId);
        }

        if (prepared.root != null)
        {
            prepared.root.SetActive(false);
            Destroy(prepared.root);
        }

        if (prepared.meshes != null)
            DestroyCopiedMeshes(prepared.meshes);

        prepared.root = null;
        prepared.meshes = null;
        prepared.committed = false;
    }

    /// <summary>
    /// 舊版 #13 呼叫介面保留：準備後立即提交，維持原有呼叫行為。
    /// </summary>
    public bool TryGenerateCutResults(
        IReadOnlyList<GameObject> sourceResults,
        Transform targetCamera,
        Transform sourcePhoto)
    {
        if (!TryPrepareCutResults(
            sourceResults,
            targetCamera,
            sourcePhoto,
            out PreparedGeneration prepared,
            out string error))
        {
            Debug.LogError(error, this);
            return false;
        }

        if (CommitPreparedGeneration(prepared, out error))
            return true;

        RollbackPreparedGeneration(prepared);
        Debug.LogError(error, this);
        return false;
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
