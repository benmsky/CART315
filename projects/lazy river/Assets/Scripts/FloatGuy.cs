using UnityEngine;
using UnityEngine.InputSystem;

// the guy in the tube. WASD = one swim stroke that way (screen directions), mouse = where he's looking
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

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        river.onGenerated += GoToStart;

        // slide along the walls instead of sticking to them
        PhysicsMaterial bumper = new PhysicsMaterial();
        bumper.bounciness = 0.4f;
        bumper.dynamicFriction = 0f;
        bumper.staticFriction = 0f;
        bumper.frictionCombine = PhysicsMaterialCombine.Minimum;
        bumper.bounceCombine = PhysicsMaterialCombine.Maximum;
        GetComponent<SphereCollider>().material = bumper;

        BuildGuy();
    }

    void GoToStart()
    {
        body.position = river.startSpot;
        transform.position = body.position;
        body.linearVelocity = Vector3.zero;
        strokeTimer = 0f;
    }

    void FixedUpdate()
    {
        // speed is always just the current + whatever's left of the stroke
        // nothing carries over so strokes can't stack up
        Vector3 drift = river.FlowAt(transform.position) * driftSpeed;
        float strokeLeft = Mathf.Clamp01(strokeTimer / strokeLength);
        body.linearVelocity = drift + strokePush * strokeLeft;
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
        if (direction != Vector3.zero && cooldownTimer <= 0f) Stroke(direction.normalized);

        Aim();
        Animate();
    }

    void Stroke(Vector3 direction)
    {
        strokeTimer = strokeLength;
        cooldownTimer = strokeLength + cooldown;
        strokePush = direction * strokePower;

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

    // tube picture on the water, him lying on top of it. top of the image = the way he faces
    void BuildGuy()
    {
        model = new GameObject("Model").transform;
        model.SetParent(transform, false);

        FlatPicture(tubeSprite, model, 0.2f, tubeSize);
        spriteQuad = FlatPicture(sprite, model, 0.45f, spriteSize);

        // arm turns around the shoulder, which is this far from the middle of his picture
        arm = new GameObject("Arm").transform;
        arm.SetParent(model, false);
        arm.localPosition = new Vector3(-0.19f * spriteSize, 0f, -0.125f * spriteSize);
        FlatPicture(armSprite, arm, 0.47f, spriteSize);
    }

    Transform FlatPicture(Texture2D picture, Transform parent, float height, float size)
    {
        // cutout so the empty parts of the png don't show, still gets a shadow
        Material material = new Material(Shader.Find("Standard"));
        material.mainTexture = picture;
        material.SetFloat("_Glossiness", 0f);
        material.SetFloat("_Mode", 1f);
        material.SetFloat("_Cutoff", 0.5f);
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = 2450;

        Transform quad = Part(PrimitiveType.Quad, parent, new Vector3(0f, height, 0f), Vector3.one * size, material).transform;
        quad.localRotation = Quaternion.Euler(90f, 0f, 0f); // lie it flat facing up
        return quad;
    }

    GameObject Part(PrimitiveType type, Transform parent, Vector3 spot, Vector3 size, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        DestroyImmediate(part.GetComponent<Collider>()); // only the big sphere collider should count
        part.transform.SetParent(parent, false);
        part.transform.localPosition = spot;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().material = material;
        return part;
    }
}
