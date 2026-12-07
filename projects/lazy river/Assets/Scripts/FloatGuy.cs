using UnityEngine;
using UnityEngine.InputSystem;

// the guy in the tube. WASD = one swim stroke that way (screen directions), mouse = where he's looking
// in the rooms at either end WASD just wades him around slow instead
// the river carries him the rest of the time
// needs a rigidbody + sphere collider on the same object (scene builder adds them)
public class FloatGuy : MonoBehaviour
{
    public RiverGenerator river;
    public float driftSpeed = 2f;         // how fast the current carries him
    public float strokePower = 12f;        // extra speed at the start of a stroke
    public float strokeLength = 0.4f;     // seconds the stroke lasts
    public float cooldown = 0f;           // wait between strokes
    public float upstreamStroke = 0.6f;   // strokes against the current only kinda work

    // stamina. every stroke costs one, it comes back once you stop for a sec
    // run out and he's tired, no strokes till it's all the way back
    public int maxStamina = 5;
    public float refillDelay = 0.6f;      // wait after a stroke before it starts coming back
    public float refillTime = 0.5f;       // seconds per stroke coming back
    public float wadeSpeed = 3f;          // plain slow walking in the rooms

    public Texture2D sprite;         // him from above, facing the top of the image
    public float spriteSize = 2.8f;
    public Texture2D tubeSprite;
    public float tubeSize = 2.9f;
    public Texture2D armSprite;      // his empty arm, shoulder in the middle of the image

    public Vector3 aimDirection = Vector3.forward; // splash uses this later

    private Rigidbody body;
    private Transform model;
    private Transform spriteQuad;
    private Transform arm;
    private float armTimer = 1f; // time since the last splash
    private Vector3 strokePush;
    private float strokeTimer;   // counts down while the stroke is happening
    private float cooldownTimer;
    private float stamina;
    private float sinceStroke;   // time since the last stroke
    private bool tired;          // ran out, waiting for a full refill
    private Vector3 wadeDirection;
    private Vector3 wade;        // current wading speed, eases toward wadeDirection
    private Texture2D bubble;
    private float bubblesShown;  // 1 = showing, fades to 0 once stamina's full

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // big knockbacks were skipping him through thin walls
        river.onGenerated += GoToStart;

        // slide along the walls instead of sticking to them
        PhysicsMaterial bumper = new PhysicsMaterial();
        bumper.bounciness = 0.4f;
        bumper.dynamicFriction = 0f;
        bumper.staticFriction = 0f;
        bumper.frictionCombine = PhysicsMaterialCombine.Minimum;
        bumper.bounceCombine = PhysicsMaterialCombine.Maximum;
        GetComponent<SphereCollider>().material = bumper;

