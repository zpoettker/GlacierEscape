using UnityEngine;

/// <summary>
/// Keeps the camera locked to the target so the target stays in the middle of the screen.
/// The camera keeps whatever tilt and distance it has in the editor: the offset between
/// the camera and the target at the start of Play is preserved.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;

    Vector3 offset;

    void Start()
    {
        if (target != null) offset = transform.position - target.position;
    }

    // LateUpdate runs after the player has moved this frame, so there is no jitter.
    void LateUpdate()
    {
        if (target == null) return;
        transform.position = target.position + offset;
    }
}
