using UnityEngine;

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
    [Tooltip("Draw order of the lantern glow. Keep it above the light pool and exit glows (2800) and below the ice (2900).")]
    public int glowRenderQueue = 2810;

    [Header("Fuel")]
    public float maxFuel = 100f;
    public float fuel = 100f;
    [Tooltip("Fuel burned per second just by being lit")]
    public float idleBurn = 0.5f;
    [Tooltip("Extra fuel burned per second while the lantern is melting (always on for now)")]
    public float meltBurn = 1.5f;

    [Header("Lantern Upgrades")]
    public int maxLanternLevel = 5;
    [Tooltip("Each upgrade makes the melt radius this much bigger (0.2 = 20% bigger per level)")]
    public float radiusPerLevel = 0.2f;
    [Tooltip("Each upgrade cuts fuel burn by this much (0.15 = 15% less per level)")]
    public float burnSavingPerLevel = 0.15f;
    [Tooltip("Each upgrade makes layers melt this much faster (0.15 = 15% quicker per level)")]
    public float meltSpeedPerLevel = 0.15f;

    public int LanternLevel { get; private set; }

    public float FuelFraction => maxFuel > 0f ? fuel / maxFuel : 0f;
    public bool LanternOn => fuel > 0f;

    public float CurrentRadius
    {
        get
        {
            if (!LanternOn) return 0f;
            return lanternDisk != null ? lanternDisk.lossyScale.x * 0.5f : fallbackRadius;
        }
    }

    bool lastOn = true;
    Vector3 baseDiskScale = Vector3.one;
    float baseSecondsPerLayer;
    PlayerSpeech speech;
    bool lowFuelSaid;
    bool outOfFuelSaid;

    void Start()
    {
        speech = GetComponent<PlayerSpeech>();
        if (lanternDisk != null)
        {
            baseDiskScale = lanternDisk.localScale;
            Renderer glow = lanternDisk.GetComponent<Renderer>();
            if (glow != null) glow.material.renderQueue = glowRenderQueue;
        }
        if (ice != null) baseSecondsPerLayer = ice.secondsPerLayer;
    }

    void Update()
    {
        Shader.SetGlobalVector("_LanternWorldPos", transform.position);

        Shader.SetGlobalFloat("_LanternOut", LanternOn ? 0f : 1f);

        if (ice == null) return;

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();
        Vector2 step = MapViewer.IsOpen ? Vector2.zero : input * moveSpeed * Time.deltaTime;

        TryMove(new Vector2(step.x, 0f));
        TryMove(new Vector2(0f, step.y));
        ConstrainToMap();

        if (LanternOn)
        {
            ice.Melt(Ground(transform.position), CurrentRadius, meltStrength, Time.deltaTime);
            float burn = (idleBurn + meltBurn) * Mathf.Pow(1f - burnSavingPerLevel, LanternLevel);
            fuel = Mathf.Max(0f, fuel - burn * Time.deltaTime);
        }

        ReactToFuel();
        UpdateLantern();
    }

    void ReactToFuel()
    {
        if (speech == null) return;

        float fraction = FuelFraction;
        if (LanternOn && fraction <= speech.lowFuelFraction && !lowFuelSaid)
        {
            lowFuelSaid = true;
            speech.SayLowFuel();
        }
        if (fraction > speech.lowFuelFraction * 1.5f) lowFuelSaid = false;

        if (!LanternOn && !outOfFuelSaid)
        {
            outOfFuelSaid = true;
            speech.SayOutOfFuel();
        }
        if (LanternOn) outOfFuelSaid = false;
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
            float height = Mathf.Abs(lanternLight.transform.position.y - ice.transform.position.y);
            float r = CurrentRadius * lightBloom;
            lanternLight.range = Mathf.Sqrt(r * r + height * height);
        }
    }

    public void AddFuel(float amount)
    {
        fuel = Mathf.Min(maxFuel, fuel + amount);
    }

    public bool UpgradeLantern()
    {
        if (LanternLevel >= maxLanternLevel) return false;
        LanternLevel++;

        if (lanternDisk != null)
        {
            float grow = 1f + radiusPerLevel * LanternLevel;
            lanternDisk.localScale = new Vector3(baseDiskScale.x * grow, baseDiskScale.y, baseDiskScale.z * grow);
        }

        if (ice != null)
            ice.secondsPerLayer = baseSecondsPerLayer * Mathf.Pow(1f - meltSpeedPerLevel, LanternLevel);

        return true;
    }

    static Vector2 Ground(Vector3 p) => new Vector2(p.x, p.z);

    void TryMove(Vector2 delta)
    {
        Vector2 target = Ground(transform.position) + delta;
        if (!Blocked(target)) transform.position += new Vector3(delta.x, 0f, delta.y);
    }

    bool Blocked(Vector2 p)
    {
        return ice.IsSolidIgnoringEdge(p)
            || ice.IsSolidIgnoringEdge(p + Vector2.up * bodyRadius)
            || ice.IsSolidIgnoringEdge(p + Vector2.down * bodyRadius)
            || ice.IsSolidIgnoringEdge(p + Vector2.left * bodyRadius)
            || ice.IsSolidIgnoringEdge(p + Vector2.right * bodyRadius);
    }

    void ConstrainToMap()
    {
        Vector2 center = ice.MapCenter;
        float limit = ice.MapRadius - bodyRadius;
        Vector2 offset = Ground(transform.position) - center;
        if (offset.magnitude <= limit) return;

        offset = offset.normalized * limit;
        transform.position = new Vector3(center.x + offset.x, transform.position.y, center.y + offset.y);
    }

    void OnDrawGizmos()
    {
        float r = lanternDisk != null ? lanternDisk.lossyScale.x * 0.5f : fallbackRadius;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, r);
    }
}
