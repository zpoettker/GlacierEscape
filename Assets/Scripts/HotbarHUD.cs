using UnityEngine;

public class HotbarHUD : MonoBehaviour
{
    public Inventory inventory;
    public CraftingZone craftingZone;
    public float slotSize = 56f;
    public float gap = 6f;
    public float margin = 20f;
    public float referenceHeight = 540f;

    static readonly Color SlotColor = new Color(0.04f, 0.05f, 0.14f, 0.9f);
    static readonly Color SelectedColor = new Color(1f, 0.85f, 0.45f, 1f);

    void Start()
    {
        if (inventory == null) inventory = FindObjectOfType<Inventory>();
        if (craftingZone == null) craftingZone = FindObjectOfType<CraftingZone>();
    }

    bool NextToWaitingSnail()
    {
        foreach (Snail snail in Snail.All)
        {
            if (!snail.Waiting) continue;

            Vector3 offset = snail.transform.position - inventory.transform.position;
            offset.y = 0f;
            if (offset.magnitude <= inventory.pickupRadius) return true;
        }
        return false;
    }

    string HeldName(Item item)
    {
        int needed = craftingZone != null ? craftingZone.NeededFor(item.type) : 0;
        return needed > 0 ? item.DisplayName + " (1/" + needed + ")" : item.DisplayName;
    }

    void OnGUI()
    {
        if (inventory == null || inventory.Slots == null) return;

        float scale = Screen.height / referenceHeight * 1.35f;
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        int count = inventory.Slots.Length;
        bool single = count == 1;
        float totalWidth = count * slotSize + (count - 1) * gap;
        float x0 = width - margin - totalWidth;
        float y0 = height - margin - slotSize;

        for (int i = 0; i < count; i++)
        {
            Rect slot = new Rect(x0 + i * (slotSize + gap), y0, slotSize, slotSize);

            if (!single && i == inventory.Selected)
            {
                GUI.color = SelectedColor;
                GUI.DrawTexture(new Rect(slot.x - 3, slot.y - 3, slot.width + 6, slot.height + 6), Texture2D.whiteTexture);
            }

            GUI.color = SlotColor;
            GUI.DrawTexture(slot, Texture2D.whiteTexture);

            Item item = inventory.Slots[i];
            if (item != null)
            {
                Rect icon = new Rect(slot.x + 8, slot.y + 8, slot.width - 16, slot.height - 16);
                GUI.color = item.IconColor;
                GUI.DrawTexture(icon, item.IconTexture != null ? item.IconTexture : Texture2D.whiteTexture, ScaleMode.ScaleToFit);
            }

            if (!single)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(slot.x + 5, slot.y + 2, 20, 18), (i + 1).ToString());
            }
        }

        GUI.color = Color.white;

        Item held = inventory.Slots[inventory.Selected];
        if (held != null)
        {
            GUIStyle name = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            name.normal.textColor = Color.white;
            GUI.Label(new Rect(width - margin - 260f, y0 - 26f, 260f, 22f), HeldName(held), name);
        }

        GUIStyle hint = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            wordWrap = false,
            fontSize = 12
        };
        hint.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
        string hintText = single ? "E use   Q drop" : "E use   Q drop   1-" + count + " select";
        GUI.Label(new Rect(width - margin - 320f, y0 - 48f, 320f, 22f), hintText, hint);

        if (inventory.Nearby != null)
        {
            GUIStyle prompt = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            string text = inventory.HasSpace || inventory.Nearby.type == ItemType.Backpack ? "F  pick up" : "Hotbar full";
            GUI.Label(new Rect(width * 0.5f - 160f, height - 100f, 320f, 30f), text, prompt);
        }

        if (inventory.Nearby == null && NextToWaitingSnail())
        {
            GUIStyle blocked = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            GUI.Label(new Rect(width * 0.5f - 160f, height - 100f, 320f, 30f), "Cannot pick this up", blocked);
        }

        if (craftingZone != null && craftingZone.ReadyName != null)
        {
            GUIStyle craft = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            craft.normal.textColor = SelectedColor;
            string key = craftingZone.craftKey.ToString();
            GUI.Label(new Rect(width * 0.5f - 160f, height - 130f, 320f, 30f), key + "  craft " + craftingZone.ReadyName, craft);
        }

        GUI.matrix = Matrix4x4.identity;
    }
}
