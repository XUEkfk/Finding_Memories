using UnityEngine;

/// <summary>
/// 物件物理狀態控制的共同介面。
/// 外部系統只提出暫時凍結／解除要求，不直接操作 Rigidbody。
/// </summary>
public interface IPhysicsStateControl
{
    bool OriginalIsKinematic { get; }

    void FreezeTemporarily(Object requester);
    void RestoreOriginalState(Object requester);

    // 將來源物件的初始狀態交給切割／生成副本。
    void InitializeAsCopy(bool originalIsKinematic, bool keepFrozen);
}
