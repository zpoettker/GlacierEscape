using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public IceGrid ice;
    [Tooltip("ON: the camera stops at the map edge so it never shows outside the circle (the player can then walk off screen in the corners). OFF: the camera always stays centered on the player.")]
    public bool keepViewInsideMap = false;

    Camera cam;
    Vector3 offset;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (ice == null) ice = FindObjectOfType<IceGrid>();
        if (target != null) offset = transform.position - target.position;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 look = target.position;
        if (ice != null && keepViewInsideMap) look = KeepViewInsideMap(look);
        transform.position = look + offset;
    }

    Vector3 KeepViewInsideMap(Vector3 look)
    {
        Vector2 center = ice.MapCenter;
        float radius = ice.MapRadius;

        float halfWidth = cam.orthographicSize * cam.aspect;
        float pitch = Mathf.Clamp(transform.eulerAngles.x, 1f, 90f) * Mathf.Deg2Rad;
        float halfDepth = cam.orthographicSize / Mathf.Sin(pitch);

        Vector2 p = new Vector2(look.x, look.z) - center;
        if (!CornersFit(p, halfWidth, halfDepth, radius))
        {
            float low = 0f;
            float high = 1f;
            for (int i = 0; i < 20; i++)
            {
                float mid = (low + high) * 0.5f;
                if (CornersFit(p * mid, halfWidth, halfDepth, radius)) low = mid;
                else high = mid;
            }
            p *= low;
        }

        return new Vector3(center.x + p.x, look.y, center.y + p.y);
    }

    static bool CornersFit(Vector2 p, float halfWidth, float halfDepth, float radius)
    {
        return new Vector2(p.x + halfWidth, p.y + halfDepth).magnitude <= radius
            && new Vector2(p.x - halfWidth, p.y + halfDepth).magnitude <= radius
            && new Vector2(p.x + halfWidth, p.y - halfDepth).magnitude <= radius
            && new Vector2(p.x - halfWidth, p.y - halfDepth).magnitude <= radius;
    }
}
