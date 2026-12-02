using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// the splash. a curved wave of water that shoots out fast, rises up then drops,
// then puffs out into mist and fades
// anything it passes through gets a "Splashed" message, floaters will use that later
public class Wave : MonoBehaviour
{
    public float range = 6f;
    public float time = 0.2f;      // how long it's flying
    public float mistTime = 0.2f;  // how long the mist takes to fade
    public float width = 2f;
    public Transform owner;        // so it doesn't splash the guy who made it

    private Vector3 start;
    private Vector3 endSize;
    private float timer;
    private Material water;
    private List<Collider> alreadyHit = new List<Collider>();

    void Start()
    {
        start = transform.position;

        // own copy of the water material set to fade, so this wave can go see-through on its own
        water = new Material(GetComponentInChildren<Renderer>().sharedMaterial);
        water.SetFloat("_Mode", 2f);
        water.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        water.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        water.SetInt("_ZWrite", 0);
        water.EnableKeyword("_ALPHABLEND_ON");
        water.renderQueue = 3000;
        foreach (Renderer blob in GetComponentsInChildren<Renderer>())
        {
            blob.material = water;
            blob.shadowCastingMode = ShadowCastingMode.Off; // a solid shadow under fading mist looks off
        }
    }

    void Update()
    {
        timer += Time.deltaTime;
        float t = timer / time;

        if (t >= 1f)
        {
            // done, puffs up into mist, drifts up a bit and fades out
            float mist = (timer - time) / mistTime;
            transform.localScale = Vector3.Lerp(endSize, new Vector3(1.6f, 1f, 1.4f), mist);
            transform.position += Vector3.up * Time.deltaTime;
            Color colour = water.color;
            colour.a = 1f - mist;
            water.color = colour;
            if (mist >= 1f) Destroy(gameObject);
            return;
        }

        // really fast at first then slows down
        Vector3 before = transform.position;
        transform.position = start + transform.forward * range * (1f - (1f - t) * (1f - t));

        // gets wider as it goes, rises up then drops
        transform.localScale = new Vector3(Mathf.Lerp(0.6f, 1.3f, t), Mathf.Sin(Mathf.PI * t) + 0.2f, 1f);
        endSize = transform.localScale;

        // hits a wall, stop there
        float moved = Vector3.Distance(before, transform.position);
        if (Physics.Raycast(before, transform.forward, out RaycastHit wall, moved) && !wall.transform.IsChildOf(owner))
        {
            transform.position = wall.point;
            timer = time;
        }

        // soak everything it's going through, once each
        Vector3 size = new Vector3(width * transform.localScale.x / 2f, 1f, 0.6f);
        foreach (Collider thing in Physics.OverlapBox(transform.position, size, transform.rotation))
        {
            if (thing.transform.IsChildOf(owner) || alreadyHit.Contains(thing)) continue;
            alreadyHit.Add(thing);
            thing.SendMessageUpwards("Splashed", SendMessageOptions.DontRequireReceiver);
        }
    }
}
