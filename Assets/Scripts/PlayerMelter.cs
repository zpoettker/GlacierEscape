using UnityEngine;

/// <summary>
/// WASD movement blocked by solid ice, plus a lantern that melts ice around the player.
/// The lantern burns fuel; light and melt radius shrink as fuel runs low.
/// </summary>
public class PlayerMelter : MonoBehaviour
{
    public IceGrid ice;
    public float moveSpeed = 4f;
    public float bodyRadius = 0.25f;

    [Header("Lantern")]
    public Light lanternLight;
    public float maxMeltRadius = 1.5f;
    public float meltStrength = 1.2f;

    [Header("Fuel")]
    public float maxFuel = 100f;
    public float fuel = 100f;
    [Tooltip("Fuel burned per second just by being lit")]
    public float idleBurn = 0.5f;
    [Tooltip("Extra fuel burned per second while ice is actually melting (always on for now)")]
    public float meltBurn = 1.5f;
    [Tooltip("Below this fuel fraction the light starts to shrink")]
    [Range(0.05f, 1f)] public float dimStart = 0.3f;
    public float minRadiusFraction = 0.35f;

    public float FuelFraction => maxFuel > 0f ? fuel / maxFuel : 0f;
    public bool LanternOn => fuel > 0f;

    // Current radius (shrinks when fuel is low).
    public float CurrentRadius
    {
        get
        {
            if (!LanternOn) return 0f;
            float t = Mathf.Clamp01(FuelFraction / dimStart);
            return maxMeltRadius * Mathf.Lerp(minRadiusFraction, 1f, t);
        }
    }

    void Update()
    {
        if (ice == null) return;

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();
        Vector2 step = input * moveSpeed * Time.deltaTime;

        // Move per-axis so you slide along walls.
        TryMove(new Vector2(step.x, 0f));
        TryMove(new Vector2(0f, step.y));

        if (LanternOn)
        {
            ice.Melt(transform.position, CurrentRadius, meltStrength, Time.deltaTime);
            fuel = Mathf.Max(0f, fuel - (idleBurn + meltBurn) * Time.deltaTime);
        }

        UpdateLight();
    }

    void UpdateLight()
    {
        if (lanternLight == null) return;
        float r = CurrentRadius;
        lanternLight.enabled = r > 0f;
        // Slightly larger than the melt radius so the glow fades out past the melted edge.
        // The light sits in front of the ice (toward the camera), so add that height to the range.
        float height = Mathf.Abs(lanternLight.transform.localPosition.z);
        lanternLight.range = r * 1.8f + height + 0.01f;
    }

    public void AddFuel(float amount)
    {
        fuel = Mathf.Min(maxFuel, fuel + amount);
    }

    void TryMove(Vector2 delta)
    {
        Vector2 target = (Vector2)transform.position + delta;
        if (!Blocked(target)) transform.position = target;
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

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, maxMeltRadius);
    }
}
