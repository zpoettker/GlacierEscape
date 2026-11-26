using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class IceGrid : MonoBehaviour
{
    [Header("Grid")]
    public int width = 160;
    public int height = 90;

    [Tooltip("Cells below this value count as open floor")]
    [Range(0.05f, 0.95f)] public float solidThreshold = 0.5f;

    [Tooltip("Pause before the first layer melts, in seconds, after ice comes into range. 0 = melts right away.")]
    public float firstLayerDelay = 0.3f;
    [Tooltip("Seconds between layers. Each tick, one layer of cells (one cell thick) melts away, starting with the ice nearest the player. Bigger = slower. The first layer waits for First Layer Delay.")]
    public float secondsPerLayer = 0.15f;

    [Tooltip("OFF: hard, blocky grid cells (easy to see what is melting). ON: smooth, rounded edges.")]
    public bool smoothEdges = false;

    [Header("Starting Clearing")]
    [Tooltip("Empty object in the Hierarchy. Its position is the center of an ice-free opening at the start, and its X scale is the opening's diameter.")]
    public Transform startClearing;

    float[,] frozen;
    float[,] hardness;
    Texture2D tex;
    Color32[] pixels;
    bool dirty;

    public float CellSize => transform.lossyScale.x / width;

    public Rect GroundRect => new Rect(Origin, new Vector2(width, height) * CellSize);

    Vector2 Origin => new Vector2(transform.position.x, transform.position.z)
                      - new Vector2(width, height) * CellSize * 0.5f;

    void Awake()
    {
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

                hardness[x, y] = Mathf.Lerp(1f, 3f, 1f - (float)y / height);
            }

        if (startClearing != null)
            ClearCircle(new Vector2(startClearing.position.x, startClearing.position.z),
                        startClearing.lossyScale.x * 0.5f);

        tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = smoothEdges ? FilterMode.Bilinear : FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var mat = GetComponent<MeshRenderer>().material;
        mat.mainTexture = tex;
        if (mat.HasProperty("_Threshold")) mat.SetFloat("_Threshold", solidThreshold);

        dirty = true;
        Redraw();
    }

    void LateUpdate()
    {
        if (dirty) Redraw();
    }

    float layerTimer;

    public void Melt(Vector2 worldPos, float radius, float strength, float dt)
    {
        float cell = CellSize;
        Vector2 local = (worldPos - Origin) / cell;
        float rCells = radius / cell;
        int minX = Mathf.Max(0, Mathf.FloorToInt(local.x - rCells - 1f));
        int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(local.x + rCells + 1f));
        int minY = Mathf.Max(0, Mathf.FloorToInt(local.y - rCells - 1f));
        int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(local.y + rCells + 1f));

        float nearest = float.PositiveInfinity;
        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), local);
                if (d >= rCells + 0.5f) continue;
                if (frozen[x, y] > FloorValue(d, rCells) + 0.001f) nearest = Mathf.Min(nearest, d);
            }

        if (float.IsPositiveInfinity(nearest))
        {
            layerTimer = secondsPerLayer - firstLayerDelay;
            return;
        }

        layerTimer += dt;
        if (layerTimer < secondsPerLayer) return;
        layerTimer = 0f;

        float layerEdge = nearest + 1f;
        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), local);
                if (d > layerEdge || d >= rCells + 0.5f) continue;

                float floor = FloorValue(d, rCells);
                if (frozen[x, y] <= floor) continue;

                frozen[x, y] = floor;
                dirty = true;
            }
    }

    static float FloorValue(float distCells, float rCells)
    {
        return Mathf.Clamp01(distCells - rCells + 0.5f);
    }

    public void Chip(Vector2 worldPos, float radius)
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
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), local);
                if (d > rCells || frozen[x, y] <= 0f) continue;
                frozen[x, y] = 0f;
                dirty = true;
            }
    }

    public bool IsSolid(Vector2 worldPos)
    {
        Vector2 local = (worldPos - Origin) / CellSize;
        int x = Mathf.FloorToInt(local.x);
        int y = Mathf.FloorToInt(local.y);
        if (x < 0 || y < 0 || x >= width || y >= height) return true;
        return frozen[x, y] > solidThreshold;
    }

    void ClearCircle(Vector2 center, float radius)
    {
        float cell = CellSize;
        Vector2 origin = Origin;
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                Vector2 cellCenter = origin + new Vector2(x + 0.5f, y + 0.5f) * cell;

                float d = Vector2.Distance(cellCenter, center);
                float v = smoothEdges ? Mathf.Clamp01((d - radius) / cell + 0.5f)
                                      : (d <= radius ? 0f : 1f);
                frozen[x, y] = Mathf.Min(frozen[x, y], v);
            }
    }

    void OnDrawGizmos()
    {
        if (startClearing == null) return;
        Gizmos.color = Color.cyan;
        Vector3 c = startClearing.position;
        float r = startClearing.lossyScale.x * 0.5f;
        Vector3 prev = c + new Vector3(r, 0f, 0f);
        for (int i = 1; i <= 64; i++)
        {
            float a = i / 64f * Mathf.PI * 2f;
            Vector3 next = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }

    void Redraw()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                byte a = smoothEdges
                    ? (byte)Mathf.RoundToInt(Mathf.Clamp01(frozen[x, y]) * 255f)
                    : (frozen[x, y] > solidThreshold ? (byte)255 : (byte)0);
                pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        dirty = false;
    }
}
