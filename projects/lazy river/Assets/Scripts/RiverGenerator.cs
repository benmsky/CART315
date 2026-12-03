using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// new lazy river every time you hit play
// always goes forward (+z) and wiggles left/right with perlin noise so it never crosses itself
public class RiverGenerator : MonoBehaviour
{
    public int seed = 0;
    public bool randomSeed = true;
    public int segments = 90;
    public float segmentLength = 3f;
    public float halfWidth = 4f;
    public float maxBend = 60f;
    public float wallThickness = 0.6f;
    public float deckWidth = 4f;
    public float flowSpeed = 2f;

    public List<Vector3> points = new List<Vector3>();
    public List<Vector3> directions = new List<Vector3>();
    public float totalLength;
    public System.Action onGenerated; // camera listens to this

    private Transform built;
    private Material water, floor, wall, deck, grass, sand, trunk, leaf, rope, brass;

    // heights
    private const float WaterY = 0f;
    private const float FloorY = -1.2f;
    private const float DeckY = 0.5f;
    private const float GroundY = -1.3f;

    void Start()
    {
        MakeMaterials();
        Generate();
    }

    // editor only, so the game tab isn't empty before you hit play. never gets saved
    public void Preview()
    {
        MakeMaterials();
        Generate();
        foreach (Transform piece in built.GetComponentsInChildren<Transform>()) piece.gameObject.hideFlags = HideFlags.HideAndDontSave;
    }

    void MakeMaterials()
    {
        water = NewMaterial(new Color(0.2f, 0.75f, 0.85f, 0.6f));
        water.mainTexture = RippleTexture();
        MakeSeeThrough(water);
        floor = NewMaterial(new Color(0.55f, 0.86f, 0.95f));
        wall = NewMaterial(new Color(0.9f, 0.9f, 0.88f));
        deck = NewMaterial(new Color(0.82f, 0.72f, 0.58f));
        grass = NewMaterial(new Color(0.32f, 0.58f, 0.26f));
        sand = NewMaterial(new Color(0.96f, 0.85f, 0.58f));
        trunk = NewMaterial(new Color(0.55f, 0.4f, 0.25f));
        leaf = NewMaterial(new Color(0.2f, 0.55f, 0.25f));
        rope = NewMaterial(new Color(0.85f, 0.15f, 0.15f));
        brass = NewMaterial(new Color(0.8f, 0.7f, 0.2f));
    }

    void Update()
    {
        // slide the ripples downstream
        water.mainTextureOffset = new Vector2(0f, -Time.time * flowSpeed / 8f);

        // testing, new river
        if (Keyboard.current.rKey.wasPressedThisFrame) Generate();
    }

