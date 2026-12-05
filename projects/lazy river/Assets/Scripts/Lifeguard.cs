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

    void Awake()
    {
        river.onGenerated += Stand;

        FlatPicture.Make(sprite, transform, 0.3f, size);

        // solid, you bump off him like a wall. doesn't hurt though
        gameObject.AddComponent<SphereCollider>().radius = size * 0.3f;
    }

    // in the water on the right side of the first room, close to where the river starts
    void Stand()
    {
        // only there at the waiting line. on a new lap he'd just pop in next to you, so he sits it out
        gameObject.SetActive(!river.keepGuy);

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
        int line = Mathf.Min((int)(talkTimer / lineTime), lines.Length - 1);
        SpeechBubble.Draw(transform.position + transform.forward * size / 2f, lines[line]);
    }
}
