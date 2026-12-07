using UnityEngine;

// beach ball some floaters lob at the guy. bounces along low over the water and spins
// hits the guy = costs a heart. splash it and it's gone
public class BeachBall : MonoBehaviour
{
    private Vector3 velocity;
    private Transform ball;
    private float life;
    private const float Flight = 2f;

    private static Material striped; // one for every ball, made the first time

    // the floater calls this right after making it
    public void Launch(Vector3 speed)
    {
        velocity = speed;

        // the ball hops up and down, the hitbox stays down at the guy's height so it can't sail over him
        ball = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
        Destroy(ball.GetComponent<Collider>());
        ball.SetParent(transform, false);
        ball.localScale = Vector3.one * 0.9f;
        if (striped == null) striped = Stripes();
        ball.GetComponent<Renderer>().material = striped;

        SphereCollider hitbox = gameObject.AddComponent<SphereCollider>();
        hitbox.isTrigger = true; // goes through stuff, only cares about the guy
        hitbox.radius = 0.6f;
    }

    void Update()
    {
        life += Time.deltaTime;
        transform.position += velocity * Time.deltaTime;

        // two little bounces on the way
        float hop = Mathf.Abs(Mathf.Sin(life / Flight * Mathf.PI * 2f));
        ball.localPosition = Vector3.up * (0.4f + hop * 1.2f);
        ball.Rotate(velocity.z * 60f * Time.deltaTime, 0f, -velocity.x * 60f * Time.deltaTime, Space.World);

        if (life >= Flight) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        GuyHealth guy = other.GetComponent<GuyHealth>();
        if (guy == null) return;
        Sounds.Play("beach_ball");
        guy.Hurt(transform.position);
        Destroy(gameObject);
    }

    // the wave sends this
    void Splashed()
    {
        Destroy(gameObject);
    }

    // red, white, blue, white, yellow, white stripes around the ball
    static Material Stripes()
    {
        Color[] colours = { new Color(0.9f, 0.2f, 0.2f), Color.white, new Color(0.2f, 0.4f, 0.9f), Color.white, new Color(1f, 0.85f, 0.2f), Color.white };
        Texture2D texture = new Texture2D(60, 4);
        for (int x = 0; x < 60; x++)
        {
            for (int y = 0; y < 4; y++) texture.SetPixel(x, y, colours[x / 10]);
        }
        texture.filterMode = FilterMode.Point;
        texture.Apply();

        Material material = new Material(Shader.Find("Standard"));
        material.mainTexture = texture;
        material.SetFloat("_Glossiness", 0.6f);
        return material;
    }
}
