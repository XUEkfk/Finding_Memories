using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理掛載物件自己的 Rigidbody.isKinematic。
/// 多個系統可以同時提出凍結要求；所有要求解除後才恢復原始狀態。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class PhysicsStateController : MonoBehaviour, IPhysicsStateControl
{
    private Rigidbody targetRigidbody;

    [SerializeField, HideInInspector]
    private bool originalIsKinematic;

    [SerializeField, HideInInspector]
    private bool hasOriginalState;

    // 使用要求者 Instance ID，避免同一系統重複要求造成計數錯誤。
    private readonly HashSet<int> freezeRequesters = new HashSet<int>();

    public bool OriginalIsKinematic => originalIsKinematic;

    private void Awake()
    {
        CacheRigidbody();

        if (!hasOriginalState && targetRigidbody != null)
        {
            originalIsKinematic = targetRigidbody.isKinematic;
            hasOriginalState = true;
        }
    }

    private void CacheRigidbody()
    {
        if (targetRigidbody == null)
            targetRigidbody = GetComponent<Rigidbody>();
    }

    /// <summary>
    /// 暫時凍結物件。第一次收到要求時保留原始狀態。
    /// </summary>
    public void FreezeTemporarily(Object requester)
    {
        if (requester == null)
        {
            Debug.LogWarning("PhysicsStateController：凍結要求必須提供 requester。", this);
            return;
        }

        CacheRigidbody();
        if (targetRigidbody == null)
            return;

        if (!hasOriginalState)
        {
            originalIsKinematic = targetRigidbody.isKinematic;
            hasOriginalState = true;
        }

        freezeRequesters.Add(requester.GetInstanceID());

        if (freezeRequesters.Count > 0)
            targetRigidbody.isKinematic = true;
    }

    /// <summary>
    /// 解除指定系統的凍結要求；其他系統仍有要求時不會提前解凍。
    /// </summary>
    public void RestoreOriginalState(Object requester)
    {
        if (requester == null)
            return;

        CacheRigidbody();
        freezeRequesters.Remove(requester.GetInstanceID());

        if (freezeRequesters.Count == 0)
            ApplyOriginalState();
    }

    /// <summary>
    /// 設定副本應繼承的原始狀態。
    /// keepFrozen=true 用於 #13 暫存切割結果；false 用於 #15 最終 B Camera 副本。
    /// </summary>
    public void InitializeAsCopy(bool sourceOriginalIsKinematic, bool keepFrozen)
    {
        CacheRigidbody();

        originalIsKinematic = sourceOriginalIsKinematic;
        hasOriginalState = true;
        freezeRequesters.Clear();

        if (targetRigidbody != null)
            targetRigidbody.isKinematic = keepFrozen ? true : originalIsKinematic;
    }

    private void ApplyOriginalState()
    {
        if (!hasOriginalState || targetRigidbody == null)
            return;

        targetRigidbody.isKinematic = originalIsKinematic;
        Physics.SyncTransforms();
    }
}
