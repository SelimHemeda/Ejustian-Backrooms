using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;

[DefaultExecutionOrder(-100)]
public class PoolroomsGenerator : MonoBehaviour
{
    [Header("Scene references")]
    public Transform player;
    public GameObject entity;      // keep INACTIVE in the scene; turned on after the NavMesh is baked
    public ExitZone exitZone;

    [Header("Layout")]
    public int gridX = 5;
    public int gridZ = 5;
    public float roomSize = 20f;
    public float wallHeight = 4.5f;
    public float wallThickness = 0.5f;
    public float doorWidth = 5f;
    public float doorHeight = 3.4f;
    [Range(0, 1)] public float extraDoorChance = 0.3f;
    [Range(0, 1)] public float poolChance = 0.65f;
    [Range(0, 1)] public float pillarChance = 0.6f;
    public int valveCount = 4;
    public int seed = 12345;       // 0 = new layout every time you press Play

    [Header("Water")]
    public float waterFullY = 0.45f;
    public float waterDrainedY = -0.15f;

    [Header("Look")]
    public float lightIntensity = 3f;

    class Room { public int x, z, dist = -1; public Vector3 center; }

    const float TileWorld = 2f;   // the tile texture covers 2 m (4x4 tiles of 0.5 m)

    System.Random rng;
    Transform root;
    Room[,] rooms;
    bool[,] doorEast, doorNorth;
    Room startRoom, exitRoom;
    GameObject hatch;
    readonly List<Transform> waterSlabs = new List<Transform>();
    readonly Dictionary<Vector3, Mesh> meshCache = new Dictionary<Vector3, Mesh>();
    Material floorMat, wallMat, ceilMat, panelMat, waterMat, valveMat, hubMat, hatchMat;

    void Awake()
    {
        rng = seed == 0 ? new System.Random() : new System.Random(seed);
        root = new GameObject("PoolroomsLevel").transform;

        MakeMaterials();
        SetupAtmosphere();
        BuildMaze();

        foreach (var r in rooms) BuildRoom(r);
        BuildWalls();
        PlaceValves();

        var surface = root.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();

        PlaceGameplay();
    }

    // ---------- maze ----------
    void BuildMaze()
    {
        rooms = new Room[gridX, gridZ];
        for (int x = 0; x < gridX; x++)
            for (int z = 0; z < gridZ; z++)
                rooms[x, z] = new Room { x = x, z = z, center = new Vector3(x * roomSize, 0, z * roomSize) };

        doorEast = new bool[gridX, gridZ];
        doorNorth = new bool[gridX, gridZ];

        var visited = new bool[gridX, gridZ];
        var stack = new Stack<Vector2Int>();
        var dirs = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        visited[0, 0] = true;
        stack.Push(Vector2Int.zero);
        while (stack.Count > 0)
        {
            var c = stack.Peek();
            var options = new List<Vector2Int>();
            foreach (var d in dirs)
            {
                var n = c + d;
                if (n.x >= 0 && n.x < gridX && n.y >= 0 && n.y < gridZ && !visited[n.x, n.y]) options.Add(d);
            }
            if (options.Count == 0) { stack.Pop(); continue; }
            var next = c + options[rng.Next(options.Count)];
            if (next.x > c.x) doorEast[c.x, c.y] = true;
            else if (next.x < c.x) doorEast[next.x, next.y] = true;
            else if (next.y > c.y) doorNorth[c.x, c.y] = true;
            else doorNorth[next.x, next.y] = true;
            visited[next.x, next.y] = true;
            stack.Push(next);
        }

        // extra doors make loops so the maze isn't a single path
        for (int x = 0; x < gridX; x++)
            for (int z = 0; z < gridZ; z++)
            {
                if (x < gridX - 1 && !doorEast[x, z] && rng.NextDouble() < extraDoorChance) doorEast[x, z] = true;
                if (z < gridZ - 1 && !doorNorth[x, z] && rng.NextDouble() < extraDoorChance) doorNorth[x, z] = true;
            }

        // distances from the start room; the farthest room becomes the exit room
        startRoom = rooms[0, 0];
        startRoom.dist = 0;
        exitRoom = startRoom;
        var q = new Queue<Room>();
        q.Enqueue(startRoom);
        while (q.Count > 0)
        {
            var r = q.Dequeue();
            if (r.dist > exitRoom.dist) exitRoom = r;
            if (r.x < gridX - 1 && doorEast[r.x, r.z]) Visit(rooms[r.x + 1, r.z], r, q);
            if (r.x > 0 && doorEast[r.x - 1, r.z]) Visit(rooms[r.x - 1, r.z], r, q);
            if (r.z < gridZ - 1 && doorNorth[r.x, r.z]) Visit(rooms[r.x, r.z + 1], r, q);
            if (r.z > 0 && doorNorth[r.x, r.z - 1]) Visit(rooms[r.x, r.z - 1], r, q);
        }
    }