        stamina = maxStamina;
        BuildGuy();
    }

    void GoToStart()
    {
        if (river.keepGuy) return; // new lap, he's already in the right room
        body.position = river.startSpot;
        transform.position = body.position;
        body.linearVelocity = Vector3.zero;
        strokeTimer = 0f;
        wade = Vector3.zero;
        stamina = maxStamina;
        tired = false;
    }

    void FixedUpdate()
    {
        // speed is always just the current + whatever's left of the stroke (+ wading in the rooms)
        // nothing carries over so strokes can't stack up
        Vector3 drift = river.FlowAt(transform.position) * driftSpeed;
        float strokeLeft = Mathf.Clamp01(strokeTimer / strokeLength);
        wade = Vector3.MoveTowards(wade, wadeDirection * wadeSpeed, wadeSpeed * 3f * Time.fixedDeltaTime); // eases in and out, water's heavy
        body.linearVelocity = drift + strokePush * strokeLeft + wade;
    }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        Vector3 direction = Vector3.zero;
        if (keys.wKey.isPressed) direction.z += 1f;
        if (keys.sKey.isPressed) direction.z -= 1f;
        if (keys.dKey.isPressed) direction.x += 1f;
        if (keys.aKey.isPressed) direction.x -= 1f;

        // camera turns with the river, so W = up the screen, not up the world
        Vector3 cameraForward = Camera.main.transform.forward;
        cameraForward.y = 0f;
        direction = Quaternion.LookRotation(cameraForward) * direction;

        strokeTimer -= Time.deltaTime;
        cooldownTimer -= Time.deltaTime;

        // both rooms = just wading around slow, no strokes. strokes are for the river
        bool wading = river.InRoom(transform.position, out Vector3 middle);
        wadeDirection = wading ? direction.normalized : Vector3.zero;
        if (!wading && direction != Vector3.zero && cooldownTimer <= 0f && !tired && stamina >= 1f) Stroke(direction.normalized);

        // stamina comes back once he's stopped stroking for a bit
        sinceStroke += Time.deltaTime;
        if (sinceStroke > refillDelay) stamina = Mathf.Min(stamina + Time.deltaTime / refillTime, maxStamina);
        if (stamina >= maxStamina) tired = false;
        bubblesShown = stamina < maxStamina ? 1f : Mathf.Max(bubblesShown - Time.deltaTime, 0f);

        Aim();
        Animate();
    }

    void Stroke(Vector3 direction)
    {
        strokeTimer = strokeLength;
        cooldownTimer = strokeLength + cooldown;
        strokePush = direction * strokePower;

        // own stroke sound if there is one, otherwise a small quick version of the splash
        if (!Sounds.Play("stroke", 0.6f)) Sounds.Play("splash", 0.35f, 0.1f, 1.35f);
        stamina -= 1f;
        sinceStroke = 0f;
        if (stamina < 1f) tired = true;

        // weaken just the upstream part of the stroke
        Vector3 flow = river.FlowAt(transform.position);
        float against = Vector3.Dot(strokePush, flow);
        if (against < 0f) strokePush -= flow * against * (1f - upstreamStroke);
    }

    // where the mouse hits the water
    void Aim()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane water = new Plane(Vector3.up, Vector3.zero);
        if (water.Raycast(ray, out float hit))
        {
            Vector3 toMouse = ray.GetPoint(hit) - transform.position;
            toMouse.y = 0f;
            if (toMouse.magnitude > 0.5f) aimDirection = toMouse.normalized;
        }
    }

    void Animate()
    {
        model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(aimDirection), 8f * Time.deltaTime);
        model.localPosition = Vector3.up * Mathf.Sin(Time.time * 2f) * 0.06f;

        // picture stretches forward a bit during a stroke
        float t = 1f - Mathf.Clamp01(strokeTimer / strokeLength);
        float lunge = Mathf.Sin(Mathf.PI * t);
        spriteQuad.localScale = new Vector3(1f - 0.08f * lunge, 1f + 0.15f * lunge, 1f) * spriteSize;

        // empty arm shoves forward really quick when he splashes, then swings back
        armTimer += Time.deltaTime;
        float swing = armTimer < 0.08f ? armTimer / 0.08f : 1f - Mathf.Clamp01((armTimer - 0.08f) / 0.25f);
        arm.localRotation = Quaternion.Euler(0f, 100f * swing, 0f);
    }

    // getting bumped. works like a stroke he didn't ask for
    public void Knock(Vector3 push)
    {
        strokePush = push;
        strokeTimer = strokeLength;
    }

    // splasher calls this
    public void SwingArm()
    {
        armTimer = 0f;
    }

    // stamina = little air bubbles under him, one per stroke
    // a used one pops, then grows back as it refills. they go grey and shake while he's tired
    // fades away once it's full so it's only there when it matters
    void OnGUI()
    {
        if (bubble == null) bubble = Circle();
        if (bubblesShown <= 0f) return;

        Vector3 screen = Camera.main.WorldToScreenPoint(transform.position);
        if (screen.z < 0f) return;

        float size = 18f;
        float space = 6f;
        float width = maxStamina * size + (maxStamina - 1) * space;
        float left = screen.x - width / 2f;
        float top = Screen.height - screen.y + 38f; // gui counts from the top, the camera from the bottom

        for (int i = 0; i < maxStamina; i++)
        {
            float shake = tired ? Mathf.Sin(Time.time * 40f + i) * 1.5f : 0f;
            Rect spot = new Rect(left + i * (size + space) + shake, top, size, size);

            // empty ring where the bubble goes
            GUI.color = new Color(0.05f, 0.2f, 0.3f, 0.45f * bubblesShown);
            GUI.DrawTexture(spot, bubble);

            // the bubble itself, grows from nothing as it fills back up
            float fill = Mathf.Clamp01(stamina - i);
            if (fill <= 0f) continue;
            float grown = size * (0.35f + 0.65f * fill);
            Rect inside = new Rect(spot.center.x - grown / 2f, spot.center.y - grown / 2f, grown, grown);
            GUI.color = tired ? new Color(0.7f, 0.72f, 0.75f, bubblesShown) : new Color(0.55f, 0.92f, 1f, bubblesShown);
            GUI.DrawTexture(inside, bubble);

            // little shine on top
            GUI.color = new Color(1f, 1f, 1f, 0.9f * bubblesShown);
            GUI.DrawTexture(new Rect(inside.x + grown * 0.2f, inside.y + grown * 0.18f, grown * 0.3f, grown * 0.3f), bubble);
        }
        GUI.color = Color.white;
    }

    // soft round dot for the bubbles
    Texture2D Circle()
    {
        Texture2D texture = new Texture2D(64, 64);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(31f - distance)));
            }
        }
        texture.Apply();
        return texture;
    }

    // tube picture on the water, him lying on top of it. top of the image = the way he faces
    void BuildGuy()
    {
        model = new GameObject("Model").transform;
        model.SetParent(transform, false);

        FlatPicture.Make(tubeSprite, model, 0.2f, tubeSize);
        spriteQuad = FlatPicture.Make(sprite, model, 0.45f, spriteSize);

        // arm turns around the shoulder, which is this far from the middle of his picture
        arm = new GameObject("Arm").transform;
        arm.SetParent(model, false);
        arm.localPosition = new Vector3(-0.19f * spriteSize, 0f, -0.125f * spriteSize);
        FlatPicture.Make(armSprite, arm, 0.47f, spriteSize);
    }
}
