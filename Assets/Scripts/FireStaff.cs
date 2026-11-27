using UnityEngine;

[RequireComponent(typeof(PlayerMelter), typeof(Inventory))]
public class FireStaff : MonoBehaviour
{
    public static bool Equipped { get; private set; }

    [Header("Fuel")]
    public float maxFuel = 100f;
    [Tooltip("Fuel used per second while firing. Higher = runs out faster.")]
    public float drainPerSecond = 40f;
    [Tooltip("Fuel gained per second while not firing. Lower = recharges slower.")]
    public float regenPerSecond = 8f;
    [Tooltip("After running completely dry, the staff can fire again once it has recharged to this fraction")]
    [Range(0f, 1f)] public float resumeFraction = 0.3f;

    [Header("Beam")]
    [Tooltip("How far the beam reaches from the tip of the staff, in world units")]
    public float range = 9f;
    [Tooltip("Radius of ice melted around the spot the beam hits, in world units")]
    public float meltRadius = 1.3f;
    [Tooltip("How many cells of ice melt per second at the spot the beam hits")]
    public float meltCellsPerSecond = 400f;
    public float beamWidth = 0.2f;

    [Header("Look")]
    [Tooltip("Optional. Your own object for the held staff. If empty, a red stick is made for you.")]
    public Transform staffVisual;
    public float staffLength = 0.9f;
    public float staffWidth = 0.14f;
    public float heightAboveGround = 0.3f;
    public Color staffColor = new Color(0.9f, 0.25f, 0.15f, 1f);
    public Color beamColor = new Color(1f, 0.75f, 0.3f, 1f);

    public float Fuel { get; private set; }
    public float FuelFraction => maxFuel > 0f ? Fuel / maxFuel : 0f;
    public bool Locked { get; private set; }

    PlayerMelter player;
    Inventory inventory;
    PlayerSpeech speech;
    Camera cam;
    Vector2 aim = Vector2.up;

    GameObject staff;
    GameObject beam;
    GameObject hitOrb;
    bool madeStaff;

    void Awake()
    {
        player = GetComponent<PlayerMelter>();
        inventory = GetComponent<Inventory>();
        speech = GetComponent<PlayerSpeech>();
        Fuel = maxFuel;
    }

    void Start()
    {
        if (staffVisual != null)
        {
            staff = staffVisual.gameObject;
        }
        else
        {
            staff = MakeQuad("StaffHeld", staffColor);
            madeStaff = true;
        }

        beam = MakeQuad("StaffBeam", beamColor);
        hitOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hitOrb.name = "StaffBeamHit";
        Destroy(hitOrb.GetComponent<Collider>());
        hitOrb.transform.localScale = Vector3.one * 0.5f;
        StyleRenderer(hitOrb, new Color(1f, 0.92f, 0.6f, 1f));

        HideAll();
    }

    void OnDisable()
    {
        Equipped = false;
        if (beam != null) HideAll();
    }

    void OnDestroy()
    {
        Equipped = false;
        if (madeStaff && staff != null) Destroy(staff);
        if (beam != null) Destroy(beam);
        if (hitOrb != null) Destroy(hitOrb);
    }

    void Update()
    {
        Equipped = IsStaffHeld();
        if (!Equipped)
        {
            Recharge();
            HideAll();
            return;
        }

        UpdateAim();
        ShowStaff();

        if (Locked && Fuel >= maxFuel * resumeFraction) Locked = false;

        bool wantsToFire = !MapViewer.IsOpen && Time.timeScale > 0f && Input.GetMouseButton(0);
        if (wantsToFire && Locked && speech != null && Input.GetMouseButtonDown(0)) speech.SayStaffEmpty();

        if (wantsToFire && !Locked && Fuel > 0f)
        {
            Fuel = Mathf.Max(0f, Fuel - drainPerSecond * Time.deltaTime);
            if (Fuel <= 0f)
            {
                Locked = true;
                if (speech != null) speech.SayStaffEmpty();
            }
            Fire();
        }
        else
        {
            Recharge();
            beam.SetActive(false);
            hitOrb.SetActive(false);
        }
    }

