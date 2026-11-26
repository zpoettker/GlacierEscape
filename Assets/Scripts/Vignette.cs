using UnityEngine;

[RequireComponent(typeof(Camera))]
public class Vignette : MonoBehaviour
{
    public Material material;
    public PlayerMelter player;
    [Tooltip("Seconds for the screen to darken when the fuel runs out. 0 = instant.")]
    public float darkenTime = 0f;

    Camera cam;
    float outAmount;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Update()
    {
        if (player == null) return;
        float target = player.LanternOn ? 0f : 1f;
        float step = darkenTime <= 0f ? 1f : Time.deltaTime / darkenTime;
        outAmount = Mathf.MoveTowards(outAmount, target, step);
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Vector3 center = player != null
            ? cam.WorldToViewportPoint(player.transform.position)
            : new Vector3(0.5f, 0.5f, 0f);

        material.SetVector("_Center", new Vector4(center.x, center.y, 0f, 0f));
        material.SetFloat("_Aspect", cam.aspect);
        material.SetFloat("_Out", outAmount);
        Graphics.Blit(source, destination, material);
    }
}
