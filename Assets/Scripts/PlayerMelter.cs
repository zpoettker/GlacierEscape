using UnityEngine;

public class PlayerMelter : MonoBehaviour
{
    public IceGrid ice;
    public float moveSpeed = 4f;
    public float bodyRadius = 0.25f;

    [Header("Movement")]
    [Range(0f, 1f)] public float slipperiness = 0.35f;
    public float maxSlideSeconds = 1.5f;

    [Header("Lantern")]
    public Transform lanternDisk;
    public float fallbackRadius = 1.5f;
    public Light lanternLight;
    public bool autoLightRange = true;
    public float lightBloom = 1.6f;
    public float meltStrength = 1.2f;
    public int glowRenderQueue = 2810;

    [Header("Fuel")]
    public float maxFuel = 100f;
    public float fuel = 100f;
    public float idleBurn = 0.5f;
    public float meltBurn = 1.5f;

    [Header("Start")]
    public bool lanternWaitsForSunRing = true;

    [Header("Lantern Upgrades")]
    public int maxLanternLevel = 5;
    public float upgradeRadiusBonus = 0.5f;
    public float burnSavingPerLevel = 0.15f;
    public float upgradeMeltSpeed = 0.2f;
    public float upgradeFuel = 100f;

    public int LanternLevel { get; private set; }
    public bool FuelFrozen { get; set; }

    public float FuelFraction => maxFuel > 0f ? fuel / maxFuel : 0f;
    public bool HasFuel => fuel > 0f;
    public bool LanternOn => HasFuel && lit;

    public float CurrentRadius
    {
        get
        {
            if (!LanternOn) return 0f;
            return lanternDisk != null ? lanternDisk.lossyScale.x * 0.5f : fallbackRadius;
        }
    }

    bool lastOn = true;
    Vector2 velocity;
    bool lit = true;
    CraftingZone sunZone;
    Vector3 baseDiskScale = Vector3.one;
    float baseSecondsPerLayer;
    PlayerSpeech speech;
    bool lowFuelSaid;
    bool outOfFuelSaid;

    void Start()
    {
        speech = GetComponent<PlayerSpeech>();
        sunZone = FindObjectOfType<CraftingZone>();
        lit = !(lanternWaitsForSunRing && sunZone != null);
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

        Shader.SetGlobalFloat("_LanternOut", LanternOn || FireStaff.Firing ? 0f : 1f);

        if (ice == null) return;

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 1f) input.Normalize();
        Vector2 wanted = MapViewer.IsOpen ? Vector2.zero : input * moveSpeed;

        float response = slipperiness * maxSlideSeconds;
        float seconds = input.sqrMagnitude > 0.01f ? response * 0.5f : response;
        float blend = seconds <= 0.0001f ? 1f : 1f - Mathf.Exp(-Time.deltaTime / seconds);
        velocity = Vector2.Lerp(velocity, wanted, blend);
        if (MapViewer.IsOpen) velocity = Vector2.zero;

        Vector2 step = velocity * Time.deltaTime;
        if (!TryMove(new Vector2(step.x, 0f))) velocity.x = 0f;
        if (!TryMove(new Vector2(0f, step.y))) velocity.y = 0f;
        ConstrainToMap();
        CheckSunRing();

        if (LanternOn)
        {
            ice.Melt(Ground(transform.position), CurrentRadius, meltStrength, Time.deltaTime);
            float burn = (idleBurn + meltBurn) * Mathf.Pow(1f - burnSavingPerLevel, LanternLevel);
            if (!FuelFrozen) fuel = Mathf.Max(0f, fuel - burn * Time.deltaTime);
        }

        ReactToFuel();
        UpdateLantern();
    }

    void CheckSunRing()
    {
        if (lit || sunZone == null) return;

        Vector2 me = Ground(transform.position);
        Vector2 ring = Ground(sunZone.transform.position);
        if (Vector2.Distance(me, ring) > sunZone.radius) lit = true;
    }

    void ReactToFuel()
    {
        if (speech == null) return;

        float fraction = FuelFraction;
        if (HasFuel && fraction <= speech.lowFuelFraction && !lowFuelSaid)
        {
            lowFuelSaid = true;
            speech.SayLowFuel();
        }
        if (fraction > speech.lowFuelFraction * 1.5f) lowFuelSaid = false;

        if (!HasFuel && !outOfFuelSaid)
        {
            outOfFuelSaid = true;
            speech.SayOutOfFuel();
        }
        if (HasFuel) outOfFuelSaid = false;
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
        AddFuel(upgradeFuel);
        if (LanternLevel >= maxLanternLevel) return true;
        LanternLevel++;

        if (lanternDisk != null)
        {
            float grow = 1f + upgradeRadiusBonus * LanternLevel;
            lanternDisk.localScale = new Vector3(baseDiskScale.x * grow, baseDiskScale.y, baseDiskScale.z * grow);
        }

        if (ice != null)
            ice.secondsPerLayer = baseSecondsPerLayer * Mathf.Pow(1f - upgradeMeltSpeed, LanternLevel);

        return true;
    }

    static Vector2 Ground(Vector3 p) => new Vector2(p.x, p.z);

    bool TryMove(Vector2 delta)
    {
        Vector2 target = Ground(transform.position) + delta;
        if (Blocked(target)) return false;

        transform.position += new Vector3(delta.x, 0f, delta.y);
        return true;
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

        Vector2 outward = offset.normalized;
        velocity -= outward * Mathf.Max(0f, Vector2.Dot(velocity, outward));

        offset = outward * limit;
        transform.position = new Vector3(center.x + offset.x, transform.position.y, center.y + offset.y);
    }

    void OnDrawGizmos()
    {
        float r = lanternDisk != null ? lanternDisk.lossyScale.x * 0.5f : fallbackRadius;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, r);
    }
}