    void Visit(Room n, Room from, Queue<Room> q)
    {
        if (n.dist >= 0) return;
        n.dist = from.dist + 1;
        q.Enqueue(n);
    }

    // ---------- geometry ----------
    void BuildRoom(Room r)
    {
        Vector3 c = r.center;
        Box("Floor", c + Vector3.down * 0.25f, new Vector3(roomSize, 0.5f, roomSize), floorMat);
        Box("Ceiling", c + Vector3.up * (wallHeight + 0.25f), new Vector3(roomSize, 0.5f, roomSize), ceilMat);

        // glowing ceiling panels + one soft light per room
        float q = roomSize / 4f;
        foreach (var o in new[] { new Vector3(q, 0, 0), new Vector3(-q, 0, 0), new Vector3(0, 0, q), new Vector3(0, 0, -q) })
            Box("LightPanel", c + o + Vector3.up * (wallHeight - 0.03f), new Vector3(3.5f, 0.06f, 3.5f), panelMat, false);

        var lg = new GameObject("RoomLight");
        lg.transform.SetParent(root, false);
        lg.transform.position = c + Vector3.up * (wallHeight - 0.8f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.85f, 0.95f, 1f);
        l.intensity = lightIntensity;
        l.range = roomSize * 0.9f;
        l.shadows = LightShadows.None;

        // square pillars in the corners of the room's quarters (never in front of doors)
        if (r != startRoom && rng.NextDouble() < pillarChance)
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Box("Pillar", c + new Vector3(sx * q, wallHeight / 2f, sz * q), new Vector3(1.2f, wallHeight, 1.2f), wallMat);

        // flooded rooms
        bool pool = r != startRoom && (r == exitRoom || rng.NextDouble() < poolChance);
        if (pool)
        {
            var w = Box("Water", c + Vector3.up * waterFullY, new Vector3(roomSize - 0.1f, 0.02f, roomSize - 0.1f), waterMat, false);
            waterSlabs.Add(w.transform);
        }

        if (r == exitRoom)
        {
            hatch = Box("ExitHatch", c + Vector3.up * 0.04f, new Vector3(4f, 0.08f, 4f), hatchMat, false);
        }
    }

    void BuildWalls()
    {
        float h = roomSize / 2f;
        for (int z = 0; z < gridZ; z++)
        {
            Wall(new Vector3(-h, 0, z * roomSize), false, false);
            for (int x = 0; x < gridX; x++)
                Wall(new Vector3(x * roomSize + h, 0, z * roomSize), false, x < gridX - 1 && doorEast[x, z]);
        }
        for (int x = 0; x < gridX; x++)
        {
            Wall(new Vector3(x * roomSize, 0, -h), true, false);
            for (int z = 0; z < gridZ; z++)
                Wall(new Vector3(x * roomSize, 0, z * roomSize + h), true, z < gridZ - 1 && doorNorth[x, z]);
        }
    }

    void Wall(Vector3 c, bool alongX, bool door)
    {
        float L = roomSize + wallThickness;
        if (!door) { Seg(c, alongX, 0, L, 0, wallHeight); return; }
        float side = (L - doorWidth) / 2f;
        float off = (doorWidth + side) / 2f;
        Seg(c, alongX, -off, side, 0, wallHeight);
        Seg(c, alongX, off, side, 0, wallHeight);
        Seg(c, alongX, 0, doorWidth, doorHeight, wallHeight - doorHeight);   // lintel above the doorway
    }

