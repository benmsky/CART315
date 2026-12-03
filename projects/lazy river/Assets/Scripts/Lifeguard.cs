using UnityEngine;

// the nice lifeguard at the start. stands in the shallow water of the first room and tells you the rules
// the evil one at the end comes later
public class Lifeguard : MonoBehaviour
{
    public RiverGenerator river;
    public Transform guy;
    public Texture2D sprite;
    public float size = 6f;
    public float lineTime = 3f;   // seconds each line stays up
    public string[] lines =
    {
        "hey bud. one lap per person.",
        "you go around once, then you get back in line like everybody else.",
        "no cutting. no splashing. i mean it.",
        "enjoy the river!",
    };

    private float talkTimer;
    private GUIStyle bubble;

    void Awake()
    {
        river.onGenerated += Stand;

        // same flat picture setup as the guy
        Material material = new Material(Shader.Find("Standard"));
        material.mainTexture = sprite;
        material.SetFloat("_Glossiness", 0f);
        material.SetFloat("_Mode", 1f);
        material.SetFloat("_Cutoff", 0.5f);
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = 2450;

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        DestroyImmediate(quad.GetComponent<Collider>());
        quad.GetComponent<Renderer>().material = material;
        quad.transform.SetParent(transform, false);
        quad.transform.localPosition = Vector3.up * 0.3f; // just above the water
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = Vector3.one * size;

        // solid, you bump off him like a wall. doesn't hurt though
        gameObject.AddComponent<SphereCollider>().radius = size * 0.3f;
    }

    // in the water on the right side of the first room, close to where the river starts
    void Stand()
    {
        Vector3 forward = river.directions[0];
        Vector3 right = new Vector3(forward.z, 0f, -forward.x);
        transform.position = river.points[0] - forward * 6f + right * (river.roomWidth / 2f - size * 0.6f);
        transform.rotation = Quaternion.LookRotation(forward);
        talkTimer = 0f;
    }

    void Update()
    {
        // talks while he's in the first room, starts over next time he's back
        if (InFirstRoom()) talkTimer += Time.deltaTime;
        else talkTimer = 0f;
    }

    bool InFirstRoom()
    {
        return river.InRoom(guy.position, out Vector3 middle) && middle == river.startSpot;
    }

    // speech bubble over his head
    void OnGUI()
    {
        if (!InFirstRoom()) return;

        if (bubble == null)
        {
            Texture2D white = new Texture2D(1, 1);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
            bubble = new GUIStyle(GUI.skin.box);
            bubble.normal.background = white;
            bubble.normal.textColor = Color.black;
            bubble.fontSize = 22;
            bubble.wordWrap = true;
            bubble.alignment = TextAnchor.MiddleCenter;
            bubble.padding = new RectOffset(14, 14, 10, 10);
        }

        int line = Mathf.Min((int)(talkTimer / lineTime), lines.Length - 1);
        Vector3 head = Camera.main.WorldToScreenPoint(transform.position + transform.forward * size / 2f);
        float width = 300f;
        float height = bubble.CalcHeight(new GUIContent(lines[line]), width);
        GUI.Box(new Rect(head.x - width / 2f, Screen.height - head.y - height - 10f, width, height), lines[line], bubble);
    }
}
