using UnityEngine;
using UnityEngine.InputSystem;

// title screen over the first room when you hit play. game is frozen behind it till you start
// looks like one of those pool rules signs on the fence
// makes itself when the scene loads, so it doesn't need to be in the scene
public class TitleMenu : MonoBehaviour
{
    private FloatGuy guy;
    private Splasher splasher;
    private Lifeguard lifeguard;

    // same blue as the 3 FT writing, same red as the lifeguards
    private static readonly Color Navy = new Color(0.1f, 0.25f, 0.6f);
    private static readonly Color Red = new Color(0.85f, 0.15f, 0.15f);
    private static readonly Color Board = new Color(0.97f, 0.96f, 0.92f);

    private string[] rules =
    {
        "ONE LAP PER PERSON.",
        "WASD TO SWIM. STROKES TIRE YOU OUT.",
        "AIM WITH THE MOUSE. SPACE TO SPLASH.",
        "NO CUTTING. NO SPLASHING.",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (FindFirstObjectByType<FloatGuy>() == null) return; // not the river scene
        new GameObject("Title Menu").AddComponent<TitleMenu>();
    }

    void Start()
    {
        guy = FindFirstObjectByType<FloatGuy>();
        splasher = FindFirstObjectByType<Splasher>();
        lifeguard = FindFirstObjectByType<Lifeguard>();

        // freeze everything and keep him from swimming or splashing behind the menu
        // lifeguard too, or his speech bubble shows through. he starts talking once you get in
        Time.timeScale = 0f;
        guy.enabled = false;
        splasher.enabled = false;
        if (lifeguard != null) lifeguard.enabled = false;
    }

    void Update()
    {
        if (Keyboard.current.enterKey.wasPressedThisFrame) Begin();
    }

    void Begin()
    {
        Time.timeScale = 1f;
        guy.enabled = true;
        splasher.enabled = true;
        if (lifeguard != null) lifeguard.enabled = true;
        Destroy(gameObject);
    }

    void OnGUI()
    {
        GUI.depth = -10; // on top of the hearts and stuff

        // dim the pool a little
        Box(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0.05f, 0.1f, 0.4f));

        // the sign. navy edge, red band at the top with the name in it
        float width = 580f;
        float height = 400f;
        Rect sign = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
        Box(new Rect(sign.x + 8f, sign.y + 8f, width, height), new Color(0f, 0f, 0f, 0.3f)); // shadow
        Box(sign, Navy);
        Rect inside = new Rect(sign.x + 6f, sign.y + 6f, width - 12f, height - 12f);
        Box(inside, Board);
        Rect band = new Rect(inside.x, inside.y, inside.width, 86f);
        Box(band, Red);
        GUI.Label(band, "LAZY RIVER", Text(52, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter));

        float y = band.yMax + 18f;
        GUI.Label(new Rect(inside.x, y, inside.width, 24f), "POOL RULES", Text(18, FontStyle.Bold, Navy, TextAnchor.MiddleCenter));
        y += 34f;

        // numbered like the real thing
        for (int i = 0; i < rules.Length; i++)
        {
            GUI.Label(new Rect(inside.x + 40f, y, 30f, 26f), (i + 1) + ".", Text(18, FontStyle.Bold, Red, TextAnchor.MiddleLeft));
            GUI.Label(new Rect(inside.x + 70f, y, inside.width - 100f, 26f), rules[i], Text(18, FontStyle.Bold, Navy, TextAnchor.MiddleLeft));
            y += 30f;
        }

        // flat button, lighter when the mouse is on it
        Rect button = new Rect(inside.center.x - 110f, inside.yMax - 74f, 220f, 50f);
        bool over = button.Contains(Event.current.mousePosition);
        Box(button, over ? new Color(0.18f, 0.38f, 0.8f) : Navy);
        GUI.Label(button, "ENTER POOL", Text(22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter));
        if (Event.current.type == EventType.MouseDown && over) Begin();
    }

    void Box(Rect area, Color colour)
    {
        GUI.color = colour;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    GUIStyle Text(int size, FontStyle look, Color colour, TextAnchor anchor)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.fontStyle = look;
        style.alignment = anchor;
        // same colour no matter what the mouse is doing, unity's label changes it on hover otherwise
        style.normal.textColor = colour;
        style.hover.textColor = colour;
        style.active.textColor = colour;
        style.focused.textColor = colour;
        return style;
    }
}
