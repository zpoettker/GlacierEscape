using UnityEngine;
using UnityEngine.SceneManagement;

public class Tutorial : MonoBehaviour
{
    static readonly string[] Steps =
    {
        "Move with WASD or the arrow keys.",
        "Walk out of the sun ring. Your lantern lights up and starts burning fuel.",
        "Walk up to the ice. The heat from your lantern melts it.",
        "Look at the fuel bar in the top left. Your lantern is burning fuel, so keep an eye on it.",
        "Black blurs in the ice are items. Melt one free and press F to pick it up. There are a few just inside the ice around you.",
        "You have picked up fuel that you can use to refuel your lantern. Press E to use it.",
        "To craft, stand in the sun ring, drop the parts at your feet and press C. Press this red button to spawn some parts you can craft.",
        "You crafted a lantern upgrade! You can press E to use it and upgrade your lantern.",
        "There are lots of different items you can craft and find in the ice to help you escape, like a fire staff, heat lamps, a backpack and a map.",
        "If your fuel runs out, click on the ice to chip it with your pickaxe until you find more.",
        "Escape by reaching a glowing exit in the outer wall before time runs out. And watch out for the snail. Good luck!"
    };

    const float slowBurnScale = 0.15f;
    const float fastBurnScale = 0.8f;
    const int FuelBarStep = 3;
    const float MinStepSeconds = 3.5f;

    float stepTime;

    float baseIdleBurn;
    float baseMeltBurn;
    const int CraftingStep = 6;
    const int PickaxeStep = 9;

    bool spawnedParts;
    bool drainedFuel;
    Texture2D actionNormal;
    Texture2D actionHover;

    int step;
    int heldAtStepStart;
    Vector3 positionAtStepStart;

    PlayerMelter player;
    Inventory inventory;
    IceGrid ice;

    Texture2D buttonNormal;
    Texture2D buttonHover;

    void Start()
    {
        player = FindObjectOfType<PlayerMelter>();
        inventory = FindObjectOfType<Inventory>();
        ice = FindObjectOfType<IceGrid>();

        PlayerSpeech speech = FindObjectOfType<PlayerSpeech>();
        if (speech != null) speech.Mute();

        if (player != null)
        {
            baseIdleBurn = player.idleBurn;
            baseMeltBurn = player.meltBurn;
            SetBurn(slowBurnScale);
        }

        GameTimer timer = FindObjectOfType<GameTimer>();
        if (timer != null) timer.Stop();

        foreach (Snail snail in FindObjectsOfType<Snail>()) Destroy(snail.gameObject);

        foreach (Item item in FindObjectsOfType<Item>()) Destroy(item.gameObject);

        ItemSpawner spawner = FindObjectOfType<ItemSpawner>();
        if (spawner != null) spawner.SpawnForTutorial();

        BeginStep();
    }

    void Update()
    {
        if (player != null)
        {
            player.FuelFrozen = step == CraftingStep;
            SetBurn(step < FuelBarStep ? slowBurnScale : fastBurnScale);
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (step == Steps.Length - 1) Leave();
            else Advance();
            return;
        }

        if (player == null || inventory == null) return;

        stepTime += Time.deltaTime;
        if (stepTime < MinStepSeconds) return;

        switch (step)
        {
            case 0:
                if (Vector3.Distance(player.transform.position, positionAtStepStart) > 2f) Advance();
                break;
            case 1:
                if (player.LanternOn) Advance();
                break;
            case 2:
                if (PastClearing()) Advance();
                break;
            case 4:
                if (HeldCount() > 0) Advance();
                break;
            case 5:
                if (HeldCount() < heldAtStepStart) Advance();
                break;
            case CraftingStep:
                if (HasUpgrade()) Advance();
                break;
            case CraftingStep + 1:
                if (player.LanternLevel > 0) Advance();
                break;
        }
    }

    void SetBurn(float scale)
    {
        player.idleBurn = baseIdleBurn * scale;
        player.meltBurn = baseMeltBurn * scale;
    }

