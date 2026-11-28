using UnityEngine;

[RequireComponent(typeof(Camera))]
public class Vignette : MonoBehaviour
{
    const int MaxSpots = 4;

    public Material material;
    public PlayerMelter player;
    [Tooltip("Seconds for the screen to darken when the fuel runs out. 0 = instant.")]
    public float darkenTime = 0f;
    [Tooltip("The sun spot that stays bright in front of the dimmed room when the fuel is out. Leave empty to use the crafting zone.")]
    public CraftingZone sun;

    Camera cam;
    float outAmount;
    ExitZone[] exits;
    readonly Vector4[] spotCenters = new Vector4[MaxSpots];
    readonly Vector4[] spotRadii = new Vector4[MaxSpots];
    int spotCount;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (sun == null) sun = FindObjectOfType<CraftingZone>();
        exits = FindObjectsOfType<ExitZone>();
    }

    void Update()
    {
        if (player == null) return;
        float target = player.LanternOn ? 0f : 1f;
        float step = darkenTime <= 0f ? 1f : Time.deltaTime / darkenTime;
        outAmount = Mathf.MoveTowards(outAmount, target, step);
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Vector3 center = player != null
            ? cam.WorldToViewportPoint(player.transform.position)
            : new Vector3(0.5f, 0.5f, 0f);

        material.SetVector("_Center", new Vector4(center.x, center.y, 0f, 0f));
        material.SetFloat("_Aspect", cam.aspect);
        material.SetFloat("_Out", outAmount);
        SetBrightSpots();
        Graphics.Blit(source, destination, material);
    }

    void SetBrightSpots()
    {
        spotCount = 0;

        if (sun != null) AddSpot(sun.transform, sun.radius);

        if (exits != null)
            foreach (ExitZone exit in exits)
                if (exit != null && exit.IsOpen) AddSpot(exit.transform, exit.radius);

        for (int i = spotCount; i < MaxSpots; i++)
        {
            spotCenters[i] = Vector4.zero;
            spotRadii[i] = Vector4.zero;
        }

        material.SetVectorArray("_SpotCenters", spotCenters);
        material.SetVectorArray("_SpotRadii", spotRadii);
    }

    void AddSpot(Transform spot, float fallbackRadius)
    {
        if (spotCount >= MaxSpots) return;

        Renderer glow = spot.GetComponentInChildren<Renderer>();
        float radius = glow != null ? Mathf.Max(glow.bounds.extents.x, 0.1f) : fallbackRadius;

        Vector3 world = spot.position;
        Vector3 center = cam.WorldToViewportPoint(world);
        Vector3 east = cam.WorldToViewportPoint(world + new Vector3(radius, 0f, 0f));
        Vector3 north = cam.WorldToViewportPoint(world + new Vector3(0f, 0f, radius));

        spotCenters[spotCount] = new Vector4(center.x, center.y, 0f, 0f);
        spotRadii[spotCount] = new Vector4(Mathf.Abs(east.x - center.x) * cam.aspect, Mathf.Abs(north.y - center.y), 0f, 0f);
        spotCount++;
    }
}