    void Seg(Vector3 c, bool alongX, float offset, float length, float yBottom, float height)
    {
        Vector3 size = alongX ? new Vector3(length, height, wallThickness) : new Vector3(wallThickness, height, length);
        Vector3 pos = c + (alongX ? Vector3.right : Vector3.forward) * offset + Vector3.up * (yBottom + height / 2f);
        Box("Wall", pos, size, wallMat);
    }

    void PlaceValves()
    {
        var candidates = new List<Room>();
        foreach (var r in rooms) if (r != startRoom && r != exitRoom) candidates.Add(r);
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }
        int count = Mathf.Min(valveCount, candidates.Count);
        for (int i = 0; i < count; i++)
            MakeValve(candidates[i].center + new Vector3(roomSize / 2f - 1.6f, 0, roomSize / 4f + 1.5f));
    }

    void MakeValve(Vector3 p)
    {
        var v = new GameObject("Valve");
        v.transform.SetParent(root, false);
        v.transform.position = p;

        var ped = Box("Pedestal", p + Vector3.up * 0.45f, new Vector3(0.5f, 0.9f, 0.5f), wallMat);
        ped.transform.SetParent(v.transform);

        var wheel = new GameObject("Wheel").transform;
        wheel.SetParent(v.transform, false);
        wheel.position = p + Vector3.up * 1.0f;
        Box("BarA", wheel.position, new Vector3(0.8f, 0.05f, 0.12f), valveMat, false).transform.SetParent(wheel);
        Box("BarB", wheel.position, new Vector3(0.12f, 0.05f, 0.8f), valveMat, false).transform.SetParent(wheel);
        Box("Hub", wheel.position, new Vector3(0.22f, 0.14f, 0.22f), hubMat, false).transform.SetParent(wheel);

        var col = v.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.6f, 0);
        col.size = new Vector3(0.9f, 1.3f, 0.9f);

        v.AddComponent<ValveItem>().wheel = wheel;
    }

    // ---------- gameplay hookup ----------
    void PlaceGameplay()
    {
        var gm = FindAnyObjectByType<GameManager>();
        if (gm) gm.fusesRequired = valveCount;

        if (player)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            player.position = startRoom.center + Vector3.up * 1.1f;
            if (cc) cc.enabled = true;
        }

        if (exitZone)
        {
            exitZone.transform.position = exitRoom.center + Vector3.up * 1.5f;
            exitZone.transform.rotation = Quaternion.identity;
            var bc = exitZone.GetComponent<BoxCollider>();
            if (bc) { bc.isTrigger = true; bc.center = Vector3.zero; bc.size = new Vector3(3.5f, 3f, 3.5f); }
        }

        var drain = root.gameObject.AddComponent<PoolDrain>();
        drain.water = waterSlabs;
        drain.waterMaterial = waterMat;
        drain.exitZone = exitZone;
        drain.exitHatch = hatch;
        drain.fullY = waterFullY;
        drain.drainedY = waterDrainedY;
        if (hatch) hatch.SetActive(false);

        if (entity)
        {
            // patrol every room in a random order
            var list = new List<Room>();
            foreach (var r in rooms) list.Add(r);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            var pts = new Transform[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var g = new GameObject("Patrol_" + i);
                g.transform.SetParent(root, false);
                g.transform.position = list[i].center;
                pts[i] = g.transform;
            }
            var ai = entity.GetComponent<EntityAI>();
            if (ai) ai.patrolPoints = pts;

            // spawn it in a room roughly halfway through the maze
            Room spawn = exitRoom;
            foreach (var r in rooms)
                if (r != startRoom && r != exitRoom && r.dist >= Mathf.Max(2, exitRoom.dist / 2)) { spawn = r; break; }
            entity.transform.position = spawn.center + Vector3.up * 0.1f;
            entity.SetActive(true);
        }
    }

    // ---------- look ----------
    void SetupAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.72f, 0.88f, 0.93f);
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.68f, 0.74f);
    }

    void MakeMaterials()
    {
        var tileTex = MakeTileTexture();
        floorMat = MakeMat(Color.white, tileTex, 0.8f);
        wallMat = MakeMat(new Color(0.95f, 0.97f, 0.98f), tileTex, 0.35f);
        ceilMat = MakeMat(new Color(0.85f, 0.88f, 0.9f), tileTex, 0.1f);
        valveMat = MakeMat(new Color(0.8f, 0.1f, 0.1f), null, 0.4f);
        hubMat = MakeMat(new Color(0.95f, 0.75f, 0.1f), null, 0.4f);

        panelMat = MakeMat(Color.black, null, 0.1f);
        panelMat.EnableKeyword("_EMISSION");
        panelMat.SetColor("_EmissionColor", new Color(0.9f, 0.97f, 1f) * 2.5f);

        hatchMat = MakeMat(Color.black, null, 0.1f);
        hatchMat.EnableKeyword("_EMISSION");
        hatchMat.SetColor("_EmissionColor", new Color(0.5f, 1f, 0.7f) * 3f);

        waterMat = MakeMat(new Color(0.55f, 0.85f, 0.95f, 0.55f), MakeWaterTexture(), 0.95f);
        waterMat.SetFloat("_Surface", 1f);
        waterMat.SetFloat("_Blend", 0f);
        waterMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        waterMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        waterMat.SetFloat("_ZWrite", 0f);
        waterMat.SetOverrideTag("RenderType", "Transparent");
        waterMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        waterMat.SetShaderPassEnabled("ShadowCaster", false);
        waterMat.renderQueue = (int)RenderQueue.Transparent;
    }

    Material MakeMat(Color c, Texture tex, float smooth)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Smoothness", smooth);
        return m;
    }

    Texture2D MakeTileTexture()
    {
        const int N = 256, tile = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                bool grout = (x % tile) < 3 || (y % tile) < 3;
                float shade = (((x / tile) * 7 + (y / tile) * 13) % 5) * 0.008f;
                px[y * N + x] = grout ? new Color(0.66f, 0.74f, 0.78f)
                                      : new Color(0.93f - shade, 0.97f - shade, 0.98f - shade);
            }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 8;
        tex.Apply(true);
        return tex;
    }

    Texture2D MakeWaterTexture()
    {
        const int N = 128;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float n = 0.5f + 0.25f * Mathf.Sin(6.2832f * (3 * u + 2 * v)) + 0.25f * Mathf.Sin(6.2832f * (2 * u - 4 * v));
                float g = 0.75f + 0.25f * n;
                px[y * N + x] = new Color(g, g, 1f, 1f);
            }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply(true);
        return tex;
    }

    // ---------- box helper (UVs are in meters so tiles never stretch) ----------
    GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, bool collider = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        go.AddComponent<MeshFilter>().sharedMesh = GetBox(size);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    Mesh GetBox(Vector3 size)
    {
        if (meshCache.TryGetValue(size, out var cached)) return cached;

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };

        for (int k = 0; k < 3; k++)
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Vector3 n = axes[k] * sgn;
                Vector3 u = axes[(k + 1) % 3], v = axes[(k + 2) % 3];
                if (sgn < 0) { var t = u; u = v; v = t; }
                float w = Mathf.Abs(Vector3.Dot(u, size)), h = Mathf.Abs(Vector3.Dot(v, size));
                Vector3 c = n * (Mathf.Abs(Vector3.Dot(axes[k], size)) * 0.5f);
                Vector3 du = u * (w * 0.5f), dv = v * (h * 0.5f);
                int i0 = verts.Count;
                verts.Add(c - du - dv); verts.Add(c + du - dv); verts.Add(c + du + dv); verts.Add(c - du + dv);
                for (int i = 0; i < 4; i++) norms.Add(n);
                uvs.Add(new Vector2(0, 0));
                uvs.Add(new Vector2(w / TileWorld, 0));
                uvs.Add(new Vector2(w / TileWorld, h / TileWorld));
                uvs.Add(new Vector2(0, h / TileWorld));
                tris.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
            }

        var m = new Mesh { name = "Box" };
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        meshCache[size] = m;
        return m;
    }
}