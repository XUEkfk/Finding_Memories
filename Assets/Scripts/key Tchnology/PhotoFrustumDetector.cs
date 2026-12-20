using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase A：依照片透視設定建立四個邊界偵測體積與中央視錐體積。
/// 此元件只收集候選 Mesh，不執行 Mesh Cutting 或場景替換。
/// </summary>
[DisallowMultipleComponent]
public class PhotoFrustumDetector : MonoBehaviour
{
    private enum BoundarySide { Left = 0, Right = 1, Top = 2, Bottom = 3, Interior = 4 }

    [Header("相機來源（指定後優先使用 Camera 實際參數）")]
    [SerializeField] private Camera captureCamera;

    [Header("偵測設定")]
    [SerializeField, Min(0.001f)] private float boundaryThickness = 0.05f;
    [SerializeField] private LayerMask detectableLayers = ~0;
    [SerializeField] private bool requireMeshRenderer = true;

    private readonly HashSet<GameObject>[] detectedBySide =
    {
        new HashSet<GameObject>(), new HashSet<GameObject>(),
        new HashSet<GameObject>(), new HashSet<GameObject>(),
        new HashSet<GameObject>()
    };

    private readonly List<GameObject> volumeObjects = new List<GameObject>();
    private Rigidbody triggerBody;
    private Vector3 apex;
    private Vector3 farBottomLeft;
    private Vector3 farBottomRight;
    private Vector3 farTopRight;
    private Vector3 farTopLeft;
    private Transform frustumReference;
    private float currentNearDistance;
    private float currentFarDistance;

    // 真正供後續幾何切割使用的數學平面；Trigger Mesh 只負責收集候選物件。
    private Plane leftBoundaryPlane;
    private Plane rightBoundaryPlane;
    private Plane topBoundaryPlane;
    private Plane bottomBoundaryPlane;

    private bool isDetecting;

    // * 記錄本次偵測提出凍結要求的物件控制器；狀態由物件自身管理。
    private readonly HashSet<IPhysicsStateControl> frozenObjectControllers =
        new HashSet<IPhysicsStateControl>();

    public IReadOnlyCollection<GameObject> LeftCandidates => detectedBySide[(int)BoundarySide.Left];
    public IReadOnlyCollection<GameObject> RightCandidates => detectedBySide[(int)BoundarySide.Right];
    public IReadOnlyCollection<GameObject> TopCandidates => detectedBySide[(int)BoundarySide.Top];
    public IReadOnlyCollection<GameObject> BottomCandidates => detectedBySide[(int)BoundarySide.Bottom];
    public IReadOnlyCollection<GameObject> InteriorCandidates => detectedBySide[(int)BoundarySide.Interior];

    public Plane LeftBoundaryPlane => leftBoundaryPlane;
    public Plane RightBoundaryPlane => rightBoundaryPlane;
    public Plane TopBoundaryPlane => topBoundaryPlane;
    public Plane BottomBoundaryPlane => bottomBoundaryPlane;

    // * 提供玩家流程判斷偵測是否完成，避免對焦時切割到未完成的候選集合。
    public bool IsDetecting => isDetecting;
    public bool HasDetectionResult { get; private set; }
    public event System.Action<bool> DetectionCompleted;

    // * 提供 Phase A 使用的 Capture Camera，供幾何座標轉換使用。
    public Camera CaptureCamera => captureCamera;

    private void Awake()
    {
        triggerBody = GetComponent<Rigidbody>();
        if (triggerBody == null)
            triggerBody = gameObject.AddComponent<Rigidbody>();

        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;
    }

