using UnityEngine;

/// <summary>
/// WASD movement blocked by solid ice, plus a lantern that melts ice around the player.
/// The melt radius is the size of the "lantern disk" child object: resize the disk in the
/// editor to change how far the lantern melts. The disk is hidden when fuel runs out.
/// </summary>
public class PlayerMelter : MonoBehaviour
{
    public IceGrid ice;
    public float moveSpeed = 4f;
    public float bodyRadius = 0.25f;

    [Header("Lantern")]
    [Tooltip("Child disk (Quad/Sphere/Cylinder, 1 unit across). Its world size sets the melt radius.")]
    public Transform lanternDisk;
    [Tooltip("Used only if no lantern disk is assigned")]
    public float fallbackRadius = 1.5f;
    public Light lanternLight;
    [Tooltip("ON: the script sets the light's range from the melt radius (Light Bloom). OFF: you set Range on the Point Light yourself and the script leaves it alone.")]
    public bool autoLightRange = true;
    [Tooltip("Light reaches this many times the melt radius, so it blooms onto the ice past the disk edge")]
    public float lightBloom = 1.6f;
    public float meltStrength = 1.2f;

    [Header("Fuel")]
    public float maxFuel = 100f;
    public float fuel = 100f;
    [Tooltip("Fuel burned per second just by being lit")]
    public float idleBurn = 0.5f;
    [Tooltip("Extra fuel burned per second while the lantern is melting (always on for now)")]
    public float meltBurn = 1.5f;

    public float FuelFraction => maxFuel > 0f ? fuel / maxFuel : 0f;
    public bool LanternOn => fuel > 0f;

    /// <summary>Melt radius in world units: half the disk's world width. 0 when out of fuel.</summary>
    public float CurrentRadius
    {
        get
        {
            if (!LanternOn) return 0f;
            return lanternDisk != null ? lanternDisk.lossyScale.x * 0.5f : fallbackRadius;
        }
    }

    bool lastOn = true;

    void Update()
    {
        if (ice == null) return;

        // Top-down: W/S move along Z, A/D along X.
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();
        Vector2 step = input * moveSpeed * Time.deltaTime;

        // Move per-axis so you slide along walls.
        TryMove(new Vector2(step.x, 0f));
        TryMove(new Vector2(0f, step.y));

        if (LanternOn)
        {
            ice.Melt(Ground(transform.position), CurrentRadius, meltStrength, Time.deltaTime);
            fuel = Mathf.Max(0f, fuel - (idleBurn + meltBurn) * Time.deltaTime);
        }

        UpdateLantern();
    }

    void UpdateLantern()
    {
        bool on = LanternOn;
        if (on != lastOn || Time.frameCount == 1)
        {
            if (lanternDisk != null) lanternDisk.gameObject.SetActive(on);
            if (lanternLight != null) lanternLight.enabled = on;
            lastOn = on;
        }

        if (on && lanternLight != null && autoLightRange)
        {
            // The light reaches past the disk's edge for a soft bloom. The light sits in front of the ice, so a point
            // at distance r on the ice is sqrt(r^2 + height^2) from the light.
            float height = Mathf.Abs(lanternLight.transform.position.y - ice.transform.position.y);
            float r = CurrentRadius * lightBloom;
            lanternLight.range = Mathf.Sqrt(r * r + height * height);
        }
    }

    public void AddFuel(float amount)
    {
        fuel = Mathf.Min(maxFuel, fuel + amount);
    }

    // The ground position (x, z) of a world point.
    static Vector2 Ground(Vector3 p) => new Vector2(p.x, p.z);

    void TryMove(Vector2 delta)
    {
        Vector2 target = Ground(transform.position) + delta;
        if (!Blocked(target)) transform.position += new Vector3(delta.x, 0f, delta.y);
    }

    bool Blocked(Vector2 p)
    {
        // Sample the 4 sides + center of the body circle.
        return ice.IsSolid(p)
            || ice.IsSolid(p + Vector2.up * bodyRadius)
            || ice.IsSolid(p + Vector2.down * bodyRadius)
            || ice.IsSolid(p + Vector2.left * bodyRadius)
            || ice.IsSolid(p + Vector2.right * bodyRadius);
    }

    void OnDrawGizmos()
    {
        // Shows the melt radius in the Scene view, even when not playing.
        float r = lanternDisk != null ? lanternDisk.lossyScale.x * 0.5f : fallbackRadius;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, r);
    }
}
