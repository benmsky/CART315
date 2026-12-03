using UnityEngine;

// someone else floating down the river, in the way
// drifts with the current and spins slowly. splash them and they get launched out of the river
// the spawner sets all of this up
public class Floater : MonoBehaviour
{
    public RiverGenerator river;
    public Transform guy;
    public float speed = 0.4f;      // way slower than him, they barely move so they don't all bunch up at the end
    public float spinSpeed = 20f;

    private Rigidbody body;
    private Transform picture;
    private Vector3 flying;         // launch speed, zero while still floating
    private float flyTime;

    // the spawner calls this right after making it
    public void Build(Texture2D sprite, float size)
    {
        body = gameObject.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        gameObject.AddComponent<SphereCollider>().radius = size * 0.4f;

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
        DestroyImmediate(quad.GetComponent<Collider>()); // right now, before it's under the rigidbody, or unity complains
        quad.GetComponent<Renderer>().material = material;
        picture = quad.transform;
        picture.SetParent(transform, false);
        picture.localPosition = Vector3.up * 0.3f;
        picture.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
        picture.localScale = Vector3.one * size;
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
            return;
        }

        // up and over, spinning like crazy, gone after a bit
        flyTime += Time.deltaTime;
        flying += Vector3.down * 25f * Time.deltaTime;
        transform.position += flying * Time.deltaTime;
        picture.Rotate(400f * Time.deltaTime, 0f, 600f * Time.deltaTime);
        if (flyTime > 1.5f) Destroy(gameObject);
    }

    // the wave sends this
    void Splashed()
    {
        if (flying != Vector3.zero) return;

        // away from the guy and up
        Vector3 away = transform.position - guy.position;
        away.y = 0f;
        flying = away.normalized * 9f + Vector3.up * 12f;

        // stop counting as something you can bump into
        Destroy(body);
        Destroy(GetComponent<Collider>());
    }
}