    /// <summary>
    /// 在 Play Mode 執行一次偵測。等待物理系統完成 Trigger 更新後關閉偵測體積。
    /// </summary>
    [ContextMenu("Phase A / Build Frustum And Detect")]
    public void RunDetection()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("PhotoFrustumDetector 需要在 Play Mode 執行。", this);
            return;
        }

        if (isDetecting)
        {
            Debug.LogWarning("PhotoFrustumDetector：偵測正在執行，忽略重複呼叫。", this);
            return;
        }

        HasDetectionResult = false;
        SetVisibleDynamicBodiesKinematic(); // * 偵測前先固定視錐內的動態 Rigidbody。
        isDetecting = true;
        StartCoroutine(DetectRoutine());
    }

    private IEnumerator DetectRoutine()
    {
        if (!TryBuildGeometry())
        {
            HasDetectionResult = false;
            isDetecting = false;
            RestoreDynamicBodies(); // * 幾何建立失敗，還原原本物理狀態。
            DetectionCompleted?.Invoke(false);
            yield break;
        }

        ClearResults();
        RemoveOldVolumes();
        BuildVolumes();

        Physics.SyncTransforms();

        // Trigger 事件在物理步進時送出；等待兩次 FixedUpdate，避免只等一個 Render Frame。
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        SetVolumesEnabled(false);

        Debug.Log(
            $"Photo Frustum Detection 完成：Left {detectedBySide[0].Count}, " +
            $"Right {detectedBySide[1].Count}, Top {detectedBySide[2].Count}, " +
            $"Bottom {detectedBySide[3].Count}, Interior {detectedBySide[4].Count}",
            this
        );

        HasDetectionResult = true;
        isDetecting = false;
        DetectionCompleted?.Invoke(true);
    }

    // * 偵測前先要求視錐範圍內的物件控制器暫時凍結自身 Rigidbody。
    private void SetVisibleDynamicBodiesKinematic()
    {
        if (captureCamera == null)
            return;

        Plane[] cameraPlanes = GeometryUtility.CalculateFrustumPlanes(captureCamera);
        Rigidbody[] bodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);

        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody body = bodies[i];
            if (body == null)
                continue;

            if ((detectableLayers.value & (1 << body.gameObject.layer)) == 0)
                continue;

            Renderer bodyRenderer = body.GetComponent<Renderer>();
            if (bodyRenderer == null)
                bodyRenderer = body.GetComponentInChildren<Renderer>();

            if (bodyRenderer == null ||
                !GeometryUtility.TestPlanesAABB(cameraPlanes, bodyRenderer.bounds))
                continue;

            // * 確保物件自身有狀態控制器；控制器負責保存與還原自己的原始狀態。
            IPhysicsStateControl stateController =
                body.GetComponent<PhysicsStateController>();

            if (stateController == null)
                stateController = body.gameObject.AddComponent<PhysicsStateController>();

            stateController.FreezeTemporarily(this);

            // 原本已是 Kinematic 的物件不需要由 Detector 持續管理。
            if (stateController.OriginalIsKinematic)
            {
                stateController.RestoreOriginalState(this);
                continue;
            }

            frozenObjectControllers.Add(stateController);
        }

        Physics.SyncTransforms();
    }

    // * 只解除本 Detector 提出的凍結要求；其他系統仍要求凍結時，物件不會提前解凍。
    public void RestoreDynamicBodies()
    {
        foreach (IPhysicsStateControl stateController in frozenObjectControllers)
        {
            // 介面本身不提供 Unity 的 null 判斷，需確認底層 Component 尚未被 Destroy。
            Object unityObject = stateController as Object;
            if (unityObject != null)
                stateController.RestoreOriginalState(this);
        }

        frozenObjectControllers.Clear();
        Physics.SyncTransforms();
    }

    private void OnDestroy()
    {
        // * Capture Source 被移除時，避免留下尚未解除的物件凍結要求。
        RestoreDynamicBodies();
    }

    private bool TryBuildGeometry()
    {
        float verticalFieldOfView;
        float aspectRatio;

        if (captureCamera != null)
        {
            if (captureCamera.orthographic)
            {
                Debug.LogError("PhotoFrustumDetector：目前只支援透視相機，Capture Camera 不可使用 Orthographic。", this);
                return false;
            }

            frustumReference = captureCamera.transform;
            verticalFieldOfView = captureCamera.fieldOfView;
            aspectRatio = captureCamera.aspect;
            currentNearDistance = captureCamera.nearClipPlane;
            currentFarDistance = captureCamera.farClipPlane;

            if (!IsFinite(verticalFieldOfView) || verticalFieldOfView <= 0f || verticalFieldOfView >= 179f ||
                !IsFinite(aspectRatio) || aspectRatio <= 0f ||
                !IsFinite(currentNearDistance) || !IsFinite(currentFarDistance) ||
                currentNearDistance <= 0f || currentFarDistance <= currentNearDistance)
            {
                Debug.LogError("PhotoFrustumDetector：Capture Camera 的 FOV、Aspect、Near/Far 參數無效。", this);
                return false;
            }
        }
        else
        {
            Debug.LogError("PhotoFrustumDetector：尚未指定 Capture Camera。", this);
            return false;
        }

        if (boundaryThickness <= 0f)
        {
            Debug.LogError("PhotoFrustumDetector：Boundary Thickness 必須大於 0。", this);
            return false;
        }

        float halfHeight = currentFarDistance * Mathf.Tan(
            verticalFieldOfView * 0.5f * Mathf.Deg2Rad
        );
        float halfWidth = halfHeight * aspectRatio;

        apex = frustumReference.position;
        farBottomLeft = frustumReference.TransformPoint(new Vector3(-halfWidth, -halfHeight, currentFarDistance));
        farBottomRight = frustumReference.TransformPoint(new Vector3(halfWidth, -halfHeight, currentFarDistance));
        farTopRight = frustumReference.TransformPoint(new Vector3(halfWidth, halfHeight, currentFarDistance));
        farTopLeft = frustumReference.TransformPoint(new Vector3(-halfWidth, halfHeight, currentFarDistance));

        // 這四個 Plane 是精確的零厚度數學邊界，與下方有厚度的 Trigger Collider 分開保存。
        leftBoundaryPlane = new Plane(apex, farTopLeft, farBottomLeft);
        rightBoundaryPlane = new Plane(apex, farBottomRight, farTopRight);
        topBoundaryPlane = new Plane(apex, farTopRight, farTopLeft);
        bottomBoundaryPlane = new Plane(apex, farBottomLeft, farBottomRight);

        return true;
    }

    private void BuildVolumes()
    {
        BuildBoundaryVolume(BoundarySide.Left, apex, farTopLeft, farBottomLeft);
        BuildBoundaryVolume(BoundarySide.Right, apex, farBottomRight, farTopRight);
        BuildBoundaryVolume(BoundarySide.Top, apex, farTopRight, farTopLeft);
        BuildBoundaryVolume(BoundarySide.Bottom, apex, farBottomLeft, farBottomRight);
        BuildInteriorVolume();
        SetVolumesEnabled(true);
    }

    private void BuildBoundaryVolume(BoundarySide side, Vector3 a, Vector3 b, Vector3 c)
    {
        // 先確認邊界三角形本身有效，避免退化平面產生無效 Convex Mesh。
        Vector3 cross = Vector3.Cross(b - a, c - a);
        float triangleArea = cross.magnitude * 0.5f;
        Vector3 normal = GetBoundaryPlane(side).normal;

        if (!IsFinite(triangleArea) || triangleArea <= 0.000001f ||
            !IsFinite(normal) || normal.sqrMagnitude < 0.99f ||
            !IsFinite(boundaryThickness) || boundaryThickness <= 0.0001f)
        {
            Debug.LogError(
                $"PhotoFrustumDetector：{side} 邊界幾何退化，略過建立 Trigger。 " +
                $"TriangleArea={triangleArea}, Normal={normal}, " +
                $"BoundaryThickness={boundaryThickness}, A={a}, B={b}, C={c}",
                this
            );
            return;
        }

        Vector3 offset = normal * (boundaryThickness * 0.5f);

        Vector3[] worldVertices =
        {
            a - offset, b - offset, c - offset,
            a + offset, b + offset, c + offset
        };

        // 三角柱外側面統一採用一致的頂點繞行方向，避免 Convex Mesh Cooking 拓樸異常。
        int[] triangles =
        {
            0, 2, 1, 3, 4, 5,
            0, 4, 3, 0, 1, 4,
            1, 5, 4, 1, 2, 5,
            2, 3, 5, 2, 0, 3
        };

        CreateTriggerVolume(side.ToString(), worldVertices, triangles, (int)side);
    }

    private Plane GetBoundaryPlane(BoundarySide side)
    {
        switch (side)
        {
            case BoundarySide.Left: return leftBoundaryPlane;
            case BoundarySide.Right: return rightBoundaryPlane;
            case BoundarySide.Top: return topBoundaryPlane;
            case BoundarySide.Bottom: return bottomBoundaryPlane;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(side), side, "Interior 沒有單一邊界平面。");
        }
    }

    private void BuildInteriorVolume()
    {
        Vector3[] worldVertices =
        {
            apex, farBottomLeft, farBottomRight, farTopRight, farTopLeft
        };

        int[] triangles =
        {
            0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1,
            1, 4, 3, 1, 3, 2
        };

        CreateTriggerVolume("Interior", worldVertices, triangles, (int)BoundarySide.Interior);
    }

    private void CreateTriggerVolume(string volumeName, Vector3[] worldVertices, int[] triangles, int side)
    {
        GameObject volume = new GameObject("Frustum_" + volumeName);
        volume.transform.SetParent(transform, false);
        volume.transform.localPosition = Vector3.zero;
        volume.transform.localRotation = Quaternion.identity;
        volume.transform.localScale = Vector3.one;

        Vector3[] localVertices = new Vector3[worldVertices.Length];
        for (int i = 0; i < worldVertices.Length; i++)
            localVertices[i] = transform.InverseTransformPoint(worldVertices[i]);

        // Convex Mesh 至少需要四個有效且不共面的頂點；先檢查座標與縮放。
        int uniqueVertexCount = CountUniqueVertices(localVertices, 0.000001f);
        Vector3 lossyScale = transform.lossyScale;
        bool invalidScale = !IsFinite(lossyScale) ||
            Mathf.Abs(lossyScale.x) < 0.000001f ||
            Mathf.Abs(lossyScale.y) < 0.000001f ||
            Mathf.Abs(lossyScale.z) < 0.000001f;

        if (volumeName == BoundarySide.Bottom.ToString())
        {
            string vertexLog = "";
            for (int i = 0; i < worldVertices.Length; i++)
            {
                vertexLog += $"\nV{i}: World={worldVertices[i]}, Local={localVertices[i]}";
            }

            float bottomArea = Vector3.Cross(
                worldVertices[1] - worldVertices[0],
                worldVertices[2] - worldVertices[0]
            ).magnitude * 0.5f;

            Debug.Log(
                $"PhotoFrustumDetector Bottom Trigger 診斷：Area={bottomArea}, " +
                $"UniqueLocalVertices={uniqueVertexCount}/{localVertices.Length}, " +
                $"LossyScale={lossyScale}, BoundaryThickness={boundaryThickness}, " +
                $"DetectorPosition={transform.position}, DetectorRotation={transform.rotation}" +
                vertexLog,
                this
            );
        }

        if (uniqueVertexCount < 4 || invalidScale)
        {
            Debug.LogError(
                $"PhotoFrustumDetector：{volumeName} Trigger 的頂點或 Transform 無效，略過建立 Collider。 " +
                $"UniqueLocalVertices={uniqueVertexCount}/{localVertices.Length}, LossyScale={lossyScale}",
                this
            );
            Destroy(volume);
            return;
        }

        Mesh mesh = new Mesh { name = "Frustum_" + volumeName + "_DetectionMesh" };
        mesh.vertices = localVertices;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        MeshCollider meshCollider = volume.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = mesh;
        meshCollider.convex = true;
        meshCollider.isTrigger = true;
        meshCollider.enabled = false;
        
        PhotoFrustumTriggerRelay relay = volume.AddComponent<PhotoFrustumTriggerRelay>();
        relay.Initialize(this, side);

        volumeObjects.Add(volume);
    }

    internal void RegisterCandidate(Collider other, int side)
    {
        if (other == null || side < 0 || side >= detectedBySide.Length)
            return;

        GameObject candidate = ResolveCandidate(other);
        if (candidate == null)
            return;

        if ((detectableLayers.value & (1 << candidate.layer)) == 0)
            return;

        Renderer candidateRenderer = candidate.GetComponent<Renderer>();
        if (candidateRenderer == null)
            candidateRenderer = candidate.GetComponentInChildren<Renderer>();
        if (requireMeshRenderer && candidateRenderer == null)
            return;

        Bounds bounds = candidateRenderer != null
            ? candidateRenderer.bounds
            : other.bounds;

        // 用 Bounds 在相機前向的投影範圍判斷，避免物件中心在 Near 外、
        // 但物件本身已跨入有效深度區間時被錯誤排除。
        Vector3 forward = frustumReference.forward;
        float depthCenter = Vector3.Dot(bounds.center - apex, forward);
        float depthRadius =
            Mathf.Abs(forward.x) * bounds.extents.x +
            Mathf.Abs(forward.y) * bounds.extents.y +
            Mathf.Abs(forward.z) * bounds.extents.z;

        if (depthCenter + depthRadius < currentNearDistance ||
            depthCenter - depthRadius > currentFarDistance)
            return;

        detectedBySide[side].Add(candidate);
    }

    private GameObject ResolveCandidate(Collider other)
    {
        if (other.attachedRigidbody != null)
        {
            MeshFilter rigidbodyMesh = other.attachedRigidbody.GetComponent<MeshFilter>();
            if (rigidbodyMesh != null)
                return rigidbodyMesh.gameObject;
        }

        MeshFilter meshFilter = other.GetComponentInParent<MeshFilter>();
        if (meshFilter == null)
            return null;

        return meshFilter.gameObject;
    }

    private void ClearResults()
    {
        foreach (HashSet<GameObject> result in detectedBySide)
            result.Clear();
    }

    private void RemoveOldVolumes()
    {
        for (int i = volumeObjects.Count - 1; i >= 0; i--)
        {
            if (volumeObjects[i] != null)
                Destroy(volumeObjects[i]);
        }
        volumeObjects.Clear();
    }

    private void SetVolumesEnabled(bool enabledState)
    {
        foreach (GameObject volume in volumeObjects)
        {
            if (volume == null)
                continue;

            MeshCollider meshCollider = volume.GetComponent<MeshCollider>();
            if (meshCollider != null){
                meshCollider.enabled = enabledState;
            }
            
        }
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static bool IsFinite(Vector3 value)
    {
        return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }

    private static int CountUniqueVertices(Vector3[] vertices, float tolerance)
    {
        List<Vector3> uniqueVertices = new List<Vector3>();

        foreach (Vector3 vertex in vertices)
        {
            if (!IsFinite(vertex))
                continue;

            bool alreadyExists = false;
            foreach (Vector3 uniqueVertex in uniqueVertices)
            {
                if ((vertex - uniqueVertex).sqrMagnitude <= tolerance * tolerance)
                {
                    alreadyExists = true;
                    break;
                }
            }

            if (!alreadyExists)
                uniqueVertices.Add(vertex);
        }

        return uniqueVertices.Count;
    }

    private void OnDrawGizmosSelected()
    {
        // 每次 Scene View 重繪都重新計算，確保 Inspector 參數或 Transform 改變時線框同步更新。
        if (captureCamera == null || !TryBuildGeometry())
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(apex, farBottomLeft);
        Gizmos.DrawLine(apex, farBottomRight);
        Gizmos.DrawLine(apex, farTopRight);
        Gizmos.DrawLine(apex, farTopLeft);
        Gizmos.DrawLine(farBottomLeft, farBottomRight);
        Gizmos.DrawLine(farBottomRight, farTopRight);
        Gizmos.DrawLine(farTopRight, farTopLeft);
        Gizmos.DrawLine(farTopLeft, farBottomLeft);

        // 黃色線框顯示四個有厚度的邊界偵測體積。
        Gizmos.color = Color.yellow;
        DrawBoundaryGizmo(apex, farTopLeft, farBottomLeft);
        DrawBoundaryGizmo(apex, farBottomRight, farTopRight);
        DrawBoundaryGizmo(apex, farTopRight, farTopLeft);
        DrawBoundaryGizmo(apex, farBottomLeft, farBottomRight);
    }

    private void DrawBoundaryGizmo(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        Vector3 offset = normal * (boundaryThickness * 0.5f);

        Vector3 a1 = a - offset;
        Vector3 b1 = b - offset;
        Vector3 c1 = c - offset;
        Vector3 a2 = a + offset;
        Vector3 b2 = b + offset;
        Vector3 c2 = c + offset;

        Gizmos.DrawLine(a1, b1);
        Gizmos.DrawLine(b1, c1);
        Gizmos.DrawLine(c1, a1);
        Gizmos.DrawLine(a2, b2);
        Gizmos.DrawLine(b2, c2);
        Gizmos.DrawLine(c2, a2);
        Gizmos.DrawLine(a1, a2);
        Gizmos.DrawLine(b1, b2);
        Gizmos.DrawLine(c1, c2);
    }
}
