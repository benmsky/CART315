using UnityEngine;

// white speech bubble on screen above a spot in the world. both lifeguards use it
// only call it from OnGUI
public static class SpeechBubble
{
    private static GUIStyle style;

    public static void Draw(Vector3 above, string text)
    {
        if (style == null)
        {
            Texture2D white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
            style = new GUIStyle(GUI.skin.box);
            style.normal.background = white;
            style.normal.textColor = Color.black;
            style.fontSize = 22;
            style.wordWrap = true;
            style.alignment = TextAnchor.MiddleCenter;
            style.padding = new RectOffset(14, 14, 10, 10);
        }

        Vector3 spot = Camera.main.WorldToScreenPoint(above);
        float width = 300f;
        float height = style.CalcHeight(new GUIContent(text), width);
        GUI.Box(new Rect(spot.x - width / 2f, Screen.height - spot.y - height - 10f, width, height), text, style);
    }
}
