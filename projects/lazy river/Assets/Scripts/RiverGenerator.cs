using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// new lazy river every time you hit play, and every time you beat the boss
// always heads the same general way and wiggles left/right with perlin noise so it never crosses itself
// first river heads +z, every lap after that heads back out of the last boss room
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
    public float roomWidth = 30f;    // the shallow rooms at both ends
    public float roomLength = 24f;
    public int keepSegments = 12;    // how much of the old river the next lap goes back over, about what you can see from the room

    public List<Vector3> points = new List<Vector3>();
    public List<Vector3> directions = new List<Vector3>();
    public float totalLength;
    public Vector3 startSpot;         // middle of the first room, where he gets put
    public Vector3 endSpot;           // middle of the last room
    public System.Action onGenerated; // camera listens to this

    public bool keepGuy;              // true while making the next lap, so he doesn't get sent back to the start

    private Transform built;
    private Vector3 startPoint = Vector3.zero;       // where the river leaves the first room
    private Vector3 startHeading = Vector3.forward;  // which way it leaves
    private List<Vector3> oldRiver = new List<Vector3>(); // last lap's river backwards, empty on the first one
    private Material water, roomWater, roomFloor, stripe, floor, wall, deck, grass, sand, trunk, leaf, rope, brass;

    // heights
    private const float WaterY = 0f;
    private const float FloorY = -1.2f;
    private const float ShallowY = -0.4f; // room floor
    private const float DeckY = 0.5f;
    private const float GroundY = -1.3f;
    private const float LineWidth = 8.5f; // the waiting line pad next to each room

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
        // shallow end: clearer water that doesn't move, tiles you can see through it
        roomWater = new Material(water);
        roomWater.color = new Color(0.45f, 0.88f, 0.95f, 0.3f);
        roomWater.mainTextureScale = new Vector2(roomWidth, roomLength) / 8f;
        roomFloor = NewMaterial(new Color(0.75f, 0.95f, 1f));
        roomFloor.mainTexture = TileTexture();
        roomFloor.mainTextureScale = new Vector2(roomWidth, roomLength) / 1.5f;
        stripe = NewMaterial(new Color(0.1f, 0.25f, 0.6f));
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

        // same room at the start and the end, so you know you went all the way through
        MakeRoom(points[0], -directions[0], directions[0]);
        MakeRoom(points[points.Count - 1], directions[directions.Count - 1], directions[directions.Count - 1]);
        startSpot = points[0] - directions[0] * roomLength / 2f;
        endSpot = points[points.Count - 1] + directions[directions.Count - 1] * roomLength / 2f;

        // line of people next to both rooms. the boss room's line is the same one the next lap starts with
        MakeWaitingLine(points[0], -directions[0]);
        MakeWaitingLine(points[points.Count - 1], directions[directions.Count - 1]);
        MakeEnds();
        MakeDecor();

        if (onGenerated != null) onGenerated();
    }

    // beat the boss = new river going back out the way he came in
    // the boss room turns into the first room of the new one, and he stays right where he is
    public void NextLap()
    {
        oldRiver = new List<Vector3>(points);
        oldRiver.Reverse();
        startPoint = oldRiver[0];
        startHeading = -directions[directions.Count - 1];
        keepGuy = true;
        Generate();
        keepGuy = false;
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
        Vector3 spot = startPoint;
        int follow = Mathf.Min(keepSegments, oldRiver.Count - 2); // -2 = no old river, first lap
        float followAngle = 0f;

        for (int i = 0; i <= segments; i++)
        {
            // new lap: first stretch goes right back over the old river so nothing you can see from the room changes
            if (i <= follow)
            {
                spot = oldRiver[i];
                followAngle = Vector3.SignedAngle(startHeading, oldRiver[i + 1] - oldRiver[i], Vector3.up);
            }
            points.Add(spot);

            float wiggle = Mathf.Clamp((Mathf.PerlinNoise(noiseStart, i * 0.06f) * 2f - 1f) * 1.6f, -1f, 1f);
            float angle = wiggle * maxBend * Mathf.Clamp01(i / 6f); // straight-ish at the start
            if (follow >= 0) angle = Mathf.Lerp(followAngle, angle, Mathf.Clamp01((i - follow) / 6f)); // ease off the old river into the new one
            spot += Quaternion.Euler(0f, angle, 0f) * startHeading * segmentLength;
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

        // the end room is big, keep the rest of the river away from it too
        Vector3 room = points[points.Count - 1] + directions[directions.Count - 1] * roomLength / 2f;
        float reach = Mathf.Max(roomWidth, roomLength) / 2f + wallThickness + deckWidth + gap / 2f;
        for (int i = 0; i < points.Count - 10; i++)
        {
            if (Vector3.Distance(points[i], room) < reach) return true;
        }

        // and away from the waiting line pads next to both rooms
        Vector3 startPad = LinePad(points[0], -directions[0]);
        Vector3 endPad = LinePad(points[points.Count - 1], directions[directions.Count - 1]);
        foreach (Vector3 p in points)
        {
            if (Vector3.Distance(p, startPad) < 13f + gap / 2f || Vector3.Distance(p, endPad) < 13f + gap / 2f) return true;
        }
        return false;
    }

    // middle of the waiting line pad that sits along a room's side
    Vector3 LinePad(Vector3 mouth, Vector3 outward)
    {
        Vector3 side = new Vector3(outward.z, 0f, -outward.x);
        return mouth + side * (roomWidth / 2f + wallThickness + deckWidth + LineWidth / 2f) + outward * roomLength / 2f;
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

    // big open shallow pool. mouth = where the river comes in, outward = away from the river
    // flow = which way the river's going there, so the writing faces the camera
    // boss fight goes in the end one later
    void MakeRoom(Vector3 mouth, Vector3 outward, Vector3 flow)
    {
        Transform room = new GameObject("Room").transform;
        room.SetParent(built);
        room.position = mouth;
        room.rotation = Quaternion.LookRotation(outward);

        float halfRoom = roomWidth / 2f;
        float outerEdge = halfRoom + wallThickness;

        // floor + water. he floats over these so turn off their colliders
        RoomPiece(room, 0f, roomLength / 2f, roomWidth, roomLength, GroundY, ShallowY, roomFloor).GetComponent<Collider>().enabled = false;
        // dark line on the floor where it drops off into the deep river
        RoomPiece(room, 0f, 1.2f, roomWidth, 0.5f, ShallowY, ShallowY + 0.02f, stripe).GetComponent<Collider>().enabled = false;
        GameObject surface = RoomPiece(room, 0f, roomLength / 2f, roomWidth, roomLength, WaterY - 0.02f, WaterY, roomWater);
        surface.GetComponent<Collider>().enabled = false;
        surface.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (int side = -1; side <= 1; side += 2)
        {
            // wall on each side of the opening, then the side walls, then sand around the outside
            RoomPiece(room, side * (halfWidth + outerEdge) / 2f, wallThickness / 2f, outerEdge - halfWidth, wallThickness, GroundY, DeckY, wall);
            RoomPiece(room, side * (halfRoom + wallThickness / 2f), roomLength / 2f, wallThickness, roomLength, GroundY, DeckY, wall);
            RoomPiece(room, side * (outerEdge + deckWidth / 2f), (roomLength + wallThickness) / 2f, deckWidth, roomLength + wallThickness, GroundY, DeckY, sand);
            DepthMarker(room, side * (outerEdge + deckWidth / 2f), roomLength / 2f, flow);
        }
        RoomPiece(room, 0f, roomLength + wallThickness / 2f, roomWidth + wallThickness * 2f, wallThickness, GroundY, DeckY, wall);
        RoomPiece(room, 0f, roomLength + wallThickness + deckWidth / 2f, 2f * (outerEdge + deckWidth), deckWidth, GroundY, DeckY, sand);
        DepthMarker(room, 0f, roomLength + wallThickness + deckWidth / 2f, flow);
    }

    // "3 FT" painted on the deck like a real pool
    void DepthMarker(Transform room, float x, float z, Vector3 flow)
    {
        TextMesh label = new GameObject("Depth").AddComponent<TextMesh>();
        label.transform.SetParent(room, false);
        label.transform.position = room.TransformPoint(new Vector3(x, DeckY + 0.02f, z));
        label.transform.rotation = Quaternion.LookRotation(Vector3.down, flow); // flat on the deck, top of the text up the screen
        label.text = "3 FT";
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().material = label.font.material;
        label.fontSize = 64;
        label.characterSize = 0.25f;
        label.anchor = TextAnchor.MiddleCenter;
        label.color = new Color(0.1f, 0.25f, 0.6f);
        label.gameObject.AddComponent<FaceCamera>();
    }

    // a box in the room's own directions. x = sideways, z = how far in from the river
    GameObject RoomPiece(Transform room, float x, float z, float width, float length, float bottom, float top, Material material)
    {
        Vector3 spot = room.TransformPoint(new Vector3(x, (bottom + top) / 2f, z));
        return Block(PrimitiveType.Cube, spot, new Vector3(width, top - bottom, length), material, room);
    }

    // pad with a zigzag rope line full of people waiting to get in. runs along one side of a room
    // mouth = where the river meets the room, outward = away from the river
    // always the same side for the same room, so the boss room's line is still there when it becomes the next start
    void MakeWaitingLine(Vector3 mouth, Vector3 outward)
    {
        Vector3 side = new Vector3(outward.z, 0f, -outward.x);
        float edge = roomWidth / 2f + wallThickness + deckWidth; // outside edge of the sand
        float length = roomLength + wallThickness;
        Vector3 Spot(float outFromSand, float along) => mouth + side * (edge + outFromSand) + outward * along + Vector3.up * DeckY;

        GameObject pad = Block(PrimitiveType.Cube, Spot(LineWidth / 2f, length / 2f) + Vector3.up * (GroundY - DeckY) / 2f,
            new Vector3(LineWidth, DeckY - GroundY, length), deck);
        pad.transform.rotation = Quaternion.LookRotation(outward);

        // two ropes running the length of the room, gaps at opposite ends so the line snakes back and forth
        for (int row = 0; row < 2; row++)
        {
            float from = row == 0 ? 0.5f : 4.5f;
            Vector3 a = Spot(2.8f * (row + 1), from);
            Vector3 b = Spot(2.8f * (row + 1), from + length - 5f);
            Block(PrimitiveType.Cylinder, a + Vector3.up * 0.5f, new Vector3(0.15f, 0.5f, 0.15f), brass);
            Block(PrimitiveType.Cylinder, b + Vector3.up * 0.5f, new Vector3(0.15f, 0.5f, 0.15f), brass);
            Block(PrimitiveType.Cube, (a + b) / 2f + Vector3.up * 0.9f, new Vector3(0.08f, 0.08f, length - 5f), rope).transform.rotation = Quaternion.LookRotation(outward);
        }

        // people standing in the 3 lanes. same people every time for the same spot
        FloaterSpawner spawner = GetComponent<FloaterSpawner>();
        if (spawner == null) return; // no pictures to use
        Vector3 seedSpot = Spot(0f, 0f);
        System.Random pick = new System.Random(Mathf.RoundToInt(seedSpot.x * 31f + seedSpot.z * 17f));
        for (int lane = 0; lane < 3; lane++)
        {
            for (float along = 1.5f; along < length - 1f; along += 2.4f)
            {
                if (pick.NextDouble() < 0.25f) continue; // a few gaps so it's not perfect
                int type = pick.Next(spawner.sprites.Length);
                Transform person = new GameObject("Person In Line").transform;
                person.SetParent(built);
                person.position = Spot(1.4f + lane * 2.8f, along + (float)pick.NextDouble() * 0.5f); // lanes between the ropes
                FlatPicture.Make(spawner.sprites[type], person, 0.05f, spawner.sizes[type] * 0.7f).gameObject.AddComponent<FaceCamera>();
            }
        }
    }

    // grass under everything
    void MakeEnds()
    {
        Vector3 end = points[points.Count - 1];
        Vector3 middle = (points[0] + end) / 2f;
        float size = (totalLength + 160f) / 10f; // plane is 10x10 to start
        Block(PrimitiveType.Plane, new Vector3(middle.x, GroundY, middle.z), new Vector3(size, 1f, size), grass);
    }

    // palms on the grass, umbrellas on the deck
    void MakeDecor()
    {
        float deckEdge = halfWidth + wallThickness * 2f + deckWidth;
        Color[] umbrellaColours = { new Color(0.95f, 0.35f, 0.3f), new Color(1f, 0.75f, 0.2f), new Color(0.3f, 0.5f, 0.9f) };

        // nothing near the rooms, so a new lap doesn't move palms around where you can see
        for (int i = keepSegments; i < points.Count - keepSegments; i++)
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
        int closest = Closest(spot);

        // past either end = in one of the rooms, still water there
        int last = points.Count - 1;
        if (closest == 0 && Vector3.Dot(spot - points[0], directions[0]) < 0f) return Vector3.zero;
        if (closest == last && Vector3.Dot(spot - points[last], directions[last]) > 0f) return Vector3.zero;
        return directions[closest];
    }

    // which way the river's going here, even in the rooms. camera turns to match this
    public Vector3 HeadingAt(Vector3 spot)
    {
        return directions[Closest(spot)];
    }

    // number of the river point nearest to this spot
    int Closest(Vector3 spot)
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
        return closest;
    }

    // no current = he's in one of the rooms. also gives back the middle of whichever one
    public bool InRoom(Vector3 spot, out Vector3 middle)
    {
        middle = Vector3.Distance(spot, startSpot) < Vector3.Distance(spot, endSpot) ? startSpot : endSpot;
        return FlowAt(spot) == Vector3.zero;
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

    // pool tiles, white with thin grey lines between them
    Texture2D TileTexture()
    {
        Texture2D texture = new Texture2D(32, 32);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float c = x < 2 || y < 2 ? 0.75f : 1f;
                texture.SetPixel(x, y, new Color(c, c, c));
            }
        }
        texture.Apply();
        return texture;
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
