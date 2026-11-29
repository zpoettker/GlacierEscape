using UnityEngine;

public class ItemSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public GameObject prefab;
        public int count = 4;
    }

    public IceGrid ice;
    public Entry[] entries;

    public float startMargin = 1.5f;
    public float minSpacing = 2f;
    public float edgeMargin = 1f;
    public bool useSeed;
    public int seed = 1;

    const int MaxTries = 500;

    void Start()
    {
        if (ice == null) ice = FindObjectOfType<IceGrid>();
        if (ice == null || entries == null) return;
        if (useSeed) Random.InitState(seed);

        var placed = new System.Collections.Generic.List<Vector2>();
        float y = ice.transform.position.y;

        foreach (Entry entry in entries)
        {
            if (entry.prefab == null) continue;

            for (int n = 0; n < entry.count; n++)
            {
                if (!TryFindSpot(placed, out Vector2 spot))
                {
                    break;
                }

                placed.Add(spot);
                Instantiate(entry.prefab, new Vector3(spot.x, y, spot.y), entry.prefab.transform.rotation);
            }
        }
    }

    bool TryFindSpot(System.Collections.Generic.List<Vector2> placed, out Vector2 spot)
    {
        Rect area = ice.GroundRect;
        area.xMin += edgeMargin;
        area.xMax -= edgeMargin;
        area.yMin += edgeMargin;
        area.yMax -= edgeMargin;

        for (int attempt = 0; attempt < MaxTries; attempt++)
        {
            spot = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));

            if (!ice.IsSolid(spot)) continue;
            if (Vector2.Distance(spot, ice.MapCenter) > ice.MapRadius - edgeMargin) continue;
            if (TooCloseToStart(spot)) continue;
            if (TooCloseToOthers(spot, placed)) continue;
            return true;
        }

        spot = Vector2.zero;
        return false;
    }

    bool TooCloseToStart(Vector2 spot)
    {
        Transform start = ice.startClearing;
        if (start == null) return false;

        Vector2 center = new Vector2(start.position.x, start.position.z);
        float radius = start.lossyScale.x * 0.5f + startMargin;
        return Vector2.Distance(spot, center) < radius;
    }

    bool TooCloseToOthers(Vector2 spot, System.Collections.Generic.List<Vector2> placed)
    {
        foreach (Vector2 other in placed)
            if (Vector2.Distance(spot, other) < minSpacing) return true;
        return false;
    }
}
