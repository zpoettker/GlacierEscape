using System.Collections.Generic;
using UnityEngine;

public class PlayerSpeech : MonoBehaviour
{
    [Header("Look")]
    public float showSeconds = 2.8f;
    public float fadeSeconds = 0.35f;
    public float heightAbovePlayer = 56f;
    public float maxWidth = 240f;
    public int fontSize = 14;
    public float referenceHeight = 540f;
    public Color textColor = new Color(1f, 0.93f, 0.72f, 1f);
    public Color highlightColor = new Color(0.04f, 0.05f, 0.14f, 0.6f);

    [Header("When it happens")]
    public float introDelay = 1f;
    [Range(0.05f, 0.9f)] public float lowFuelFraction = 0.25f;
    [Range(0f, 1f)] public float refuelRepeatChance = 0.15f;
    public float smallFuelMax = 25f;
    public float largeFuelMin = 50f;

    [Header("Lines (one is picked at random each time)")]
    public string[] intro = { "Ugh... everything hurts.", "Glad I packed my lantern!" };
    public string[] pickupFuelSmall = { "Only a little fuel, but every drop counts.", "Not much fuel in this one." };
    public string[] pickupFuel = { "Fuel! Finally.", "A decent amount of fuel." };
    public string[] pickupFuelLarge = { "A big canister! That's a lot of fuel.", "Wow, that's a lot of fuel." };
    public string[] pickupLanternPart = { "A piece of a lantern...", "I could upgrade my lantern with this." };
    public string[] pickupStaffPart = { "This looks like part of a staff.", "A staff part. I need more of these." };
    public string[] pickupMapFragment = { "A scrap of a map.", "Part of a map. There must be more." };
    public string[] pickupOther = { "Huh, what's this?" };
    public string[] backpack = { "A backpack! Now I can carry more.", "Someone's old backpack. More room for me." };
    public string[] snail = { "Is that a snail? Why is it coming this way?", "I don't like the look of that snail..." };
    public string[] pickupHeatLamp = { "A heat lamp! I can leave this running somewhere.", "This old heat lamp still works." };
    public string[] companion = { "OMG SO CUTE! I'm going to call you... Mr. Popper" };
    public string[] companionDied = { "MR. POPPER NOOO!!!" };
    public string[] pickupStaff = { "The fire staff! I can aim it with the mouse and hold the button to fire." };
    public string[] staffEmpty = { "The staff needs a moment to recharge." };
    public string[] usedFuel = { "Warm again.", "The light is back." };
    public string[] upgraded = { "It burns brighter!", "Much better." };
    public string[] cannotUse = { "I can't use that right now." };
    public string[] dropped = { "I'll set this down here." };
    public string[] handsFull = { "My hands are full." };
    public string[] crafted = { "That should do it.", "Nice. It fits together." };
    public string[] lowFuel = { "The light is getting dim...", "I'm running low on fuel." };
    public string[] timeLow = { "I'm running out of time...", "I can't feel my fingers. I have to hurry." };
    public string[] outOfFuel = { "It's going dark... time for the pickaxe.", "No more fuel. I'll have to dig by hand." };

    string current;
    float timer;
    float age;
    bool saidSmallFuel;
    bool saidMediumFuel;
    bool saidLargeFuel;
    bool saidRefuel;
    bool saidStaffEmpty;
    bool saidLowFuel;

    void Start()
    {
        if (introDelay >= 0f) StartCoroutine(PlayIntro());
    }

    System.Collections.IEnumerator PlayIntro()
    {
        yield return new WaitForSeconds(introDelay);

        if (intro == null) yield break;
        foreach (string line in intro)
        {
            Say(line);
            yield return new WaitForSeconds(showSeconds);
        }
    }

