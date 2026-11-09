using UnityEngine;

/// <summary>
/// Grid of "frozen" values (1 = solid ice, 0 = melted). Rendered as a bilinear-filtered
/// texture so melted edges look smooth. Collision uses the same grid (see IsSolid).
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class IceGrid : MonoBehaviour
{
    [Tooltip("Optional. Leave empty to auto-create a lit, alpha-cutout material.")]
    public Material iceMaterial;

    [Header("Grid")]
    public int width = 160;
    public int height = 90;
    [Tooltip("World units per cell")]
    public float cellSize = 0.2f;

    [Header("Look")]
    public Color iceColor = new Color(0.75f, 0.9f, 1f, 1f);
    [Tooltip("Cells below this value count as open floor")]
    [Range(0.05f, 0.95f)] public float solidThreshold = 0.5f;

    float[,] frozen;
    float[,] hardness;
    Texture2D tex;
    Color32[] pixels;
    bool dirty;

    // World-space position of the grid's bottom-left corner.
    Vector2 Origin => (Vector2)transform.position - new Vector2(width, height) * cellSize * 0.5f;

    void Awake()
    {
        frozen = new float[width, height];
        hardness = new float[width, height];
        pixels = new Color32[width * height];

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                frozen[x, y] = 1f;
                // Deeper (lower y) ice is harder. Replace with real level data later.
                hardness[x, y] = Mathf.Lerp(1f, 3f, 1f - (float)y / height);
            }

        tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        // The ice is a Quad in the XY plane, scaled to cover the whole grid.
        transform.localScale = new Vector3(width * cellSize, height * cellSize, 1f);

        var mr = GetComponent<MeshRenderer>();
        if (iceMaterial == null)
        {
            // Standard shader in Cutout mode: lit, and the bilinear alpha edge cuts off smoothly.
            iceMaterial = new Material(Shader.Find("Standard"));
            iceMaterial.SetFloat("_Mode", 1f);
            iceMaterial.SetFloat("_Cutoff", 0.5f);
            iceMaterial.EnableKeyword("_ALPHATEST_ON");
            iceMaterial.renderQueue = 2450;
        }
        iceMaterial.mainTexture = tex;
        mr.material = iceMaterial;

        dirty = true;
        Redraw();
    }

    void LateUpdate()
    {
        if (dirty) Redraw();
    }

    /// <summary>Melt cells within radius of a world point. strength = heat per second.</summary>
    public void Melt(Vector2 worldPos, float radius, float strength, float dt)
    {
        Vector2 local = (worldPos - Origin) / cellSize;
        float rCells = radius / cellSize;
        int minX = Mathf.Max(0, Mathf.FloorToInt(local.x - rCells));
        int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(local.x + rCells));
        int minY = Mathf.Max(0, Mathf.FloorToInt(local.y - rCells));
        int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(local.y + rCells));

        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                if (frozen[x, y] <= 0f) continue;
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), local);
                if (d > rCells) continue;

                float falloff = 1f - d / rCells;           // center melts fastest
                float melt = strength * falloff * dt / hardness[x, y];
                frozen[x, y] = Mathf.Max(0f, frozen[x, y] - melt);
                dirty = true;
            }
    }

    /// <summary>True if the world point is inside unmelted ice (or outside the grid).</summary>
    public bool IsSolid(Vector2 worldPos)
    {
        Vector2 local = (worldPos - Origin) / cellSize;
        int x = Mathf.FloorToInt(local.x);
        int y = Mathf.FloorToInt(local.y);
        if (x < 0 || y < 0 || x >= width || y >= height) return true; // map edge is a wall
        return frozen[x, y] > solidThreshold;
    }

    void Redraw()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                // Alpha follows frozen value; bilinear filtering softens the edge.
                byte a = (byte)(Mathf.Clamp01(frozen[x, y] > solidThreshold ? 1f : 0f) * 255);
                Color32 c = iceColor;
                c.a = a;
                pixels[y * width + x] = c;
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        dirty = false;
    }
}
