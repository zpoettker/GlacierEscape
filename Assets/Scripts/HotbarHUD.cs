using UnityEngine;

public class HotbarHUD : MonoBehaviour
{
    public Inventory inventory;
    public float slotSize = 56f;
    public float gap = 6f;
    public float margin = 20f;
    [Tooltip("The HUD is laid out for a screen this tall, then scaled to fit the real screen")]
    public float referenceHeight = 540f;

    static readonly Color SlotColor = new Color(0.04f, 0.05f, 0.14f, 0.9f);
    static readonly Color SelectedColor = new Color(1f, 0.85f, 0.45f, 1f);

    void Start()
    {
        if (inventory == null) inventory = FindObjectOfType<Inventory>();
    }

    void OnGUI()
    {
        if (inventory == null || inventory.Slots == null) return;

        float scale = Screen.height / referenceHeight;
        float width = Screen.width / scale;
        float height = referenceHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        int count = inventory.Slots.Length;
        float totalWidth = count * slotSize + (count - 1) * gap;
        float x0 = width - margin - totalWidth;
        float y0 = height - margin - slotSize;

        for (int i = 0; i < count; i++)
        {
            Rect slot = new Rect(x0 + i * (slotSize + gap), y0, slotSize, slotSize);

            if (i == inventory.Selected)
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
                GUI.DrawTexture(icon, item.IconTexture != null ? item.IconTexture : Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
            GUI.Label(new Rect(slot.x + 5, slot.y + 2, 20, 18), (i + 1).ToString());
        }

        GUI.color = Color.white;

        GUIStyle hint = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleRight,
            wordWrap = false,
            fontSize = 12
        };
        hint.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
        GUI.Label(new Rect(width - margin - 320f, y0 - 28f, 320f, 22f), "E use   Q drop   1-5 select", hint);

        if (inventory.Nearby != null)
        {
            GUIStyle prompt = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };
            string text = inventory.HasSpace ? "F  pick up" : "Hotbar full";
            GUI.Label(new Rect(width * 0.5f - 120f, height - 100f, 240f, 30f), text, prompt);
        }

        GUI.matrix = Matrix4x4.identity;
    }
}
