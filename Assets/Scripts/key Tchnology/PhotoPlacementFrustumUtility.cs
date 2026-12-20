using UnityEngine;

/// <summary>
/// 建立放置端虛擬視錐。
/// 投影尺寸取自照片的 Capture Camera；位置與方向取自玩家相機。
/// </summary>
public static class PhotoPlacementFrustumUtility
{
    /// <summary>
    /// 平面順序：Left、Right、Top、Bottom、Near、Far。
    /// 每個平面的正側皆代表視錐內部。
    /// </summary>
    public static bool TryBuildWorldPlanes(
        Camera projectionSource,
        Transform placementCamera,
        out Plane[] worldPlanes,
        out string error)
    {
        worldPlanes = null;
        error = null;

        if (projectionSource == null || placementCamera == null)
        {
            error = "投影來源相機或放置相機不存在。";
            return false;
        }

        if (projectionSource.orthographic)
        {
            error = "目前只支援透視 Capture Camera，不支援 Orthographic。";
            return false;
        }

        float fov = projectionSource.fieldOfView;
        float aspect = projectionSource.aspect;
        float near = projectionSource.nearClipPlane;
        float far = projectionSource.farClipPlane;

        if (float.IsNaN(fov) || float.IsInfinity(fov) ||
            fov <= 0f || fov >= 179f ||
            float.IsNaN(aspect) || float.IsInfinity(aspect) || aspect <= 0f ||
            float.IsNaN(near) || float.IsInfinity(near) ||
            float.IsNaN(far) || float.IsInfinity(far) ||
            near <= 0f || far <= near)
        {
            error = "Capture Camera 的 FOV、Aspect 或 Near/Far 參數無效。";
            return false;
        }

        Transform pose = placementCamera;
        Vector3 origin = pose.position;
        Vector3 forward = pose.forward;
        Vector3 right = pose.right;
        Vector3 up = pose.up;

        float tangent = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        float nearHalfHeight = near * tangent;
        float nearHalfWidth = nearHalfHeight * aspect;
        float farHalfHeight = far * tangent;
        float farHalfWidth = farHalfHeight * aspect;

        Vector3 nearBottomLeft = origin + forward * near - right * nearHalfWidth - up * nearHalfHeight;
        Vector3 nearBottomRight = origin + forward * near + right * nearHalfWidth - up * nearHalfHeight;
        Vector3 nearTopRight = origin + forward * near + right * nearHalfWidth + up * nearHalfHeight;
        Vector3 nearTopLeft = origin + forward * near - right * nearHalfWidth + up * nearHalfHeight;

        Vector3 farBottomLeft = origin + forward * far - right * farHalfWidth - up * farHalfHeight;
        Vector3 farBottomRight = origin + forward * far + right * farHalfWidth - up * farHalfHeight;
        Vector3 farTopRight = origin + forward * far + right * farHalfWidth + up * farHalfHeight;
        Vector3 farTopLeft = origin + forward * far - right * farHalfWidth + up * farHalfHeight;

        Vector3 insidePoint = origin + forward * ((near + far) * 0.5f);

        worldPlanes = new Plane[6];
        worldPlanes[0] = CreateInwardPlane(origin, farTopLeft, farBottomLeft, insidePoint);
        worldPlanes[1] = CreateInwardPlane(origin, farBottomRight, farTopRight, insidePoint);
        worldPlanes[2] = CreateInwardPlane(origin, farTopRight, farTopLeft, insidePoint);
        worldPlanes[3] = CreateInwardPlane(origin, farBottomLeft, farBottomRight, insidePoint);
        worldPlanes[4] = CreateInwardPlane(nearBottomLeft, nearBottomRight, nearTopRight, insidePoint);
        worldPlanes[5] = CreateInwardPlane(farBottomRight, farBottomLeft, farTopLeft, insidePoint);

        for (int i = 0; i < worldPlanes.Length; i++)
        {
            if (worldPlanes[i].normal.sqrMagnitude < 0.99f)
            {
                worldPlanes = null;
                error = "虛擬視錐產生了無效平面。";
                return false;
            }
        }

        return true;
    }

    private static Plane CreateInwardPlane(
        Vector3 pointA,
        Vector3 pointB,
        Vector3 pointC,
        Vector3 insidePoint)
    {
        Plane plane = new Plane(pointA, pointB, pointC);

        if (plane.GetDistanceToPoint(insidePoint) < 0f)
            plane = new Plane(-plane.normal, -plane.distance);

        return plane;
    }
}
