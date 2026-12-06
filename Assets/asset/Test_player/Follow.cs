
using UnityEngine;

public class Follow : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public SpriteRenderer mapRenderer;

    [Header("Camera Settings")]
    public float smoothSpeed = 5f;
    public float offsetY = 0f;

    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (player == null || mapRenderer == null)
            return;

        // Get map boundaries
        Bounds mapBounds = mapRenderer.bounds;

        // Calculate camera viewing area
        float height = cam.orthographicSize;
        float width = height * cam.aspect;

        // Calculate camera limits
        float minX = mapBounds.min.x + width;
        float maxX = mapBounds.max.x - width;

        float minY = mapBounds.min.y + height;
        float maxY = mapBounds.max.y - height;

        // Follow player
        float targetX = player.position.x;
        float targetY = player.position.y + offsetY;

        // Keep camera inside map
        if (minX > maxX)
            targetX = mapBounds.center.x;
        else
            targetX = Mathf.Clamp(targetX, minX, maxX);

        if (minY > maxY)
            targetY = mapBounds.center.y;
        else
            targetY = Mathf.Clamp(targetY, minY, maxY);

        Vector3 targetPosition = new Vector3(
            targetX,
            targetY,
            transform.position.z
        );

        // Smooth camera movement
        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            smoothSpeed * Time.deltaTime
        );
    }
}
