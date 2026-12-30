using UnityEngine;

/// <summary>
/// 標記可透過放置預視系統放置的物件。
/// 請掛在可拿取物件的根物件上。
/// </summary>
public class PlaceableObject : MonoBehaviour
{
    [Header("放置識別")]
    [SerializeField] private string placementId = "Kettle";

    [Header("任務解鎖限制")]
    [SerializeField] private bool requireTaskUnlock;
    [SerializeField] private PhotoTaskStage requiredTaskStage = PhotoTaskStage.Kettle;

    [Header("相對放置點的微調")]
    [SerializeField] private Vector3 localPositionOffset;
    [SerializeField] private Vector3 localEulerOffset;

    public string PlacementId => placementId;
    public bool RequireTaskUnlock => requireTaskUnlock;
    public PhotoTaskStage RequiredTaskStage => requiredTaskStage;
    public Vector3 LocalPositionOffset => localPositionOffset;
    public Quaternion LocalRotationOffset => Quaternion.Euler(localEulerOffset);
}