    void Update()
    {
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            age += Time.deltaTime;
        }
    }

    bool muted;

    public void Mute()
    {
        muted = true;
        current = null;
        timer = 0f;
    }

    public void Say(string line)
    {
        if (muted || string.IsNullOrEmpty(line)) return;
        current = line;
        timer = showSeconds + fadeSeconds;
        age = 0f;
    }

    void SayRandom(string[] lines)
    {
        if (lines == null || lines.Length == 0) return;
        Say(lines[Random.Range(0, lines.Length)]);
    }

    public void SayCannotUse() { SayRandom(cannotUse); }
    public void SayDropped() { SayRandom(dropped); }
    public void SayHandsFull() { SayRandom(handsFull); }
    public void SayCrafted() { SayRandom(crafted); }
    public void SayLowFuel()
    {
        if (saidLowFuel) return;
        saidLowFuel = true;
        SayRandom(lowFuel);
    }
    public void SayTimeLow() { SayRandom(timeLow); }
    public void SayOutOfFuel() { SayRandom(outOfFuel); }

    public void SayBackpack() { SayRandom(backpack); }

    public void SaySnail() { SayRandom(snail); }

    public void SayCompanion() { SayRandom(companion); }

    public void SayCompanionDied() { SayRandom(companionDied); }

    public void SayStaffEmpty()
    {
        if (saidStaffEmpty) return;
        saidStaffEmpty = true;
        SayRandom(staffEmpty);
    }

    public void SayPickup(Item item)
    {
        switch (item.type)
        {
            case ItemType.Fuel: SayFuelPickup(item); break;
            case ItemType.LanternPart: SayRandom(pickupLanternPart); break;
            case ItemType.StaffPart: SayRandom(pickupStaffPart); break;
            case ItemType.MapFragment: SayRandom(pickupMapFragment); break;
            case ItemType.Staff: SayRandom(pickupStaff); break;
            case ItemType.HeatLamp: SayRandom(pickupHeatLamp); break;
            default: SayRandom(pickupOther); break;
        }
    }

    void SayFuelPickup(Item item)
    {
        if (item.fuelAmount <= smallFuelMax)
        {
            if (saidSmallFuel) return;
            saidSmallFuel = true;
            SayRandom(pickupFuelSmall);
        }
        else if (item.fuelAmount >= largeFuelMin)
        {
            if (saidLargeFuel) return;
            saidLargeFuel = true;
            SayRandom(pickupFuelLarge);
        }
        else
        {
            if (saidMediumFuel) return;
            saidMediumFuel = true;
            SayRandom(pickupFuel);
        }
    }

    void SayRefuel()
    {
        if (!saidRefuel)
        {
            saidRefuel = true;
            SayRandom(usedFuel);
            return;
        }

        if (Random.value < refuelRepeatChance) SayRandom(usedFuel);
    }

    public void SayUsed(Item item)
    {
        switch (item.type)
        {
            case ItemType.Fuel: SayRefuel(); break;
            case ItemType.LanternUpgrade: SayRandom(upgraded); break;
        }
    }

    void OnGUI()
    {
        if (timer <= 0f || string.IsNullOrEmpty(current)) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 screen = cam.WorldToScreenPoint(transform.position);
        if (screen.z < 0f) return;

        float scale = Screen.height / referenceHeight;
        float viewWidth = Screen.width / scale;
        float x = screen.x / scale;
        float y = (Screen.height - screen.y) / scale - heightAbovePlayer;

        float alpha = Mathf.Min(1f, age / 0.15f, timer / Mathf.Max(fadeSeconds, 0.01f));

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };

        List<string> lines = Wrap(current, style, maxWidth);
        float lineHeight = style.CalcSize(new GUIContent("Ag")).y + 2f;

        float textWidth = 0f;
        foreach (string line in lines)
            textWidth = Mathf.Max(textWidth, style.CalcSize(new GUIContent(line)).x);
        textWidth += 4f;

        float textHeight = lineHeight * lines.Count;
        float padX = 12f;
        float padY = 7f;

        float pillWidth = textWidth + padX * 2f;
        float pillHeight = textHeight + padY * 2f;
        float pillX = Mathf.Clamp(x - pillWidth * 0.5f, 4f, Mathf.Max(4f, viewWidth - pillWidth - 4f));
        float pillY = Mathf.Max(4f, y - textHeight - padY);

        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        Color back = highlightColor;
        back.a *= alpha;
        GUI.color = back;
        GUI.DrawTexture(new Rect(pillX, pillY, pillWidth, pillHeight), Texture2D.whiteTexture);

        Color front = textColor;
        front.a *= alpha;
        style.normal.textColor = front;
        GUI.color = Color.white;

        for (int i = 0; i < lines.Count; i++)
        {
            Rect row = new Rect(pillX + padX, pillY + padY + i * lineHeight, textWidth, lineHeight);
            GUI.Label(row, lines[i], style);
        }

        GUI.matrix = Matrix4x4.identity;
    }

    static List<string> Wrap(string text, GUIStyle style, float maxWidth)
    {
        var lines = new List<string>();
        string line = "";

        foreach (string word in text.Split(' '))
        {
            string candidate = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && style.CalcSize(new GUIContent(candidate)).x > maxWidth)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = candidate;
            }
        }

        if (line.Length > 0) lines.Add(line);
        return lines;
    }
}
