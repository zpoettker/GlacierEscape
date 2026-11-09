using UnityEngine;

/// <summary>Placeholder fuel bar drawn with OnGUI. Swap for real UI later.</summary>
public class FuelHUD : MonoBehaviour
{
    public PlayerMelter player;

    void OnGUI()
    {
        if (player == null) return;

        var back = new Rect(20, 20, 220, 22);
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(back, Texture2D.whiteTexture);

        float f = player.FuelFraction;
        GUI.color = Color.Lerp(new Color(0.9f, 0.2f, 0.1f), new Color(1f, 0.65f, 0.1f), f);
        GUI.DrawTexture(new Rect(back.x + 2, back.y + 2, (back.width - 4) * f, back.height - 4), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(new Rect(back.x, back.yMax + 2, 300, 22), player.LanternOn ? "Fuel" : "Out of fuel!");
    }
}
