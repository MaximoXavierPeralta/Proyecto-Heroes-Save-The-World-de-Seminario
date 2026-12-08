using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class CameraEdgeBounds2D : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private EdgeCollider2D leftBoundary;
    [SerializeField] private EdgeCollider2D rightBoundary;
    [SerializeField] private float horizontalFollowSpeed = 12f;
    [SerializeField, Min(0f)] private float verticalPadding = 1f;

    private Transform followTarget;
    private BoxCollider2D levelBounds;
    private bool hasCachedBounds;
    private Vector3 cachedCameraPosition;
    private float cachedOrthographicSize;
    private float cachedAspect;

    private void OnEnable()
    {
        RefreshBounds();
    }

    private void LateUpdate()
    {
        FollowTarget();
        RefreshBounds();
    }

    private void OnValidate()
    {
        if (isActiveAndEnabled)
        {
            RefreshBounds();
        }
    }

    public void Configure(Camera camera, EdgeCollider2D left, EdgeCollider2D right)
    {
        targetCamera = camera;
        leftBoundary = left;
        rightBoundary = right;
        hasCachedBounds = false;
        RefreshBounds();
    }

    public void ConfigureFollow(Transform target, BoxCollider2D bounds)
    {
        followTarget = target;
        levelBounds = bounds;
        hasCachedBounds = false;
        FollowTarget(true);
        RefreshBounds();
    }

    private void FollowTarget(bool snap = false)
    {
        if (targetCamera == null || followTarget == null || levelBounds == null)
        {
            return;
        }

        float halfWidth = targetCamera.orthographicSize * targetCamera.aspect;
        Bounds bounds = levelBounds.bounds;
        float minX = bounds.min.x + halfWidth;
        float maxX = bounds.max.x - halfWidth;
        float targetX = minX <= maxX
            ? Mathf.Clamp(followTarget.position.x, minX, maxX)
            : bounds.center.x;

        Vector3 position = targetCamera.transform.position;
        position.x = snap
            ? targetX
            : Mathf.MoveTowards(position.x, targetX, horizontalFollowSpeed * Time.deltaTime);
        targetCamera.transform.position = position;
    }

    private void RefreshBounds()
    {
        if (targetCamera == null || leftBoundary == null || rightBoundary == null)
        {
            return;
        }

        if (!targetCamera.orthographic || targetCamera.aspect <= 0f)
        {
            Debug.LogError("CameraEdgeBounds2D requires an orthographic camera with a valid aspect ratio.", this);
            enabled = false;
            return;
        }

        Vector3 cameraPosition = targetCamera.transform.position;
        float orthographicSize = targetCamera.orthographicSize;
        float aspect = targetCamera.aspect;
        if (hasCachedBounds &&
            cachedCameraPosition == cameraPosition &&
            Mathf.Approximately(cachedOrthographicSize, orthographicSize) &&
            Mathf.Approximately(cachedAspect, aspect))
        {
            return;
        }

        float halfWidth = orthographicSize * aspect;
        float halfHeight = orthographicSize + verticalPadding;
        SetBoundary(leftBoundary, cameraPosition.x - halfWidth, cameraPosition.y, halfHeight);
        SetBoundary(rightBoundary, cameraPosition.x + halfWidth, cameraPosition.y, halfHeight);

        cachedCameraPosition = cameraPosition;
        cachedOrthographicSize = orthographicSize;
        cachedAspect = aspect;
        hasCachedBounds = true;
    }

    private static void SetBoundary(EdgeCollider2D boundary, float x, float y, float halfHeight)
    {
        boundary.transform.position = new Vector3(x, y, boundary.transform.position.z);
        boundary.points = new[]
        {
            new Vector2(0f, -halfHeight),
            new Vector2(0f, halfHeight)
        };
    }
}
