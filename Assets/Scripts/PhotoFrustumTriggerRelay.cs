using UnityEngine;

/// <summary>
/// 將單一視錐 Trigger 的碰撞事件回報給 PhotoFrustumDetector。
/// side：0 左、1 右、2 上、3 下、4 視錐內部。
/// </summary>
[DisallowMultipleComponent]
public class PhotoFrustumTriggerRelay : MonoBehaviour
{
    private PhotoFrustumDetector detector;
    private int side;

    public void Initialize(PhotoFrustumDetector owner, int boundarySide)
    {
        detector = owner;
        side = boundarySide;
    }

    private void OnTriggerEnter(Collider other)
    {
        Register(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // 以 HashSet 去重；Stay 可補足 Trigger 啟用後第一個物理步進的時序差異。
        Register(other);
    }

    private void Register(Collider other)
    {
        if (detector != null)
            detector.RegisterCandidate(other, side);
    }
}
