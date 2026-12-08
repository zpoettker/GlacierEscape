using UnityEngine;

[RequireComponent(typeof(PlayerMelter))]
public class Inventory : MonoBehaviour
{
    public int startingSlots = 2;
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
        Slots = new Item[startingSlots];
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
        for (int i = 0; i < Mathf.Min(Slots.Length, 9); i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Selected = i;

        float scroll = Input.mouseScrollDelta.y;
        if (scroll > 0f) Selected = (Selected - 1 + Slots.Length) % Slots.Length;
        if (scroll < 0f) Selected = (Selected + 1) % Slots.Length;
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

    public bool TryTake(Item item)
    {
        if (item == null || Slots == null) return false;
        int slot = FirstEmpty();
        if (slot < 0) return false;

        Slots[slot] = item;
        SelectAfterPickup(item, slot);
        item.gameObject.SetActive(false);
        return true;
    }

    void PickUp()
    {
        if (Nearby == null) return;

        if (Nearby.type == ItemType.Backpack)
        {
            WearBackpack(Nearby);
            return;
        }

        int slot = FirstEmpty();
        if (slot < 0)
        {
            if (speech != null) speech.SayHandsFull();
            return;
        }

        if (speech != null) speech.SayPickup(Nearby);
        Slots[slot] = Nearby;
        SelectAfterPickup(Nearby, slot);
        Nearby.gameObject.SetActive(false);
        Nearby = null;
    }

    void WearBackpack(Item backpack)
    {
        Item[] bigger = Slots;
        System.Array.Resize(ref bigger, Slots.Length + 1);
        Slots = bigger;

        if (speech != null) speech.SayBackpack();
        Nearby = null;
        Destroy(backpack.gameObject);
    }

    void SelectAfterPickup(Item picked, int slot)
    {
        Item held = Slots[Selected];
        bool holdingStaff = held != null && held != picked && held.type == ItemType.Staff;
        if (holdingStaff && picked.type != ItemType.Fuel && picked.type != ItemType.HeatLamp) return;

        Selected = slot;
    }

    void SelectNextItem()
    {
        for (int i = 0; i < Slots.Length; i++)
        {
            if (Slots[i] == null || Slots[i].type != ItemType.Staff) continue;
            Selected = i;
            return;
        }

        for (int offset = 1; offset < Slots.Length; offset++)
        {
            int i = (Selected + offset) % Slots.Length;
            if (Slots[i] == null) continue;
            Selected = i;
            return;
        }
    }

    void UseSelected()
    {
        Item item = Slots[Selected];
        if (item == null) return;

        if (item.type == ItemType.Staff) return;

        if (item.type == ItemType.HeatLamp)
        {
            DropSelected();
            return;
        }

        if (item.type == ItemType.Map)
        {
            MapViewer viewer = FindObjectOfType<MapViewer>();
            if (viewer != null) viewer.Toggle();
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
        SelectNextItem();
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

        HeatLamp lamp = item.GetComponent<HeatLamp>();
        if (lamp != null) lamp.Place();

        if (speech != null) speech.SayDropped();
        SelectNextItem();
    }
}
