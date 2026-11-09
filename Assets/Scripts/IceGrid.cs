using UnityEngine;

/// <summary>
/// Grid of "frozen" values (1 = solid ice, 0 = melted) for the Ice quad in the Hierarchy.
///
/// Set the Ice object up in the editor: a Quad with Rotation (90, 0, 0), a Scale equal to
/// the area it covers (e.g. 32 x 18 x 1), and a Cutout-mode material. The scale sets the
/// cell size: cellSize = scale.x / width. At runtime this script only feeds that material a
/// mask texture, so cells that melt become see-through and the floor shows underneath.
/// The ice color comes from the material, not from this script.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class IceGrid : MonoBehaviour
{
    [Header("Grid")]
    public int width = 160;
    public int height = 90;

    [Tooltip("Cells below this value count as open floor")]
    [Range(0.05f, 0.95f)] public float solidThreshold = 0.5f;

    float[,] frozen;
    float[,] hardness;
    Texture2D tex;
    Color32[] pixels;
    bool dirty;

    /// <summary>World units per cell, taken from the Ice object's scale.</summary>
    public float CellSize => transform.lossyScale.x / width;

    // World-space (x, z) of the grid's bottom-left corner. Top-down: Y is up.
    Vector2 Origin => new Vector2(transform.position.x, transform.position.z)
                      - new Vector2(width, height) * CellSize * 0.5f;

    void Awake()
    {
        // Warn if the quad's proportions don't match the grid (cells would be stretched).
        float expectedY = CellSize * height;
        if (Mathf.Abs(transform.lossyScale.y - expectedY) > 0.01f)
            Debug.LogWarning($"Ice scale should be ({CellSize * width:0.##}, {expectedY:0.##}, 1) " +
                             $"to match a {width}x{height} grid with square cells.", this);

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

        // renderer.material makes a runtime copy, so the saved material asset is not changed.
        GetComponent<MeshRenderer>().material.mainTexture = tex;

        dirty = true;
        Redraw();
    }

    void LateUpdate()
    {
        if (dirty) Redraw();
    }

    /// <summary>Melt cells within radius of a ground point (x, z). strength = heat per second.</summary>
    public void Melt(Vector2 worldPos, float radius, float strength, float dt)
    {
        float cell = CellSize;
        Vector2 local = (worldPos - Origin) / cell;
        float rCells = radius / cell;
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

    /// <summary>True if the ground point (x, z) is inside unmelted ice (or outside the grid).</summary>
    public bool IsSolid(Vector2 worldPos)
    {
        Vector2 local = (worldPos - Origin) / CellSize;
        int x = Mathf.FloorToInt(local.x);
        int y = Mathf.FloorToInt(local.y);
        if (x < 0 || y < 0 || x >= width || y >= height) return true; // map edge is a wall
        return frozen[x, y] > solidThreshold;
    }

    void Redraw()
    {
        // White pixels; the material's color tints them. Alpha is the ice mask.
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                byte a = frozen[x, y] > solidThreshold ? (byte)255 : (byte)0;
                pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        dirty = false;
    }
}
