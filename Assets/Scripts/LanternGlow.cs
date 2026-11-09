using UnityEngine;

/// <summary>
/// Put this on the lantern disk (a flattened Cylinder, or a Quad, child of the Player). It gives the disk a cartoon
/// glow texture: a soft warm fill with a brighter rim at the edge. It does not move or
/// resize anything; the disk's size is controlled in the editor and sets the melt radius.
/// </summary>
[RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
public class LanternGlow : MonoBehaviour
{
    public Color glowColor = new Color(1f, 0.65f, 0.25f, 1f);
    [Tooltip("Opacity at the center")]
    [Range(0f, 1f)] public float centerAlpha = 0.08f;
    [Tooltip("Opacity just inside the rim")]
    [Range(0f, 1f)] public float innerAlpha = 0.28f;
    [Tooltip("Opacity of the bright rim band")]
    [Range(0f, 1f)] public float rimAlpha = 0.85f;
    [Tooltip("Where the rim starts, as a fraction of the radius (0.84 = outer 16%)")]
    [Range(0.5f, 0.98f)] public float rimStart = 0.84f;
    [Tooltip("Outer edge softness (small = crisp cartoon edge)")]
    [Range(0.005f, 0.2f)] public float edgeSoftness = 0.04f;
    [Tooltip("Brightness steps in the fill. 0 = smooth, 3-4 = cel-shaded look")]
    [Range(0, 8)] public int bands = 0;

    const int Size = 256;
    Texture2D tex;

    void Awake()
    {
        ProjectUVsFromAbove();
        BuildTexture();
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = tex;
        var mr = GetComponent<MeshRenderer>();
        mr.material = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    // Unity's built-in cylinder has awkward cap UVs. Re-project every vertex from above
    // (x, z -> 0..1) so the glow texture maps cleanly onto the top face.
    void ProjectUVsFromAbove()
    {
        var mf = GetComponent<MeshFilter>();
        Mesh mesh = mf.mesh; // instance copy, so the shared built-in mesh is not changed
        var v = mesh.vertices;
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
            uv[i] = new Vector2(v[i].x + 0.5f, v[i].z + 0.5f);
        mesh.uv = uv;
    }

    void BuildTexture()
    {
        tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        var px = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // Normalized distance: 0 at center, 1 at the disk edge.
                float dx = (x + 0.5f) / Size * 2f - 1f;
                float dy = (y + 0.5f) / Size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                float a = 0f;
                if (r < 1f)
                {
                    float fill = Mathf.Lerp(centerAlpha, innerAlpha, Mathf.SmoothStep(0f, 1f, r / rimStart));
                    if (bands > 0) fill = Mathf.Floor(fill * bands + 0.5f) / bands;

                    float rimIn = Mathf.SmoothStep(rimStart, rimStart + (1f - rimStart) * 0.5f, r);
                    a = Mathf.Lerp(fill, rimAlpha, rimIn);
                    a *= 1f - Mathf.SmoothStep(1f - edgeSoftness, 1f, r);
                }

                px[y * Size + x] = new Color(glowColor.r, glowColor.g, glowColor.b, a);
            }

        tex.SetPixels(px);
        tex.Apply();
    }
}
