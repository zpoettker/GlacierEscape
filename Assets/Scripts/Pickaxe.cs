using UnityEngine;

[RequireComponent(typeof(PlayerMelter))]
public class Pickaxe : MonoBehaviour
{
    [Tooltip("How far from the player the pickaxe can reach, in world units")]
    public float reach = 1.5f;
    [Tooltip("Seconds you must wait after a swing before the next click counts")]
    public float cooldown = 0.5f;
    [Tooltip("Size of the chip each swing takes out of the ice, in world units. One cell is 0.2 wide.")]
    public float chipRadius = 0.15f;
    [Tooltip("Optional object that follows the aim point while the lantern is out")]
    public Transform aimMarker;

    PlayerMelter player;
    Camera cam;
    float cooldownTimer;

    void Awake()
    {
        player = GetComponent<PlayerMelter>();
    }

    void Update()
    {
        if (MapViewer.IsOpen) return;

        if (FireStaff.Equipped)
        {
            if (aimMarker != null) aimMarker.gameObject.SetActive(false);
            cooldownTimer = 0f;
            return;
        }

        bool active = player.ice != null && !player.HasFuel;
        if (aimMarker != null) aimMarker.gameObject.SetActive(active);
        if (!active)
        {
            cooldownTimer = 0f;
            return;
        }

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        float planeY = player.ice.transform.position.y;
        Plane plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!plane.Raycast(ray, out float enter)) return;

        Vector3 hit = ray.GetPoint(enter);
        Vector3 origin = new Vector3(transform.position.x, planeY, transform.position.z);
        Vector3 offset = hit - origin;
        if (offset.magnitude > reach) offset = offset.normalized * reach;
        Vector3 target = origin + offset;

        if (aimMarker != null) aimMarker.position = target;

        if (!Input.GetMouseButtonDown(0) || cooldownTimer > 0f) return;

        cooldownTimer = cooldown;
        player.ice.Chip(new Vector2(target.x, target.z), chipRadius);
    }
}
