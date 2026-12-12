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

    public GameObject backpackPrefab;
    public float backpackMinDistance = 1.5f;
    public float backpackMaxDistance = 4f;
    public GameObject companionPrefab;
    public float companionMinDistance = 1.5f;
    public float companionMaxDistance = 4f;
    public GameObject heatLampPrefab;
    public int heatLampCount = 10;
    public GameObject snailPrefab;
    public int snailCount = 1;
    public float snailNearest = 2.5f;
    public float snailFarthest = 5f;

    const int MaxTries = 500;

    void Start()
    {
        if (ice == null) ice = FindObjectOfType<IceGrid>();
        if (ice == null || entries == null) return;
        if (useSeed) Random.InitState(seed);

        var placed = new System.Collections.Generic.List<Vector2>();
        float y = ice.transform.position.y;

        SpawnNearStart(backpackPrefab, backpackMinDistance, backpackMaxDistance, placed, y);
        SpawnNearStart(companionPrefab, companionMinDistance, companionMaxDistance, placed, y);
        for (int n = 0; n < snailCount; n++) SpawnNearStart(snailPrefab, snailNearest, snailFarthest, placed, y);
        SpawnAcrossMap(heatLampPrefab, heatLampCount, placed, y);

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

    GameObject FindEntry(ItemType type)
    {
        if (entries == null) return null;

        foreach (Entry entry in entries)
        {
            if (entry.prefab == null) continue;
            Item item = entry.prefab.GetComponent<Item>();
            if (item != null && item.type == type) return entry.prefab;
        }
        return null;
    }

    public void SpawnForTutorial()
    {
        GameObject prefab = FindEntry(ItemType.Fuel);
        if (ice == null || prefab == null) return;

        Transform start = ice.startClearing;
        Vector2 center = start != null ? new Vector2(start.position.x, start.position.z) : ice.MapCenter;
        float distance = (start != null ? start.lossyScale.x * 0.5f : 0f) + 1f;

        const int count = 6;
        for (int i = 0; i < count; i++)
        {
            float angle = i / (float)count * Mathf.PI * 2f;
            Vector2 spot = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            Instantiate(prefab, new Vector3(spot.x, ice.transform.position.y, spot.y), prefab.transform.rotation);
        }
    }

    public void SpawnTutorialParts()
    {
        GameObject prefab = FindEntry(ItemType.LanternPart);
        if (ice == null || prefab == null) return;

        Transform start = ice.startClearing;
        Vector2 center = start != null ? new Vector2(start.position.x, start.position.z) : ice.MapCenter;
        float clearing = start != null ? start.lossyScale.x * 0.5f : 0f;

        CraftingZone zone = FindObjectOfType<CraftingZone>();
        float ring = zone != null ? zone.radius : 1.5f;
        float distance = Mathf.Max(ring + 0.6f, (ring + clearing) * 0.5f);

        Vector2[] directions = { new Vector2(-1f, 0.35f), new Vector2(-1f, -0.35f) };
        foreach (Vector2 direction in directions)
        {
            Vector2 spot = center + direction.normalized * distance;
            Instantiate(prefab, new Vector3(spot.x, ice.transform.position.y, spot.y), prefab.transform.rotation);
        }
    }

    void SpawnNearStart(GameObject prefab, float minDistance, float maxDistance, System.Collections.Generic.List<Vector2> placed, float y)
    {
        if (prefab == null) return;

        Transform start = ice.startClearing;
        Vector2 center = start != null ? new Vector2(start.position.x, start.position.z) : ice.MapCenter;
        float edge = start != null ? start.lossyScale.x * 0.5f : 0f;

        for (int attempt = 0; attempt < MaxTries; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = edge + Random.Range(minDistance, maxDistance);
            Vector2 spot = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            if (!ice.IsSolid(spot)) continue;
            if (TooCloseToOthers(spot, placed)) continue;

            placed.Add(spot);
            Instantiate(prefab, new Vector3(spot.x, y, spot.y), prefab.transform.rotation);
            return;
        }
    }

    void SpawnAcrossMap(GameObject prefab, int count, System.Collections.Generic.List<Vector2> placed, float y)
    {
        if (prefab == null) return;

        for (int n = 0; n < count; n++)
        {
            if (!TryFindSpot(placed, out Vector2 spot)) return;

            placed.Add(spot);
            Instantiate(prefab, new Vector3(spot.x, y, spot.y), prefab.transform.rotation);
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
