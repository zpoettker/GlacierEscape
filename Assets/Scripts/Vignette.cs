using UnityEngine;

[RequireComponent(typeof(Camera))]
public class Vignette : MonoBehaviour
{
    public Material material;
    public PlayerMelter player;
    [Tooltip("Seconds for the screen to darken when the fuel runs out. 0 = instant.")]
    public float darkenTime = 0f;
    [Tooltip("The sun spot that stays bright in front of the dimmed room when the fuel is out. Leave empty to use the crafting zone.")]
    public CraftingZone sun;

    Camera cam;
    float outAmount;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (sun == null) sun = FindObjectOfType<CraftingZone>();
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
        SetSunSpot();
        Graphics.Blit(source, destination, material);
    }

    void SetSunSpot()
    {
        if (sun == null)
        {
            material.SetVector("_SunRadius", Vector4.zero);
            return;
        }

        Vector3 world = sun.transform.position;
        Vector3 center = cam.WorldToViewportPoint(world);
        Vector3 east = cam.WorldToViewportPoint(world + new Vector3(sun.radius, 0f, 0f));
        Vector3 north = cam.WorldToViewportPoint(world + new Vector3(0f, 0f, sun.radius));

        float radiusX = Mathf.Abs(east.x - center.x) * cam.aspect;
        float radiusY = Mathf.Abs(north.y - center.y);

        material.SetVector("_SunCenter", new Vector4(center.x, center.y, 0f, 0f));
        material.SetVector("_SunRadius", new Vector4(radiusX, radiusY, 0f, 0f));
    }
}
