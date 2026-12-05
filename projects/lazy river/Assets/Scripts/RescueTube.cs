using UnityEngine;

// the tube the evil lifeguard throws. flies straight and spins
// hits the guy = costs a heart. splash it and it's gone
public class RescueTube : MonoBehaviour
{
    private Vector3 velocity;
    private Transform picture;
    private float life = 2.5f;

    // the lifeguard calls this right after making it
    public void Launch(Texture2D sprite, Vector3 speed)
    {
        velocity = speed;
        picture = FlatPicture.Make(sprite, transform, 0.5f, 2.5f);
        SphereCollider hitbox = gameObject.AddComponent<SphereCollider>();
        hitbox.isTrigger = true; // goes through stuff, only cares about the guy
        hitbox.radius = 0.9f;
    }

    void Update()
    {
        transform.position += velocity * Time.deltaTime;
        picture.Rotate(0f, 0f, 720f * Time.deltaTime);
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        GuyHealth guy = other.GetComponent<GuyHealth>();
        if (guy == null) return;
        guy.Hurt(transform.position);
        Destroy(gameObject);
    }

    // the wave sends this
    void Splashed()
    {
        Destroy(gameObject);
    }
}