    public void Generate()
    {
        if (randomSeed) seed = Random.Range(1, 100000);

        // if it curls back too close to itself just try the next seed (50 tries max)
        int lastTry = seed + 50;
        do
        {
            Random.InitState(seed);
            MakePath();
            seed++;
        } while (TooClose() && seed < lastTry);
        seed--;

        if (built != null) Destroy(built.gameObject);
        built = new GameObject("Built River").transform;

        // floor, water, both decks
        float wallEdge = halfWidth + wallThickness;
        MakeStrip(-wallEdge, wallEdge, FloorY, floor);
        MakeStrip(-halfWidth, halfWidth, WaterY, water).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        MakeStrip(-wallEdge - deckWidth, -wallEdge, DeckY, deck);
        MakeStrip(wallEdge, wallEdge + deckWidth, DeckY, deck);

        // pool walls + the outside edge of the deck
        for (int i = 0; i < points.Count - 1; i++)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                MakeWall(i, (halfWidth + wallThickness / 2f) * side, FloorY, wall);
                MakeWall(i, (wallEdge + deckWidth + wallThickness / 2f) * side, GroundY, deck);
            }
        }

        MakeWaitingLine();
        MakeEnds();
        MakeDecor();

        if (onGenerated != null) onGenerated();
    }

    // back to the waiting line, same river as before
    public void Restart()
    {
        bool wasRandom = randomSeed;
        randomSeed = false;
        Generate();
        randomSeed = wasRandom;
    }

    void MakePath()
    {
        points.Clear();
        directions.Clear();
        float noiseStart = Random.Range(0f, 1000f);
        Vector3 spot = Vector3.zero;

        for (int i = 0; i <= segments; i++)
        {
            points.Add(spot);
            float wiggle = Mathf.Clamp((Mathf.PerlinNoise(noiseStart, i * 0.06f) * 2f - 1f) * 1.6f, -1f, 1f);
            float angle = wiggle * maxBend * Mathf.Clamp01(i / 6f); // straight-ish at the start
            spot += Quaternion.Euler(0f, angle, 0f) * Vector3.forward * segmentLength;
        }

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 before = points[Mathf.Max(i - 1, 0)];
            Vector3 after = points[Mathf.Min(i + 1, points.Count - 1)];
            directions.Add((after - before).normalized);
        }

        totalLength = (points.Count - 1) * segmentLength;
    }

    bool TooClose()
    {
        float gap = 2f * (halfWidth + wallThickness + deckWidth) + 2f;
        for (int i = 0; i < points.Count; i++)
        {
            for (int j = i + 15; j < points.Count; j++)
            {
                if (Vector3.Distance(points[i], points[j]) < gap) return true;
            }
        }
        return false;
    }

    // point i pushed sideways. minus = left bank, plus = right bank
    Vector3 Side(int i, float amount, float height)
    {
        Vector3 right = new Vector3(directions[i].z, 0f, -directions[i].x);
        Vector3 spot = points[i] + right * amount;
        spot.y = height;
        return spot;
    }

    // flat mesh that follows the river between two sideways distances
    GameObject MakeStrip(float from, float to, float height, Material material)
    {
        int count = points.Count;
        Vector3[] corners = new Vector3[count * 2];
        Vector2[] uvs = new Vector2[count * 2];
        int[] triangles = new int[(count - 1) * 6];

        for (int i = 0; i < count; i++)
        {
            corners[i * 2] = Side(i, from, height);
            corners[i * 2 + 1] = Side(i, to, height);
            uvs[i * 2] = new Vector2(from, i * segmentLength) / 8f;
            uvs[i * 2 + 1] = new Vector2(to, i * segmentLength) / 8f;
        }

        // two triangles per section
        for (int i = 0; i < count - 1; i++)
        {
            int a = i * 2;
            triangles[i * 6] = a;
            triangles[i * 6 + 1] = a + 2;
            triangles[i * 6 + 2] = a + 3;
            triangles[i * 6 + 3] = a;
            triangles[i * 6 + 4] = a + 3;
            triangles[i * 6 + 5] = a + 1;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = corners;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        GameObject strip = new GameObject("Strip");
        strip.transform.SetParent(built);
        strip.AddComponent<MeshFilter>().mesh = mesh;
        strip.AddComponent<MeshRenderer>().material = material;
        return strip;
    }

    // one wall chunk between point i and the next one, from bottom up to the deck
    void MakeWall(int i, float offset, float bottom, Material material)
    {
        Vector3 a = Side(i, offset, 0f);
        Vector3 b = Side(i + 1, offset, 0f);
        GameObject chunk = Block(PrimitiveType.Cube, (a + b) / 2f + Vector3.up * (bottom + DeckY) / 2f,
            new Vector3(wallThickness, DeckY - bottom, Vector3.Distance(a, b) + 0.3f), material);
        chunk.transform.rotation = Quaternion.LookRotation(b - a);
    }

    // pad with a zigzag rope line where you wait to get back in
    void MakeWaitingLine()
    {
        Vector3 forward = directions[0];
        Vector3 right = new Vector3(forward.z, 0f, -forward.x);
        float width = 2f * (halfWidth + wallThickness * 2f + deckWidth);

        GameObject backWall = Block(PrimitiveType.Cube, points[0] - forward * wallThickness / 2f + Vector3.up * (FloorY + DeckY) / 2f,
            new Vector3(width, DeckY - FloorY, wallThickness), wall);
        backWall.transform.rotation = Quaternion.LookRotation(forward);

        GameObject pad = Block(PrimitiveType.Cube, points[0] - forward * (wallThickness + 9f) + Vector3.up * (GroundY + DeckY) / 2f,
            new Vector3(width, DeckY - GroundY, 18f), deck);
        pad.transform.rotation = Quaternion.LookRotation(forward);

        for (int row = 0; row < 4; row++)
        {
            float from = row % 2 == 0 ? -6f : -3f;
            Vector3 a = points[0] + right * from - forward * (3.6f + row * 3.5f) + Vector3.up * DeckY;
            Vector3 b = a + right * 9f;
            Block(PrimitiveType.Cylinder, a + Vector3.up * 0.5f, new Vector3(0.15f, 0.5f, 0.15f), brass);
            Block(PrimitiveType.Cylinder, b + Vector3.up * 0.5f, new Vector3(0.15f, 0.5f, 0.15f), brass);
            Block(PrimitiveType.Cube, (a + b) / 2f + Vector3.up * 0.9f, new Vector3(9f, 0.08f, 0.08f), rope).transform.rotation = Quaternion.LookRotation(forward);
        }
    }

    // sand at the end for the boss fight later, grass under everything
    void MakeEnds()
    {
        Vector3 end = points[points.Count - 1];
        Vector3 forward = directions[directions.Count - 1];
        GameObject shore = Block(PrimitiveType.Cube, end + forward * 18f + Vector3.up * (GroundY + DeckY) / 2f,
            new Vector3(44f, DeckY - GroundY, 36f), sand);
        shore.transform.rotation = Quaternion.LookRotation(forward);

        Vector3 middle = (points[0] + end) / 2f;
        float size = (totalLength + 160f) / 10f; // plane is 10x10 to start
        Block(PrimitiveType.Plane, new Vector3(middle.x, GroundY, middle.z), new Vector3(size, 1f, size), grass);
    }

    // palms on the grass, umbrellas on the deck
    void MakeDecor()
    {
        float deckEdge = halfWidth + wallThickness * 2f + deckWidth;
        Color[] umbrellaColours = { new Color(0.95f, 0.35f, 0.3f), new Color(1f, 0.75f, 0.2f), new Color(0.3f, 0.5f, 0.9f) };

        for (int i = 3; i < points.Count - 3; i++)
        {
            float side = Random.value < 0.5f ? -1f : 1f;

            if (Random.value < 0.45f)
            {
                Vector3 spot = Side(i, (deckEdge + Random.Range(3f, 13f)) * side, GroundY);
                if (DistanceToRiver(spot) > deckEdge + 2.5f) MakePalm(spot);
            }

            if (Random.value < 0.12f)
            {
                Vector3 spot = Side(i, (halfWidth + wallThickness + deckWidth * 0.6f) * side, DeckY);
                Block(PrimitiveType.Cylinder, spot + Vector3.up * 1.2f, new Vector3(0.08f, 1.2f, 0.08f), wall);
                Material top = NewMaterial(umbrellaColours[Random.Range(0, 3)]);
                Block(PrimitiveType.Cylinder, spot + Vector3.up * 2.4f, new Vector3(2.4f, 0.08f, 2.4f), top);
            }
        }
    }

    void MakePalm(Vector3 spot)
    {
        Transform palm = new GameObject("Palm").transform;
        palm.SetParent(built);
        palm.position = spot;
        palm.rotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));

        float height = Random.Range(4f, 6f);
        Block(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.45f, height / 2f, 0.45f), trunk, palm).transform.localPosition = Vector3.up * height / 2f;

        // 6 leaves fanned out around the top
        for (int k = 0; k < 6; k++)
        {
            Quaternion turn = Quaternion.Euler(15f, k * 60f, 0f);
            Transform piece = Block(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.6f, 0.15f, 2.6f), leaf, palm).transform;
            piece.localRotation = turn;
            piece.localPosition = Vector3.up * height + turn * Vector3.forward * 1.1f;
        }
    }

    // a basic shape. everything here is made of these
    GameObject Block(PrimitiveType type, Vector3 spot, Vector3 size, Material material, Transform parent = null)
    {
        GameObject block = GameObject.CreatePrimitive(type);
        block.transform.SetParent(parent != null ? parent : built, false);
        block.transform.position = spot;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().material = material;
        return block;
    }

    // which way the water is pushing at this spot
    public Vector3 FlowAt(Vector3 spot)
    {
        int closest = 0;
        float closestDistance = Mathf.Infinity;
        for (int i = 0; i < points.Count; i++)
        {
            float distance = Vector3.Distance(new Vector3(points[i].x, spot.y, points[i].z), spot);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = i;
            }
        }
        return directions[closest];
    }

    public float DistanceToRiver(Vector3 spot)
    {
        float closest = Mathf.Infinity;
        foreach (Vector3 p in points)
        {
            closest = Mathf.Min(closest, Vector3.Distance(new Vector3(p.x, spot.y, p.z), spot));
        }
        return closest;
    }

    public Vector3 PointAlong(float distance)
    {
        float t = Mathf.Clamp(distance / segmentLength, 0f, points.Count - 1.001f);
        int i = Mathf.FloorToInt(t);
        return Vector3.Lerp(points[i], points[i + 1], t - i);
    }

    Material NewMaterial(Color colour)
    {
        Material material = new Material(Shader.Find("Standard"));
        material.color = colour;
        material.SetFloat("_Glossiness", 0.1f);
        return material;
    }

    // same as picking transparent in the material dropdown
    void MakeSeeThrough(Material material)
    {
        material.SetFloat("_Mode", 3f);
        material.SetFloat("_Glossiness", 0.8f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = 3000;
    }

    // wavy light lines for the water
    Texture2D RippleTexture()
    {
        Texture2D texture = new Texture2D(128, 128);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float wave = Mathf.Sin(2f * Mathf.PI * (y / 128f * 3f + 0.12f * Mathf.Sin(2f * Mathf.PI * x / 128f * 2f)));
                float crest = Mathf.Pow(0.5f + 0.5f * wave, 8f);
                float c = Mathf.Lerp(0.82f, 1f, crest);
                texture.SetPixel(x, y, new Color(c, c, c, Mathf.Lerp(0.85f, 1f, crest)));
            }
        }
        texture.Apply();
        return texture;
    }
}
