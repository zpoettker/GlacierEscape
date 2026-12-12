using UnityEngine;

public class HeatLamp : MonoBehaviour
{
    public float meltRadius = 5f;
    public float meltCellsPerSecond = 20f;
    public Color glowColor = new Color(1f, 0.55f, 0.15f, 1f);
    public float glowStrength = 0.18f;
    public Material placedMaterial;

    const float TickSeconds = 0.25f;

    IceGrid ice;
    GameObject glow;
    MeshRenderer body;
    Material carriedMaterial;
    bool placed;
    float tick;
    float budget;

    void Awake()
    {
        body = GetComponent<MeshRenderer>();
        carriedMaterial = body.sharedMaterial;
    }

    public void Place()
    {
        placed = true;
        if (placedMaterial != null) body.sharedMaterial = placedMaterial;
        tick = 0f;
        budget = 0f;
        if (ice == null) ice = FindObjectOfType<IceGrid>();
        if (glow == null) glow = MakeGlow();
        glow.transform.position = transform.position + Vector3.up * 0.03f;
        glow.transform.localScale = Vector3.one * meltRadius * 2f;
        glow.SetActive(true);
    }

    void OnDisable()
    {
        placed = false;
        if (body != null) body.sharedMaterial = carriedMaterial;
        if (glow != null) glow.SetActive(false);
    }

    void OnDestroy()
    {
        if (glow != null) Destroy(glow);
    }

    void Update()
    {
        if (!placed || ice == null) return;

        tick += Time.deltaTime;
        if (tick < TickSeconds) return;

        budget += meltCellsPerSecond * tick;
        tick = 0f;

        int count = Mathf.FloorToInt(budget);
        if (count <= 0) return;
        budget -= count;

        ice.MeltNearest(new Vector2(transform.position.x, transform.position.z), meltRadius, count);
    }

    GameObject MakeGlow()
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "HeatLampGlow";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        var material = new Material(Resources.Load<Shader>("StaffGlow"));
        material.SetColor("_Color", glowColor);
        material.SetFloat("_Intensity", glowStrength);

        var renderer = quad.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return quad;
    }
}
