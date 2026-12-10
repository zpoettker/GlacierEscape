using UnityEngine;
using UnityEngine.SceneManagement;

public class GameTimer : MonoBehaviour
{
    public float startSeconds = 600f;
    public bool startAutomatically = true;
    public float warningSeconds = 60f;
    public float referenceHeight = 540f;

    const string BestKey = "BestEscapeSeconds";

    bool newRecord;

    public static bool HasBest => PlayerPrefs.HasKey(BestKey);
    public static float BestTime => PlayerPrefs.GetFloat(BestKey);

    public static string FormatTime(float seconds)
    {
        int tenths = Mathf.RoundToInt(seconds * 10f);
        return (tenths / 600) + ":" + ((tenths / 10) % 60).ToString("00") + "." + (tenths % 10);
    }

    public float Remaining { get; private set; }
    public bool Running { get; private set; }
    public bool Lost { get; private set; }
    public bool Won { get; private set; }

    PlayerSpeech speech;
    string loseHeading = "You froze.";
    string loseMessage = "The cold got to you before you found a way out.";
    bool warned;
    Texture2D buttonNormal;
    Texture2D buttonHover;
    Texture2D buttonActive;

    void Awake()
    {
        Time.timeScale = 1f;
        Remaining = startSeconds;
        Running = startAutomatically;
    }

    void Start()
    {
        speech = FindObjectOfType<PlayerSpeech>();
    }

    void Update()
    {
        if (Lost || Won) return;
        if (!Running) return;

        Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);

        if (!warned && Remaining <= warningSeconds)
        {
            warned = true;
            if (speech != null) speech.SayTimeLow();
        }

        if (Remaining <= 0f) Lose();
    }

    public void Begin()
    {
        Running = true;
    }

    public void Stop()
    {
        Running = false;
    }

    void Lose()
    {
        Lost = true;
        EndRun();
    }

    public void Caught(string heading, string message)
    {
        if (Lost || Won) return;
        loseHeading = heading;
        loseMessage = message;
        Lose();
    }

    public void Win()
    {
        if (Lost || Won) return;
        Won = true;
        if (Running) RecordTime();
        EndRun();
    }

    void RecordTime()
    {
        float elapsed = startSeconds - Remaining;
        if (HasBest && elapsed >= BestTime) return;

        newRecord = true;
        PlayerPrefs.SetFloat(BestKey, elapsed);
        PlayerPrefs.Save();
    }

    void EndRun()
    {
        Running = false;

        DisableIfFound<PlayerMelter>();
        DisableIfFound<Pickaxe>();
        DisableIfFound<FireStaff>();
        DisableIfFound<Inventory>();
        Time.timeScale = 0f;
    }

    static void DisableIfFound<T>() where T : MonoBehaviour
    {
        T found = FindObjectOfType<T>();
        if (found != null) found.enabled = false;
    }

    void Restart()
    {
        StartMenu.SkipOnce = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        float scale = Screen.height / referenceHeight;
        float width = Screen.width / scale;
        float height = referenceHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        DrawClock(width);
        if (!Lost && !Won) DrawExitButton(width);
        if (Lost)
            DrawEndScreen(width, height, loseHeading, loseMessage, "Try again");
        if (Won)
        {
            string time = FormatTime(startSeconds - Remaining);
            DrawEndScreen(width, height, "You escaped!", "You made it to the surface in " + time + ".", "Play again");
            if (newRecord) DrawNewRecord(width, height);
        }

        GUI.matrix = Matrix4x4.identity;
    }

    void DrawClock(float width)
    {
        int seconds = Mathf.CeilToInt(Remaining);
        string text = (seconds / 60) + ":" + (seconds % 60).ToString("00");

        bool warning = Remaining <= warningSeconds;

        Rect pill = new Rect(width * 0.5f - 90f, 14f, 180f, 56f);
        GUI.color = new Color(0.04f, 0.05f, 0.14f, 0.7f);
        GUI.DrawTexture(pill, Texture2D.whiteTexture);

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 38,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = warning ? new Color(1f, 0.4f, 0.35f, 1f) : Color.white;

        GUI.color = Color.white;
        GUI.Label(pill, text, style);
    }

    void DrawNewRecord(float width, float height)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 34,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = new Color(1f, 0.85f, 0.35f, 1f);
        GUI.Label(new Rect(0f, height * 0.5f - 150f, width, 46f), "New Record!", style);
    }

    void DrawEndScreen(float width, float height, string heading, string message, string buttonLabel)
    {
        GUI.color = new Color(0.02f, 0.03f, 0.1f, 0.85f);
        GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 44,
            fontStyle = FontStyle.Bold
        };
        title.normal.textColor = new Color(0.78f, 0.86f, 1f, 1f);
        GUI.Label(new Rect(0f, height * 0.5f - 90f, width, 60f), heading, title);

        GUIStyle subtitle = new GUIStyle(title) { fontSize = 18, fontStyle = FontStyle.Normal };
        subtitle.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        GUI.Label(new Rect(0f, height * 0.5f - 30f, width, 30f), message, subtitle);

        GUIStyle button = BlueButton(20);

        if (GUI.Button(new Rect(width * 0.5f - 110f, height * 0.5f + 30f, 220f, 46f), buttonLabel, button))
            Restart();
    }

    GUIStyle BlueButton(int fontSize)
    {
        if (buttonNormal == null)
        {
            buttonNormal = Solid(new Color(0.18f, 0.44f, 0.84f, 1f));
            buttonHover = Solid(new Color(0.29f, 0.53f, 0.93f, 1f));
            buttonActive = Solid(new Color(0.14f, 0.34f, 0.68f, 1f));
        }

        GUIStyle button = new GUIStyle(GUI.skin.button)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            border = new RectOffset(0, 0, 0, 0)
        };
        button.normal.background = buttonNormal;
        button.hover.background = buttonHover;
        button.active.background = buttonActive;
        button.normal.textColor = Color.white;
        button.hover.textColor = Color.white;
        button.active.textColor = Color.white;
        return button;
    }

    void DrawExitButton(float width)
    {
        if (StartMenu.IsOpen || MapViewer.IsOpen) return;
        if (FindObjectOfType<Tutorial>() != null) return;

        GUI.color = Color.white;
        if (!GUI.Button(new Rect(width - 116f, 18f, 96f, 38f), "Exit", BlueButton(18))) return;

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static Texture2D Solid(Color color)
    {
        var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}
