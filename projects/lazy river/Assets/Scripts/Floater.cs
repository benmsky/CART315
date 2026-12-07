using UnityEngine;

// someone else floating down the river, in the way
// drifts with the current and spins slowly. splash them and they get launched out of the river
// the spawner sets all of this up
// some of them don't like him: throwers lob beach balls, whippers swing a pool noodle when he gets close
public class Floater : MonoBehaviour
{
    public enum Mood { Chill, Thrower, Whipper }

    public RiverGenerator river;
    public Transform guy;
    public float speed = 0.4f;      // way slower than him, they barely move so they don't all bunch up at the end
    public float spinSpeed = 20f;
    public Mood mood = Mood.Chill;

    public float throwRange = 13f;
    public float ballSpeed = 8f;
    public float whipRange = 4.8f;
    public float noodleLength = 3.2f;

    private Rigidbody body;
    private Transform picture;
    private float size;
    private Vector3 flying;         // launch speed, zero while still floating
    private float flyTime;

    // attacking
    private GuyHealth guyHealth;
    private float attackTimer;      // wait between attacks
    private float windup;           // short warning before each attack, counts down
    private Transform noodle;       // turns around the floater, noodle sticks out its forward
    private Vector3 whipAim;        // locked in when the windup starts so you can dodge it
    private float swingTimer = -1f; // -1 = not swinging
    private bool hitThisSwing;
    // the spawner calls this right after making it
    public void Build(Texture2D sprite, float size)
    {
        body = gameObject.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        gameObject.AddComponent<SphereCollider>().radius = size * 0.4f;

        this.size = size;
        picture = FlatPicture.Make(sprite, transform, 0.3f, size);
        picture.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f); // start facing a random way

        guyHealth = guy.GetComponent<GuyHealth>();
        attackTimer = Random.Range(0.5f, 2f); // so they don't all go at once
        if (mood == Mood.Whipper) MakeNoodle();
    }

    // bright foam noodle held out to the side
    void MakeNoodle()
    {
        Color[] colours = { new Color(1f, 0.4f, 0.7f), new Color(0.4f, 0.9f, 0.3f), new Color(1f, 0.6f, 0.1f), new Color(0.3f, 0.8f, 1f) };
        Material foam = new Material(Shader.Find("Standard"));
        foam.color = colours[Random.Range(0, colours.Length)];

        noodle = new GameObject("Noodle").transform;
        noodle.SetParent(transform, false);
        noodle.localPosition = Vector3.up * 0.5f;
        noodle.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        Transform tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
        Destroy(tube.GetComponent<Collider>()); // hits are checked by hand during the swing
        tube.GetComponent<Renderer>().material = foam;
        tube.SetParent(noodle, false);
        tube.localRotation = Quaternion.Euler(90f, 0f, 0f); // lie it along the noodle's forward
        tube.localPosition = Vector3.forward * noodleLength / 2f;
        tube.localScale = new Vector3(0.3f, noodleLength / 2f, 0.3f);
    }

    void FixedUpdate()
    {
        if (flying != Vector3.zero) return;

        // made it to the end room = they got out, gone
        if (river.InRoom(transform.position, out Vector3 middle))
        {
            Destroy(gameObject);
            return;
        }
        body.linearVelocity = river.FlowAt(transform.position) * speed;
    }

    void Update()
    {
        if (flying == Vector3.zero)
        {
            picture.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

            if (mood == Mood.Thrower) ThrowerUpdate();
            if (mood == Mood.Whipper) WhipperUpdate();
            return;
        }

        // up and over, spinning like crazy, gone after a bit
        flyTime += Time.deltaTime;
        flying += Vector3.down * 25f * Time.deltaTime;
        transform.position += flying * Time.deltaTime;
        picture.Rotate(400f * Time.deltaTime, 0f, 600f * Time.deltaTime);
        if (flyTime > 1.5f) Destroy(gameObject);
    }

    Vector3 ToGuy()
    {
        Vector3 toGuy = guy.position - transform.position;
        toGuy.y = 0f;
        return toGuy;
    }

    // puffs up for a sec so you see it coming, then lobs a beach ball at where you are
    void ThrowerUpdate()
    {
        attackTimer -= Time.deltaTime;
        Vector3 toGuy = ToGuy();

        if (windup > 0f)
        {
            windup -= Time.deltaTime;
            picture.localScale = Vector3.one * size * (1f + 0.15f * Mathf.Sin(windup * 40f));
            if (windup <= 0f)
            {
                picture.localScale = Vector3.one * size;
                GameObject ball = new GameObject("Beach Ball");
                ball.transform.position = transform.position + toGuy.normalized * 1.5f;
                ball.AddComponent<BeachBall>().Launch(toGuy.normalized * ballSpeed);
                Sounds.Play("beach_ball", 0.5f);
            }
            return;
        }

        // not right on top of him, that'd be cheap
        if (attackTimer <= 0f && toGuy.magnitude < throwRange && toGuy.magnitude > 3f)
        {
            windup = 0.5f;
            attackTimer = Random.Range(2.5f, 4f);
        }
    }

    // pulls the noodle back, then swings it across in front of them
    void WhipperUpdate()
    {
        attackTimer -= Time.deltaTime;
        Vector3 toGuy = ToGuy();

        if (swingTimer >= 0f)
        {
            // fast swing from one side to the other, through where he was
            swingTimer += Time.deltaTime;
            float t = Mathf.Clamp01(swingTimer / 0.25f);
            noodle.rotation = Quaternion.LookRotation(whipAim) * Quaternion.Euler(0f, Mathf.Lerp(-80f, 80f, t), 0f);
            if (!hitThisSwing && NoodleTouching())
            {
                hitThisSwing = true;
                guyHealth.Hurt(transform.position);
            }
            if (t >= 1f) swingTimer = -1f;
            return;
        }

        if (windup > 0f)
        {
            // pulled way back so you can tell it's coming
            windup -= Time.deltaTime;
            noodle.rotation = Quaternion.Slerp(noodle.rotation, Quaternion.LookRotation(whipAim) * Quaternion.Euler(0f, -110f, 0f), 12f * Time.deltaTime);
            if (windup <= 0f)
            {
                swingTimer = 0f;
                hitThisSwing = false;
            }
            return;
        }

        // lazy sway while waiting
        noodle.Rotate(0f, Mathf.Sin(Time.time * 1.5f) * 30f * Time.deltaTime, 0f, Space.World);

        if (attackTimer <= 0f && toGuy.magnitude < whipRange && toGuy != Vector3.zero)
        {
            whipAim = toGuy.normalized;
            windup = 0.45f;
            attackTimer = 2.5f;
        }
    }

    // is the guy close enough to the noodle's line to get smacked
    bool NoodleTouching()
    {
        Vector3 from = noodle.position;
        Vector3 to = from + noodle.forward * noodleLength;
        Vector3 closest = from + Vector3.Project(guy.position - from, to - from);
        if (Vector3.Dot(closest - from, to - from) < 0f) closest = from;
        if (Vector3.Distance(closest, from) > noodleLength) closest = to;
        closest.y = guy.position.y;
        return Vector3.Distance(closest, guy.position) < 1.5f; // his tube is about 1.2 across + noodle thickness
    }

    // the wave sends this
    void Splashed()
    {
        if (flying != Vector3.zero) return;

        // away from the guy and up
        Vector3 away = transform.position - guy.position;
        away.y = 0f;
        flying = away.normalized * 9f + Vector3.up * 12f;
        Stats.KnockedOut();

        // stop counting as something you can bump into
        Destroy(body);
        Destroy(GetComponent<Collider>());
    }
}
