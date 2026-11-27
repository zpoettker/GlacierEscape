using UnityEngine;

[RequireComponent(typeof(PlayerMelter))]
public class Inventory : MonoBehaviour
{
    public int slotCount = 5;
    [Tooltip("How close a freed item has to be to pick it up with F")]
    public float pickupRadius = 0.8f;

    public Item[] Slots { get; private set; }
    public int Selected { get; private set; }
    public Item Nearby { get; private set; }
    public bool HasSpace => FirstEmpty() >= 0;

    PlayerMelter player;
    PlayerSpeech speech;

    void Awake()
    {
        player = GetComponent<PlayerMelter>();
        speech = GetComponent<PlayerSpeech>();
        Slots = new Item[slotCount];
    }

    void Update()
    {
        SelectSlot();
        FindNearby();

        if (MapViewer.IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.E)) UseSelected();
            return;
        }

        if (Input.GetKeyDown(KeyCode.F)) PickUp();
        if (Input.GetKeyDown(KeyCode.E)) UseSelected();
        if (Input.GetKeyDown(KeyCode.Q)) DropSelected();
    }

    void SelectSlot()
    {
        for (int i = 0; i < Mathf.Min(slotCount, 9); i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Selected = i;

        float scroll = Input.mouseScrollDelta.y;
        if (scroll > 0f) Selected = (Selected - 1 + slotCount) % slotCount;
        if (scroll < 0f) Selected = (Selected + 1) % slotCount;
    }

    void FindNearby()
    {
        Nearby = null;
        float best = pickupRadius;
        Vector2 me = new Vector2(transform.position.x, transform.position.z);

        foreach (Item item in Item.All)
        {
            if (!item.IsFreed) continue;
            float d = Vector2.Distance(me, new Vector2(item.transform.position.x, item.transform.position.z));
            if (d > best) continue;
            best = d;
            Nearby = item;
        }
    }

    int FirstEmpty()
    {
        for (int i = 0; i < Slots.Length; i++)
            if (Slots[i] == null) return i;
        return -1;
    }

    void PickUp()
    {
        if (Nearby == null) return;
        int slot = FirstEmpty();
        if (slot < 0)
        {
            if (speech != null) speech.SayHandsFull();
            return;
        }

        if (speech != null) speech.SayPickup(Nearby);
        Slots[slot] = Nearby;
        Selected = slot;
        Nearby.gameObject.SetActive(false);
        Nearby = null;
    }

    void UseSelected()
    {
        Item item = Slots[Selected];
        if (item == null) return;

        if (item.type == ItemType.Staff) return;

        if (item.type == ItemType.Map)
        {
            MapViewer viewer = FindObjectOfType<MapViewer>();
            if (viewer == null)
                Debug.LogWarning("There is no MapViewer in the scene. Add an empty object with the MapViewer script and assign the map image.");
            else
                viewer.Toggle();
            return;
        }

        if (!item.Use(player))
        {
            if (speech != null) speech.SayCannotUse();
            return;
        }

        if (speech != null) speech.SayUsed(item);
        Slots[Selected] = null;
        Destroy(item.gameObject);
    }

    void DropSelected()
    {
        Item item = Slots[Selected];
        if (item == null) return;

        Slots[Selected] = null;
        Vector3 p = item.transform.position;
        p.x = transform.position.x;
        p.z = transform.position.z;
        item.transform.position = p;
        item.gameObject.SetActive(true);
        if (speech != null) speech.SayDropped();
    }
}
