using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class Item : MonoBehaviour
{
    public static readonly List<Item> All = new List<Item>();

    public IceGrid ice;
    public Material ghostMaterial;
    [Tooltip("How much bigger the blurred ghost is than the item, so the blur has room to spread")]
    public float ghostPadding = 1.8f;

    [Header("Use")]
    [Tooltip("Fuel added to the lantern when this item is used. 0 means it does nothing when used.")]
    public float fuelAmount = 30f;

    public bool IsFreed { get; private set; }
    public Texture IconTexture => itemMaterial != null ? itemMaterial.mainTexture : null;
    public Color IconColor => itemMaterial != null ? itemMaterial.color : Color.white;

    GameObject ghost;
    Material itemMaterial;

    void Awake()
    {
        itemMaterial = GetComponent<MeshRenderer>().sharedMaterial;
    }

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Start()
    {
        if (ice == null) ice = FindObjectOfType<IceGrid>();
        CreateGhost();
        Refresh();
    }

    void Update()
    {
        if (!IsFreed) Refresh();
    }

    public bool Use(PlayerMelter player)
    {
        if (fuelAmount <= 0f) return false;
        player.AddFuel(fuelAmount);
        return true;
    }

    void Refresh()
    {
        if (ice == null) return;
        Vector2 ground = new Vector2(transform.position.x, transform.position.z);
        if (ice.IsSolid(ground)) return;

        IsFreed = true;
        if (ghost != null) ghost.SetActive(false);
    }

    void CreateGhost()
    {
        if (ghostMaterial == null)
        {
            Debug.LogWarning("Item has no Ghost Material, so it will be completely hidden in the ice.", this);
            return;
        }

        ghost = GameObject.CreatePrimitive(PrimitiveType.Quad);
        ghost.name = "Ghost";
        Destroy(ghost.GetComponent<Collider>());
        ghost.transform.SetParent(transform, false);
        ghost.transform.localScale = new Vector3(ghostPadding, ghostPadding, 1f);

        var material = new Material(ghostMaterial);
        material.mainTexture = itemMaterial.mainTexture;
        material.SetColor("_ItemColor", itemMaterial.color);
        material.SetFloat("_Pad", ghostPadding);

        var renderer = ghost.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
