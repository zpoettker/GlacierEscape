using UnityEngine;

public class MapViewer : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [Tooltip("The map image to show")]
    public Texture mapImage;
    [Tooltip("How much of the screen the map fills (1 = all of it)")]
    [Range(0.5f, 1f)] public float screenFill = 0.94f;
    public Color dimColor = new Color(0f, 0f, 0f, 0.7f);

    GameTimer timer;

    void Awake()
    {
        IsOpen = false;
    }

    void Start()
    {
        timer = FindObjectOfType<GameTimer>();
    }

    void OnDestroy()
    {
        IsOpen = false;
    }

    void Update()
    {
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape)) IsOpen = false;
        if (timer != null && (timer.Lost || timer.Won)) IsOpen = false;
    }

    public void Toggle()
    {
        if (mapImage == null)
        {
            Debug.LogWarning("MapViewer has no Map Image assigned. Drag your map image into its Map Image field.", this);
            return;
        }

        IsOpen = !IsOpen;
    }

    void OnGUI()
    {
        if (!IsOpen || mapImage == null) return;

        GUI.color = dimColor;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

        GUI.color = Color.white;
        float width = Screen.width * screenFill;
        float height = Screen.height * screenFill;
        Rect area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        GUI.DrawTexture(area, mapImage, ScaleMode.ScaleToFit, true);

        GUIStyle hint = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Overflow,
            fontSize = 14
        };
        hint.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
        GUI.Label(new Rect(0f, Screen.height - 26f, Screen.width, 22f), "E  put away", hint);
    }
}
