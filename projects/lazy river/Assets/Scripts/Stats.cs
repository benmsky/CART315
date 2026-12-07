using UnityEngine;

// little sign in the top right: laps done, people knocked out,
// and how long the line for the lazy river is now. the wait only ever goes up,
// slowly while you play and a big jump every lap you steal. the line itself never changes
// makes itself when the scene loads, so it doesn't need to be in the scene
public class Stats : MonoBehaviour
{
    private static Stats instance;

    private int laps;
    private int knockedOut;
    private float waitMinutes = 20f;
    private float nextBump;   // seconds till the wait goes up again

    // same colours as the title sign
    private static readonly Color Navy = new Color(0.1f, 0.25f, 0.6f);
    private static readonly Color Red = new Color(0.85f, 0.15f, 0.15f);
    private static readonly Color Board = new Color(0.97f, 0.96f, 0.92f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (FindFirstObjectByType<FloatGuy>() == null) return; // not the river scene
        instance = new GameObject("Stats").AddComponent<Stats>();
    }

    public static void Lap()
    {
        if (instance == null) return;
        instance.laps++;
        instance.waitMinutes += Random.Range(10f, 20f); // everybody saw that
    }

    public static void KnockedOut()
    {
        if (instance != null) instance.knockedOut++;
    }

    void Update()
    {
        // a minute or two more every few seconds. stops while the title menu has the game frozen
        nextBump -= Time.deltaTime;
        if (nextBump <= 0f)
        {
            waitMinutes += Random.Range(1f, 3f);
            nextBump = Random.Range(4f, 8f);
        }
    }

    void OnGUI()
    {
        // a mini version of the rules sign
        float width = 250f;
        Rect sign = new Rect(Screen.width - width - 16f, 16f, width, 116f);
        Box(sign, Navy);
        Rect inside = new Rect(sign.x + 4f, sign.y + 4f, sign.width - 8f, sign.height - 8f);
        Box(inside, Board);

        float y = inside.y + 8f;
        Row(inside, ref y, "LAPS", laps.ToString(), Navy);
        Row(inside, ref y, "KNOCKED OUT", knockedOut.ToString(), Navy);

        // the wait gets its own red band, it's the joke
        Rect band = new Rect(inside.x, inside.yMax - 34f, inside.width, 34f);
        Box(band, Red);
        GUI.Label(new Rect(band.x + 12f, band.y, band.width - 24f, band.height), "LINE WAIT", Text(16, Color.white, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(band.x + 12f, band.y, band.width - 24f, band.height), WaitText(), Text(16, Color.white, TextAnchor.MiddleRight));
    }

    void Row(Rect inside, ref float y, string label, string value, Color colour)
    {
        GUI.Label(new Rect(inside.x + 12f, y, inside.width - 24f, 24f), label, Text(16, colour, TextAnchor.MiddleLeft));
        GUI.Label(new Rect(inside.x + 12f, y, inside.width - 24f, 24f), value, Text(16, colour, TextAnchor.MiddleRight));
        y += 26f;
    }

    // 47 MIN, 1 HR 12 MIN, etc
    string WaitText()
    {
        int minutes = Mathf.FloorToInt(waitMinutes);
        if (minutes < 60) return minutes + " MIN";
        return (minutes / 60) + " HR " + (minutes % 60) + " MIN";
    }

    void Box(Rect area, Color colour)
    {
        GUI.color = colour;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    GUIStyle Text(int size, Color colour, TextAnchor anchor)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = size;
        style.fontStyle = FontStyle.Bold;
        style.alignment = anchor;
        style.normal.textColor = colour;
        style.hover.textColor = colour; // or unity changes it on hover
        style.active.textColor = colour;
        style.focused.textColor = colour;
        return style;
    }
}