    bool PastClearing()
    {
        if (ice == null || ice.startClearing == null) return false;

        Vector2 me = new Vector2(player.transform.position.x, player.transform.position.z);
        Vector2 center = new Vector2(ice.startClearing.position.x, ice.startClearing.position.z);
        return Vector2.Distance(me, center) > ice.startClearing.lossyScale.x * 0.5f + 0.5f;
    }

    bool HasUpgrade()
    {
        foreach (Item item in inventory.Slots)
            if (item != null && item.type == ItemType.LanternUpgrade) return true;
        foreach (Item item in Item.All)
            if (item.type == ItemType.LanternUpgrade) return true;
        return false;
    }

    int HeldCount()
    {
        int count = 0;
        foreach (Item item in inventory.Slots)
            if (item != null) count++;
        return count;
    }

    void Advance()
    {
        if (step >= Steps.Length - 1) return;
        step++;
        BeginStep();
    }

    void BeginStep()
    {
        stepTime = 0f;
        if (player != null) positionAtStepStart = player.transform.position;
        if (inventory != null && inventory.Slots != null) heldAtStepStart = HeldCount();
    }

    void Leave()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        float scale = Screen.height / 540f;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        Rect panel = new Rect(width * 0.5f - 250f, 80f, 500f, 116f);
        GUI.color = new Color(0.04f, 0.05f, 0.14f, 0.85f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle text = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontSize = 15
        };
        text.normal.textColor = Color.white;
        GUI.Label(new Rect(panel.x + 16f, panel.y + 6f, panel.width - 32f, 68f), Steps[step], text);

        GUIStyle counter = new GUIStyle(GUI.skin.label) { fontSize = 12 };
        counter.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
        GUI.Label(new Rect(panel.x + 12f, panel.yMax - 26f, 80f, 20f), (step + 1) + " / " + Steps.Length, counter);

        if (actionNormal == null)
        {
            actionNormal = Solid(new Color(0.78f, 0.2f, 0.18f, 1f));
            actionHover = Solid(new Color(0.9f, 0.3f, 0.26f, 1f));
        }

        if (buttonNormal == null)
        {
            buttonNormal = Solid(new Color(0.18f, 0.44f, 0.84f, 1f));
            buttonHover = Solid(new Color(0.29f, 0.53f, 0.93f, 1f));
        }

        GUIStyle button = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            border = new RectOffset(0, 0, 0, 0)
        };
        button.normal.background = buttonNormal;
        button.hover.background = buttonHover;
        button.active.background = buttonNormal;
        button.normal.textColor = Color.white;
        button.hover.textColor = Color.white;
        button.active.textColor = Color.white;

        GUIStyle action = new GUIStyle(button);
        action.normal.background = actionNormal;
        action.hover.background = actionHover;
        action.active.background = actionNormal;
        Rect actionRect = new Rect(panel.x + 70f, panel.yMax - 32f, 180f, 26f);

        if (step == CraftingStep && !spawnedParts && GUI.Button(actionRect, "Spawn Crafting Items", action))
        {
            spawnedParts = true;
            ItemSpawner spawner = FindObjectOfType<ItemSpawner>();
            if (spawner != null) spawner.SpawnTutorialParts();
        }

        if (step == PickaxeStep && !drainedFuel && GUI.Button(actionRect, "Run out of fuel", action))
        {
            drainedFuel = true;
            if (player != null) player.fuel = 0f;
        }

        bool last = step == Steps.Length - 1;
        if (GUI.Button(new Rect(panel.xMax - 232f, panel.yMax - 32f, 80f, 26f), "Exit", button)) Leave();
        if (GUI.Button(new Rect(panel.xMax - 142f, panel.yMax - 32f, 130f, 26f), last ? "Finish (Space)" : "Next (Space)", button))
        {
            if (last) Leave();
            else Advance();
        }

        GUI.matrix = Matrix4x4.identity;
    }

    static Texture2D Solid(Color color)
    {
        var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}
