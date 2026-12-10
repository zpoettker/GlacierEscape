using UnityEngine;

public class StartMenu : MonoBehaviour
{
    public static bool SkipOnce;
    public static bool IsOpen { get; private set; }

    public string title = "Glacier Escape";
    public string buttonLabel = "Start";
    public Color dimColor = new Color(0.02f, 0.03f, 0.1f, 0.85f);
    public Color titleColor = new Color(0.78f, 0.86f, 1f, 1f);
    public float referenceHeight = 540f;

    Texture2D buttonNormal;
    Texture2D buttonHover;
    Texture2D buttonActive;

    void Start()
    {
        if (SkipOnce)
        {
            SkipOnce = false;
            IsOpen = false;
            return;
        }

        IsOpen = true;
        Time.timeScale = 0f;
    }

    void OnDestroy()
    {
        IsOpen = false;
    }

    void Begin()
    {
        IsOpen = false;
        Time.timeScale = 1f;
    }

    void OnGUI()
    {
        if (!IsOpen) return;

        GUI.depth = -1000;

        float scale = Screen.height / referenceHeight;
        float width = Screen.width / scale;
        float height = referenceHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        GUI.color = dimColor;
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle heading = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 64,
            fontStyle = FontStyle.Bold
        };
        heading.normal.textColor = titleColor;
        GUI.Label(new Rect(0f, height * 0.5f - 110f, width, 90f), title, heading);

        if (buttonNormal == null)
        {
            buttonNormal = Solid(new Color(0.18f, 0.44f, 0.84f, 1f));
            buttonHover = Solid(new Color(0.29f, 0.53f, 0.93f, 1f));
            buttonActive = Solid(new Color(0.14f, 0.34f, 0.68f, 1f));
        }

        GUIStyle button = new GUIStyle(GUI.skin.button)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            border = new RectOffset(0, 0, 0, 0)
        };
        button.normal.background = buttonNormal;
        button.hover.background = buttonHover;
        button.active.background = buttonActive;
        button.normal.textColor = Color.white;
        button.hover.textColor = Color.white;
        button.active.textColor = Color.white;

        if (GUI.Button(new Rect(width * 0.5f - 110f, height * 0.5f + 10f, 220f, 52f), buttonLabel, button))
            Begin();

        if (GUI.Button(new Rect(width * 0.5f - 110f, height * 0.5f + 74f, 220f, 52f), "Tutorial", button))
        {
            Begin();
            gameObject.AddComponent<Tutorial>();
        }

        GUIStyle score = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 22,
            fontStyle = FontStyle.Bold
        };
        score.normal.textColor = new Color(1f, 0.85f, 0.35f, 1f);
        GUI.Label(new Rect(0f, height * 0.5f + 146f, width, 30f), "HIGHSCORE", score);

        score.fontSize = 18;
        score.fontStyle = FontStyle.Normal;
        score.normal.textColor = Color.white;
        string best = GameTimer.HasBest ? "Fastest escape: " + GameTimer.FormatTime(GameTimer.BestTime) : "No escapes yet";
        GUI.Label(new Rect(0f, height * 0.5f + 178f, width, 28f), best, score);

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
