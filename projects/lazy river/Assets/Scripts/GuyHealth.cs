using UnityEngine;

// bumping into a floater or the boss, or getting hit by a tube, costs a heart and knocks him back
// out of hearts = back to the waiting line, same river all over again
public class GuyHealth : MonoBehaviour
{
    public RiverGenerator river;
    public int maxHealth = 5;
    public float safeTime = 1f;   // can't get hurt again right after a hit
    public float knockback = 8f;

    private int health;
    private float safeTimer;
    private bool outOfHearts;
    private FloatGuy guy;
    private Renderer[] pictures;

    void Awake()
    {
        guy = GetComponent<FloatGuy>();
        river.onGenerated += Refill;
        health = maxHealth;
    }

    void Start()
    {
        pictures = GetComponentsInChildren<Renderer>(); // after FloatGuy has built him
    }

    void Update()
    {
        if (outOfHearts)
        {
            outOfHearts = false;            river.Restart();
        }

        // blink while he's safe
        safeTimer -= Time.deltaTime;
        bool show = safeTimer <= 0f || Mathf.Repeat(safeTimer, 0.2f) > 0.1f;
        foreach (Renderer picture in pictures) picture.enabled = show;
    }

    // stay instead of enter so the boss leaning on you keeps hurting
    void OnCollisionStay(Collision hit)
    {
        if (hit.gameObject.GetComponent<Floater>() != null || hit.gameObject.GetComponent<EvilLifeguard>() != null)
        {
            Hurt(hit.transform.position);
        }
    }

    // floaters, the boss and his tubes all come through here
    public void Hurt(Vector3 from)
    {
        if (safeTimer > 0f) return;

        health--;
        safeTimer = safeTime;
        Vector3 away = transform.position - from;
        away.y = 0f;
        guy.Knock(away.normalized * knockback);

        // he put you back in line, same river again. waits for Update because
        // this can get called mid-bump and unity won't let you rebuild stuff then
        if (health <= 0) outOfHearts = true;
    }

    void Refill()
    {
        health = maxHealth;
        safeTimer = 0f;
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 36;
        style.normal.textColor = new Color(0.9f, 0.2f, 0.2f);

        string hearts = "";
        for (int i = 0; i < maxHealth; i++) hearts += i < health ? "♥" : "♡";
        GUI.Label(new Rect(20, 10, 400, 50), hearts, style);
    }
}
