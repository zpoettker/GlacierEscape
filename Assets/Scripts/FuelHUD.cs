using UnityEngine;

public class FuelHUD : MonoBehaviour
{
    public PlayerMelter player;

    void OnGUI()
    {
        if (player == null) return;

        float scale = Screen.height / 540f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        var back = new Rect(20, 20, 250, 26);
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(back, Texture2D.whiteTexture);

        float f = player.FuelFraction;
        GUI.color = Color.Lerp(new Color(0.9f, 0.2f, 0.1f), new Color(1f, 0.65f, 0.1f), f);
        GUI.DrawTexture(new Rect(back.x + 3, back.y + 3, (back.width - 6) * f, back.height - 6), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUIStyle label = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
        label.normal.textColor = Color.white;
        GUI.Label(new Rect(back.x, back.yMax + 1, 320, 28), player.HasFuel ? "Fuel" : "Out of fuel!", label);

        GUI.matrix = Matrix4x4.identity;
    }
}
