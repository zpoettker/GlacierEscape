using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class IceGrid : MonoBehaviour
{
    [Header("Grid")]
    public int width = 160;
    public int height = 90;
    [Tooltip("Radius of the circular map in world units, from this object's position. Ice outside the circle can't be melted or walked into.")]
    public float mapRadius = 27f;

    [Tooltip("Cells below this value count as open floor")]
    [Range(0.05f, 0.95f)] public float solidThreshold = 0.5f;

    [Tooltip("Pause before the first layer melts, in seconds, after ice comes into range. 0 = melts right away.")]
    public float firstLayerDelay = 0.3f;
    [Tooltip("Seconds between layers. Each tick, one layer of cells (one cell thick) melts away, starting with the ice nearest the player. Bigger = slower. The first layer waits for First Layer Delay.")]
    public float secondsPerLayer = 0.15f;

    [Tooltip("Loose pieces of ice smaller than this many cells, cut off from the rest of the ice, melt away on their own. 0 turns this off.")]
    public int smallPieceCells = 20;

    [Tooltip("OFF: hard, blocky grid cells (easy to see what is melting). ON: smooth, rounded edges.")]
    public bool smoothEdges = false;

    [Header("Starting Clearing")]
    [Tooltip("Empty object in the Hierarchy. Its position is the center of an ice-free opening at the start, and its X scale is the opening's diameter.")]
    public Transform startClearing;

    float[,] frozen;
    float[,] hardness;
    bool[,] inMapCell;
    Texture2D tex;
    Color32[] pixels;
    bool dirty;

    public float CellSize => transform.lossyScale.x / width;

    public Vector2 MapCenter => new Vector2(transform.position.x, transform.position.z);

    public float MapRadius => Mathf.Min(mapRadius, Mathf.Min(width, height) * CellSize * 0.5f);

    public bool InsideMap(Vector2 point) => (point - MapCenter).sqrMagnitude <= MapRadius * MapRadius;

    bool CellInMap(int x, int y)
    {
        return inMapCell[x, y];
    }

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
        inMapCell = new bool[width, height];
        pixels = new Color32[width * height];

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                frozen[x, y] = 1f;
                inMapCell[x, y] = InsideMap(Origin + new Vector2(x + 0.5f, y + 0.5f) * CellSize);

                hardness[x, y] = Mathf.Lerp(1f, 3f, 1f - (float)y / height);
            }

        Shader.SetGlobalVector("_MapInfo", new Vector4(MapCenter.x, MapCenter.y, MapRadius - CellSize * 0.5f, width * CellSize));

        if (startClearing != null) ClearAround(startClearing);

        tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = smoothEdges ? FilterMode.Bilinear : FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        var mat = GetComponent<MeshRenderer>().material;
        mat.mainTexture = tex;
        if (mat.HasProperty("_Threshold")) mat.SetFloat("_Threshold", solidThreshold);
        if (mat.HasProperty("_ColorA") && mat.HasProperty("_ColorB"))
        {
            Shader.SetGlobalColor("_WallColorA", mat.GetColor("_ColorA"));
            Shader.SetGlobalColor("_WallColorB", mat.GetColor("_ColorB"));
        }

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
                if (d >= rCells + 0.5f || !CellInMap(x, y)) continue;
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
                if (d > layerEdge || d >= rCells + 0.5f || !CellInMap(x, y)) continue;

                float floor = FloorValue(d, rCells);
                if (frozen[x, y] <= floor) continue;

                frozen[x, y] = floor;
                dirty = true;
            }

        RemoveSmallPieces(minX, maxX, minY, maxY);
    }

    static float FloorValue(float distCells, float rCells)
    {
        return Mathf.Clamp01(distCells - rCells + 0.5f);
    }

    public bool RaycastSolid(Vector2 from, Vector2 direction, float maxDistance, out Vector2 hit)
    {
        float step = CellSize * 0.5f;
        direction = direction.normalized;

        for (float distance = 0f; distance <= maxDistance; distance += step)
        {
            Vector2 point = from + direction * distance;
            if (!IsSolid(point)) continue;

            hit = point;
            return true;
        }

        hit = from + direction * maxDistance;
        return false;
    }

    float beamBudget;
    readonly System.Collections.Generic.List<Vector3Int> beamCells = new System.Collections.Generic.List<Vector3Int>();

    public void BeamMelt(Vector2 point, float radius, float cellsPerSecond, float dt)
    {
        float cell = CellSize;
        Vector2 local = (point - Origin) / cell;
        float rCells = radius / cell;
        int minX = Mathf.Max(0, Mathf.FloorToInt(local.x - rCells));
        int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(local.x + rCells));
        int minY = Mathf.Max(0, Mathf.FloorToInt(local.y - rCells));
        int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(local.y + rCells));

        beamCells.Clear();
        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                if (!CellInMap(x, y) || frozen[x, y] <= solidThreshold) continue;
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), local);
                if (d > rCells) continue;
                beamCells.Add(new Vector3Int(x, y, Mathf.RoundToInt(d * 1000f)));
            }

        if (beamCells.Count == 0)
        {
            beamBudget = 0f;
            return;
        }

        beamCells.Sort((a, b) => a.z.CompareTo(b.z));

        beamBudget += cellsPerSecond * dt;
        int count = Mathf.Min(Mathf.FloorToInt(beamBudget), beamCells.Count);
        beamBudget -= Mathf.FloorToInt(beamBudget);
        if (count <= 0) return;

        for (int i = 0; i < count; i++) frozen[beamCells[i].x, beamCells[i].y] = 0f;
        dirty = true;
        RemoveSmallPieces(minX, maxX, minY, maxY);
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

        bool changed = false;
        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), local);
                if (d > rCells || frozen[x, y] <= 0f || !CellInMap(x, y)) continue;
                frozen[x, y] = 0f;
                dirty = true;
                changed = true;
            }

        if (changed) RemoveSmallPieces(minX, maxX, minY, maxY);
    }

    void RemoveSmallPieces(int minX, int maxX, int minY, int maxY)
    {
        if (smallPieceCells <= 0) return;

        const int margin = 8;
        minX = Mathf.Max(0, minX - margin);
        minY = Mathf.Max(0, minY - margin);
        maxX = Mathf.Min(width - 1, maxX + margin);
        maxY = Mathf.Min(height - 1, maxY + margin);

        int w = maxX - minX + 1;
        int h = maxY - minY + 1;
        var visited = new bool[w * h];
        var piece = new System.Collections.Generic.List<int>();
        var pending = new System.Collections.Generic.Stack<int>();

        for (int sx = minX; sx <= maxX; sx++)
            for (int sy = minY; sy <= maxY; sy++)
            {
                int start = (sx - minX) * h + (sy - minY);
                if (visited[start] || frozen[sx, sy] <= solidThreshold) continue;

                piece.Clear();
                bool connected = false;
                visited[start] = true;
                pending.Push(start);

                while (pending.Count > 0)
                {
                    int index = pending.Pop();
                    int x = minX + index / h;
                    int y = minY + index % h;
                    piece.Add(index);

                    if (x == minX || x == maxX || y == minY || y == maxY || !CellInMap(x, y)) connected = true;

                    TryVisit(x + 1, y, minX, maxX, minY, maxY, h, visited, pending);
                    TryVisit(x - 1, y, minX, maxX, minY, maxY, h, visited, pending);
                    TryVisit(x, y + 1, minX, maxX, minY, maxY, h, visited, pending);
                    TryVisit(x, y - 1, minX, maxX, minY, maxY, h, visited, pending);
                }

                if (connected || piece.Count > smallPieceCells) continue;

                foreach (int index in piece) frozen[minX + index / h, minY + index % h] = 0f;
                dirty = true;
            }
    }

    void TryVisit(int x, int y, int minX, int maxX, int minY, int maxY, int h,
                  bool[] visited, System.Collections.Generic.Stack<int> pending)
    {
        if (x < minX || x > maxX || y < minY || y > maxY) return;
        int index = (x - minX) * h + (y - minY);
        if (visited[index] || frozen[x, y] <= solidThreshold) return;
        visited[index] = true;
        pending.Push(index);
    }

    public bool IsSolid(Vector2 worldPos)
    {
        if (!InsideMap(worldPos)) return true;
        return CellSolid(worldPos);
    }

    public bool IsSolidIgnoringEdge(Vector2 worldPos)
    {
        if (!InsideMap(worldPos)) return false;
        return CellSolid(worldPos);
    }

    bool CellSolid(Vector2 worldPos)
    {
        Vector2 local = (worldPos - Origin) / CellSize;
        int x = Mathf.FloorToInt(local.x);
        int y = Mathf.FloorToInt(local.y);
        if (x < 0 || y < 0 || x >= width || y >= height) return true;
        return frozen[x, y] > solidThreshold;
    }

    void ClearAround(Transform clearing)
    {
        ClearCircle(new Vector2(clearing.position.x, clearing.position.z), clearing.lossyScale.x * 0.5f);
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
        Gizmos.color = Color.white;
        DrawCircle(new Vector3(transform.position.x, transform.position.y, transform.position.z), MapRadius);

        if (startClearing == null) return;
        Gizmos.color = Color.cyan;
        DrawCircle(startClearing.position, startClearing.lossyScale.x * 0.5f);
    }

    static void DrawCircle(Vector3 center, float radius)
    {
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= 96; i++)
        {
            float a = i / 96f * Mathf.PI * 2f;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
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
                if (!inMapCell[x, y]) a = 0;
                pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        dirty = false;
    }
}
