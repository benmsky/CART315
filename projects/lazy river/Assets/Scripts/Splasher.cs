using UnityEngine;
using UnityEngine.InputSystem;

// space = quick wave of water shoved out wherever he's aiming
// the wave is a row of squished blobs bent into a curve
public class Splasher : MonoBehaviour
{
    public float cooldown = 0.4f;
    public float range = 6f;     // how far the wave goes
    public float time = 0.2f;    // how long it takes to get there
    public float width = 2f;
    public int blobs = 8;

    private FloatGuy guy;
    private Material water;
    private float timer;

    void Start()
    {
        guy = GetComponent<FloatGuy>();
        water = new Material(Shader.Find("Standard"));
        water.color = new Color(0.93f, 0.98f, 1f); // close to white so it pops on the blue
        water.SetFloat("_Glossiness", 0.9f);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (Keyboard.current.spaceKey.wasPressedThisFrame && timer <= 0f)
        {
            timer = cooldown;
            guy.SwingArm();
            Splash();
        }
    }

    void Splash()
    {
        Sounds.Play("splash", 0.8f);
        GameObject wave = new GameObject("Splash");
        wave.transform.position = transform.position + guy.aimDirection * 1.2f + Vector3.up * 0.3f;
        wave.transform.rotation = Quaternion.LookRotation(guy.aimDirection);

        // middle sticks out front, the ends curve back
        for (int i = 0; i < blobs; i++)
        {
            float across = Mathf.Lerp(-1f, 1f, i / (blobs - 1f));
            GameObject blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(blob.GetComponent<Collider>());
            blob.GetComponent<Renderer>().material = water;
            blob.transform.SetParent(wave.transform, false);
            blob.transform.localPosition = new Vector3(across * width / 2f, 0f, -across * across * 0.5f);
            blob.transform.localScale = new Vector3(width / blobs * 2.8f, 0.8f, 0.7f) * Random.Range(0.85f, 1.15f);
        }

        Wave mover = wave.AddComponent<Wave>();
        mover.range = range;
        mover.time = time;
        mover.width = width;
        mover.owner = transform;
    }
}
