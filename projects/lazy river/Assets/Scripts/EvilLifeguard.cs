using UnityEngine;

// the boss. waits in the end room, says his piece, then walks at you slow but never stops
// throws rescue tubes. touching him or getting hit by a tube costs a heart
// splash him enough and he's left standing there stunned, and a brand new river opens up out of this room
// (this one then goes and waits at the end of the new river, the stunned one is just a picture)
public class EvilLifeguard : MonoBehaviour
{
    public RiverGenerator river;
    public Transform guy;
    public Texture2D sprite;
    public Texture2D tubeSprite;
    public float size = 6.5f;
    public int maxHealth = 12;        // splashes it takes to beat him
    public float walkSpeed = 1.2f;    // slow but sure
    public float throwEvery = 2.5f;   // seconds between tubes
    public float tubeSpeed = 9f;
    public float lineTime = 2.5f;     // seconds each line stays up
    public string[] lines =
    {
        "nope.",
        "you already had your lap, pal.",
        "back of the line. NOW.",
    };

    private Rigidbody body;
    private Transform picture;
    private Renderer look;      // the picture's renderer, for the red flash
    private int health;
    private float talkTimer;    // counts up while you're in his room
    private float throwTimer;
    private float hurtTimer;    // flashes red for a sec after a splash
    private GameObject stunned; // the one you beat last, left behind in the room

    void Awake()
    {
        river.onGenerated += StartOver;

        // kinematic so he walks where i tell him but still shoves the guy around
        body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        gameObject.AddComponent<SphereCollider>().radius = size * 0.3f;
        picture = FlatPicture.Make(sprite, transform, 0.3f, size);
        look = picture.GetComponent<Renderer>();
        picture.gameObject.AddComponent<FaceCamera>(); // stays the right way up while the camera spins
    }

    // off to the far end of the last room, full health, waiting
    void StartOver()
    {
        int last = river.points.Count - 1;
        transform.position = river.endSpot + river.directions[last] * (river.roomLength / 2f - 5f);
        transform.rotation = Quaternion.LookRotation(river.directions[last]);
        body.position = transform.position;
        body.rotation = transform.rotation; // or the rigidbody puts him back the old way

        health = maxHealth;
        talkTimer = 0f;
        throwTimer = throwEvery;

        // the stunned one stays for a new lap, but not if you died or it's a whole new game
        if (!river.keepGuy && stunned != null) Destroy(stunned);
    }

    void Update()
    {
        hurtTimer -= Time.deltaTime;
        look.material.color = hurtTimer > 0f ? new Color(1f, 0.4f, 0.4f) : Color.white;

        Sounds.BossFight(GuyInRoom()); // boss music while you're in here
        if (!GuyInRoom()) return; // waits for you to show up
        if (talkTimer == 0f) Sounds.Play("whistle", 0.8f, 0f); // blows the whistle the second you show up
        talkTimer += Time.deltaTime;
        if (Talking()) return;

        throwTimer -= Time.deltaTime;
        if (throwTimer <= 0f)
        {
            Throw();
            throwTimer = throwEvery;
        }
    }

    void FixedUpdate()
    {
        if (!GuyInRoom() || Talking()) return;

        // straight at him, but stops once he's touching. he can't be pushed back, so if he kept walking
        // he'd squish the guy right through the room wall
        Vector3 toGuy = guy.position - body.position;
        toGuy.y = 0f;
        float touching = size * 0.3f + guy.GetComponent<SphereCollider>().radius;
        if (toGuy.magnitude > touching - 0.05f) body.MovePosition(body.position + toGuy.normalized * walkSpeed * Time.fixedDeltaTime);
    }

    bool GuyInRoom()
    {
        return river.InRoom(guy.position, out Vector3 middle) && middle == river.endSpot;
    }

    bool Talking()
    {
        return talkTimer < lines.Length * lineTime;
    }

    void Throw()
    {
        Vector3 aim = guy.position - transform.position;
        aim.y = 0f;
        aim.Normalize();

        GameObject tube = new GameObject("Rescue Tube");
        tube.transform.position = transform.position + aim * 2f;
        tube.transform.rotation = Quaternion.LookRotation(aim);
        tube.AddComponent<RescueTube>().Launch(tubeSprite, aim * tubeSpeed);
    }

    // the wave sends this
    void Splashed()
    {
        if (!GuyInRoom() || Talking()) return; // can't hurt him while he's talking

        health--;
        hurtTimer = 0.15f;
        if (health <= 0) Beaten();
    }

    // leave a stunned one standing right here, then the new river opens up out of this room
    // and StartOver sends this one off to the end of it
    void Beaten()
    {
        if (stunned != null) Destroy(stunned); // the one from the lap before
        stunned = new GameObject("Stunned Lifeguard");
        stunned.transform.position = transform.position;
        stunned.AddComponent<Stunned>().Build(sprite, size);
        Sounds.Play("stunned", 1f, 0f);
        Stats.Lap();
        river.NextLap();
    }

    void OnGUI()
    {
        if (!GuyInRoom()) return;

        if (Talking())
        {
            int line = Mathf.Min((int)(talkTimer / lineTime), lines.Length - 1);
            SpeechBubble.Draw(transform.position + picture.up * size / 2f, lines[line]); // picture.up = top of his head on screen
            return;
        }

        // health bar at the top
        float width = 400f;
        Rect back = new Rect((Screen.width - width) / 2f, 20f, width, 24f);
        GUI.color = Color.black;
        GUI.DrawTexture(back, Texture2D.whiteTexture);
        GUI.color = new Color(0.85f, 0.15f, 0.15f);
        GUI.DrawTexture(new Rect(back.x + 3f, back.y + 3f, (width - 6f) * health / maxHealth, 18f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle name = new GUIStyle(GUI.skin.label);
        name.alignment = TextAnchor.UpperCenter;
        name.fontSize = 20;
        name.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(back.x, back.y + 26f, width, 30f), "EVIL LIFEGUARD", name);
    }
}
