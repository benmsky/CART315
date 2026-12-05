using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Lazy River > Rebuild Scene
// remakes the scene from nothing. the river itself only gets built when you press play
public static class SceneBuilder
{
    [MenuItem("Lazy River/Rebuild Scene")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // sunny afternoon
        Light sun = Object.FindFirstObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        sun.color = new Color(1f, 0.95f, 0.85f);
        sun.shadows = LightShadows.Soft;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.88f, 0.95f);
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 120f;

        RiverGenerator river = new GameObject("River").AddComponent<RiverGenerator>();

        // the guy. floats at water level, never tips over
        GameObject guy = new GameObject("Guy");
        guy.transform.position = new Vector3(0f, 0f, -river.roomLength / 2f); // middle of the first room, where the river puts him anyway
        Rigidbody body = guy.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        guy.AddComponent<SphereCollider>().radius = 1.2f;
        FloatGuy guyScript = guy.AddComponent<FloatGuy>();
        guyScript.river = river;
        guyScript.sprite = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/guy_placeholder.png");
        guyScript.tubeSprite = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/tube_placeholder.png");
        guyScript.armSprite = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/arm_placeholder.png");
        guy.AddComponent<Splasher>();
        guy.AddComponent<GuyHealth>().river = river;

        // people in his way: kid on a noodle, mom on a raft, teen in a donut
        FloaterSpawner spawner = river.gameObject.AddComponent<FloaterSpawner>();
        spawner.guy = guy.transform;
        spawner.sprites = new Texture2D[]
        {
            AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/floater_kid.png"),
            AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/floater_mom.png"),
            AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/floater_teen.png"),
        };
        spawner.sizes = new float[] { 2.4f, 3f, 2.8f };

        // nice lifeguard at the start, tells you the rules
        Lifeguard lifeguard = new GameObject("Lifeguard").AddComponent<Lifeguard>();
        lifeguard.river = river;
        lifeguard.guy = guy.transform;
        lifeguard.sprite = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/lifeguard_nice.png");

        // evil lifeguard, the boss in the end room
        EvilLifeguard boss = new GameObject("Evil Lifeguard").AddComponent<EvilLifeguard>();
        boss.river = river;
        boss.guy = guy.transform;
        boss.sprite = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/lifeguard_evil.png");
        boss.tubeSprite = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/rescue_tube.png");

        Camera.main.fieldOfView = 50f;
        OverheadCamera cam = Camera.main.gameObject.AddComponent<OverheadCamera>();
        cam.target = guy.transform;
        cam.river = river;
        cam.transform.position = guy.transform.position + cam.offset * cam.roomZoom; // already looking at the first room before play
        cam.transform.rotation = Quaternion.LookRotation(-cam.offset);

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/LazyRiver.unity");
        RiverPreview.Show(); // the new scene wipes the old preview's materials, so make a fresh one
    }

    // testing, drops him at the start of the end room so i don't have to float the whole river
    [MenuItem("Lazy River/Skip To Boss")]
    public static void SkipToBoss()
    {
        if (!Application.isPlaying) return;
        RiverGenerator river = Object.FindFirstObjectByType<RiverGenerator>();
        Rigidbody guy = Object.FindFirstObjectByType<FloatGuy>().GetComponent<Rigidbody>();
        Vector3 inward = river.directions[river.directions.Count - 1];
        guy.position = river.endSpot - inward * (river.roomLength / 2f - 3f);
    }

    // testing, wins the boss fight right away to see the next lap start
    // only if he's actually in the boss room, same as the real fight (check the hearts, dying sends him back to the start)
    [MenuItem("Lazy River/Beat Boss")]
    public static void BeatBoss()
    {
        if (!Application.isPlaying) return;
        RiverGenerator river = Object.FindFirstObjectByType<RiverGenerator>();
        Vector3 guy = Object.FindFirstObjectByType<FloatGuy>().transform.position;
        if (!river.InRoom(guy, out Vector3 middle) || middle != river.endSpot)
        {
            Debug.Log("not in the boss room");
            return;
        }
        Object.FindFirstObjectByType<EvilLifeguard>().SendMessage("Beaten");
    }
}