    bool IsStaffHeld()
    {
        if (inventory.Slots == null) return false;
        Item item = inventory.Slots[inventory.Selected];
        return item != null && item.type == ItemType.Staff;
    }

    void Recharge()
    {
        Fuel = Mathf.Min(maxFuel, Fuel + regenPerSecond * Time.deltaTime);
    }

    void UpdateAim()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || player.ice == null) return;

        float planeY = player.ice.transform.position.y;
        Plane plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!plane.Raycast(ray, out float enter)) return;

        Vector3 point = ray.GetPoint(enter);
        Vector2 offset = new Vector2(point.x - transform.position.x, point.z - transform.position.z);
        if (offset.sqrMagnitude > 0.01f) aim = offset.normalized;
    }

    float GroundY()
    {
        return (player.ice != null ? player.ice.transform.position.y : 0f) + heightAboveGround;
    }

    static Quaternion Flat(Vector2 direction)
    {
        return Quaternion.Euler(90f, Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg, 0f);
    }

    void ShowStaff()
    {
        Vector2 me = new Vector2(transform.position.x, transform.position.z);
        Vector2 middle = me + aim * (staffLength * 0.5f + 0.1f);

        staff.SetActive(true);
        staff.transform.position = new Vector3(middle.x, GroundY(), middle.y);
        staff.transform.rotation = Flat(aim);
        if (madeStaff) staff.transform.localScale = new Vector3(staffWidth, staffLength, 1f);
    }

    void Fire()
    {
        Vector2 me = new Vector2(transform.position.x, transform.position.z);
        Vector2 tip = me + aim * (staffLength + 0.1f);

        Vector2 hit = tip + aim * range;
        bool hitIce = player.ice != null && player.ice.RaycastSolid(tip, aim, range, out hit);

        float length = Mathf.Max(0.05f, Vector2.Distance(tip, hit));
        Vector2 middle = (tip + hit) * 0.5f;
        float pulse = 1f + Mathf.Sin(Time.time * 40f) * 0.15f;

        beam.SetActive(true);
        beam.transform.position = new Vector3(middle.x, GroundY() + 0.02f, middle.y);
        beam.transform.rotation = Flat(aim);
        beam.transform.localScale = new Vector3(beamWidth * pulse, length, 1f);

        hitOrb.SetActive(hitIce);
        if (hitIce)
        {
            hitOrb.transform.position = new Vector3(hit.x, GroundY() + 0.02f, hit.y);
            player.ice.BeamMelt(hit, meltRadius, meltCellsPerSecond, Time.deltaTime);
        }
    }

    void HideAll()
    {
        if (staff != null) staff.SetActive(false);
        if (beam != null) beam.SetActive(false);
        if (hitOrb != null) hitOrb.SetActive(false);
    }

    GameObject MakeQuad(string objectName, Color color)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = objectName;
        Destroy(quad.GetComponent<Collider>());
        StyleRenderer(quad, color);
        return quad;
    }

    static void StyleRenderer(GameObject target, Color color)
    {
        var renderer = target.GetComponent<MeshRenderer>();
        var material = new Material(Shader.Find("Unlit/Color"));
        material.color = color;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void OnGUI()
    {
        if (!Equipped) return;

        Rect back = new Rect(20f, 78f, 220f, 18f);
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(back, Texture2D.whiteTexture);

        GUI.color = Locked ? new Color(0.55f, 0.3f, 0.25f, 1f) : Color.Lerp(new Color(0.9f, 0.25f, 0.15f), new Color(1f, 0.75f, 0.3f), FuelFraction);
        GUI.DrawTexture(new Rect(back.x + 2f, back.y + 2f, (back.width - 4f) * FuelFraction, back.height - 4f), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(back.x, back.yMax + 1f, 300f, 22f), Locked ? "Fire staff recharging..." : "Fire staff");
    }
}
