using System.Collections.Generic;
using UnityEngine;

// fills every new river with people floating in the way
// goes on the same object as the river generator
public class FloaterSpawner : MonoBehaviour
{
    public Transform guy;
    public Texture2D[] sprites;   // one per type of person
    public float[] sizes;         // how big each one is, same order as the sprites
    public float gap = 10f;       // roughly how far apart along the river
    [Range(0f, 1f)] public float throwerChance = 0.2f;  // how many of them lob beach balls at you
    [Range(0f, 1f)] public float whipperChance = 0.2f;  // how many swing a noodle when you get close

    private RiverGenerator river;
    private List<GameObject> floaters = new List<GameObject>();

    void Awake()
    {
        river = GetComponent<RiverGenerator>();
        river.onGenerated += Spawn;
    }

    void Spawn()
    {
        // clear out whoever's left from last time
        foreach (GameObject old in floaters) Destroy(old);
        floaters.Clear();

        // leave the start empty so he has a sec (and nobody pops in where you can see on a new lap), and the end clear
        float firstOne = river.keepSegments * river.segmentLength + 4f;
        for (float along = firstOne; along < river.totalLength - 10f; along += gap * Random.Range(0.6f, 1.4f))
        {
            int type = Random.Range(0, sprites.Length);
            float roomLeft = river.halfWidth - sizes[type] * 0.4f;
            Vector3 forward = river.directions[Mathf.RoundToInt(along / river.segmentLength)];
            Vector3 sideways = new Vector3(forward.z, 0f, -forward.x);
            Vector3 spot = river.PointAlong(along) + sideways * Random.Range(-roomLeft, roomLeft) * 0.7f;

            GameObject floater = new GameObject("Floater");
            floater.transform.position = spot;
            Floater person = floater.AddComponent<Floater>();
            person.river = river;
            person.guy = guy;
            person.speed *= Random.Range(0.7f, 1.1f);
            person.spinSpeed *= Random.value < 0.5f ? -1f : 1f;
            float roll = Random.value;
            if (roll < whipperChance) person.mood = Floater.Mood.Whipper;
            else if (roll < whipperChance + throwerChance) person.mood = Floater.Mood.Thrower;
            person.Build(sprites[type], sizes[type]); // after the mood, a whipper gets their noodle in here
            floaters.Add(floater);
        }
    }
}
