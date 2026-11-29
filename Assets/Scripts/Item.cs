using System.Collections.Generic;
using UnityEngine;

public enum ItemType
{
    Fuel,
    LanternPart,
    LanternUpgrade,
    StaffPart,
    Staff,
    MapFragment,
    Map
}

[RequireComponent(typeof(MeshRenderer))]
public class Item : MonoBehaviour
{
    public static readonly List<Item> All = new List<Item>();

    public IceGrid ice;
    public Material ghostMaterial;
    public float ghostPadding = 1.8f;

    [Header("Item")]
    public ItemType type = ItemType.Fuel;
    public string displayName;
    public float fuelAmount = 30f;

    public string DisplayName => string.IsNullOrEmpty(displayName) ? Prettify(name) : displayName;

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
        switch (type)
        {
            case ItemType.Fuel:
                if (fuelAmount <= 0f) return false;
                player.AddFuel(fuelAmount);
                return true;

            case ItemType.LanternUpgrade:
                return player.UpgradeLantern();

            default:
                return false;
        }
    }

    static string Prettify(string raw)
    {
        string text = raw.Replace("(Clone)", "").Replace("_", " ").Trim();
        var result = new System.Text.StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            if (i > 0 && char.IsUpper(text[i]) && char.IsLower(text[i - 1])) result.Append(' ');
            result.Append(text[i]);
        }
        return result.ToString();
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
