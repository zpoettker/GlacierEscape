using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MapRing : MonoBehaviour
{
    public IceGrid ice;
    [Tooltip("How wide the wall is, going outward from the edge of the map. Make it wide enough to fill the screen beyond the edge.")]
    public float thickness = 20f;
    public int segments = 256;

    Mesh mesh;

    void OnEnable()
    {
        Build();
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && isActiveAndEnabled) Build();
        };
#endif
    }

    void OnDestroy()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }

    [ContextMenu("Rebuild Ring")]
    void Build()
    {
        if (ice == null) ice = FindObjectOfType<IceGrid>();
        if (ice == null) return;

        int count = Mathf.Max(16, segments);
        float inner = ice.MapRadius;
        float outer = inner + Mathf.Max(0.1f, thickness);
        Vector3 center = transform.InverseTransformPoint(new Vector3(ice.MapCenter.x, transform.position.y, ice.MapCenter.y));

        var vertices = new Vector3[count * 2];
        var normals = new Vector3[count * 2];
        for (int i = 0; i < count; i++)
        {
            float angle = i / (float)count * Mathf.PI * 2f;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            vertices[i * 2] = center + direction * inner;
            vertices[i * 2 + 1] = center + direction * outer;
            normals[i * 2] = Vector3.up;
            normals[i * 2 + 1] = Vector3.up;
        }

        var triangles = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            int i0 = i * 2, o0 = i * 2 + 1, i1 = next * 2, o1 = next * 2 + 1;
            triangles[i * 6] = i0;
            triangles[i * 6 + 1] = o1;
            triangles[i * 6 + 2] = o0;
            triangles[i * 6 + 3] = i0;
            triangles[i * 6 + 4] = i1;
            triangles[i * 6 + 5] = o1;
        }

        if (mesh == null) mesh = new Mesh { name = "MapRing", hideFlags = HideFlags.DontSave };
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
