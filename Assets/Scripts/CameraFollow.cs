using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public IceGrid ice;
    public bool stopAtMapEdge = true;
    public float wallInsetFromScreenEdge = 0f;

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
        if (ice != null && stopAtMapEdge) look = StopShortOfEdge(look);
        transform.position = look + offset;
    }

    Vector3 StopShortOfEdge(Vector3 look)
    {
        float halfWidth = cam.orthographicSize * cam.aspect;
        float pitch = Mathf.Clamp(transform.eulerAngles.x, 1f, 90f) * Mathf.Deg2Rad;
        float halfDepth = cam.orthographicSize / Mathf.Sin(pitch);

        float gap = Mathf.Max(0f, Mathf.Min(halfWidth, halfDepth) - wallInsetFromScreenEdge);
        float limit = Mathf.Max(0f, ice.MapRadius - gap);

        Vector2 center = ice.MapCenter;
        Vector2 p = new Vector2(look.x, look.z) - center;
        if (p.magnitude > limit) p = p.normalized * limit;

        return new Vector3(center.x + p.x, look.y, center.y + p.y);
    }
}
