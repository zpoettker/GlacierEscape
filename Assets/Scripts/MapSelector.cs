using UnityEngine;

public class MapSelector : MonoBehaviour
{
    [System.Serializable]
    public class Layout
    {
        public Texture mapImage;
        public float[] exitAngles;
    }

    public Layout map2 = new Layout { exitAngles = new[] { 45f, 315f } };
    public Layout map3 = new Layout { exitAngles = new[] { 78f, 12f } };
    [Range(0, 3)] public int forceMap = 0;

    public int Chosen { get; private set; }

    static int lastChosen;

    void Start()
    {
        Chosen = forceMap > 0 ? forceMap : PickMap();
        lastChosen = Chosen;
        if (Chosen == 1) return;

        Layout layout = Chosen == 2 ? map2 : map3;

        MoveExits(layout.exitAngles);

        MapViewer viewer = FindObjectOfType<MapViewer>();
        if (viewer != null && layout.mapImage != null) viewer.mapImage = layout.mapImage;
    }

    static int PickMap()
    {
        if (lastChosen == 0) return Random.Range(1, 4);

        int next = Random.Range(1, 3);
        return next >= lastChosen ? next + 1 : next;
    }

    void MoveExits(float[] angles)
    {
        IceGrid ice = FindObjectOfType<IceGrid>();
        if (ice == null || angles == null) return;

        ExitZone[] exits = FindObjectsOfType<ExitZone>();
        System.Array.Sort(exits, (a, b) => string.CompareOrdinal(a.name, b.name));

        for (int i = 0; i < exits.Length && i < angles.Length; i++)
        {
            float radians = angles[i] * Mathf.Deg2Rad;
            Vector2 spot = ice.MapCenter + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * ice.MapRadius;
            exits[i].transform.position = new Vector3(spot.x, exits[i].transform.position.y, spot.y);
        }
    }
}
