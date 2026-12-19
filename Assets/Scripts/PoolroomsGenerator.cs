using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-100)]
public class PoolroomsGenerator : MonoBehaviour
{
    [Header("Scene references")]
    public Transform player;
    public GameObject entity;          // keep INACTIVE in the scene
    public ExitZone exitZone;
    public IntroCutscene intro;        // drag Intro_cutscene here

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
    public int seed = 12345;           // 0 = new layout every time

    [Header("Variety")]
    [Range(0, 1)] public float wideOpeningChance = 0.25f;   // chance a doorway becomes a wide hall opening
    public float wideOpeningWidth = 11f;

    [Header("Arches")]
    public float archRise = 1.3f;
    public int archSteps = 6;

    [Header("Sunken pools")]
    public float rimWidth = 3f;
    public int poolSteps = 4;
    public float stepDrop = 0.28f;     // keep under 0.3
    public float stepRun = 0.7f;

    [Header("Look")]
    public float lightIntensity = 3f;
    public int reflectionResolution = 64;

    class Room { public int x, z, dist = -1; public Vector3 center; public bool pool; public float floorY; }

    const float TileWorld = 2f;
    const float WaterFullY = -0.25f;

    float PoolDepth => poolSteps * stepDrop;
    float BasinHalf => roomSize / 2f - rimWidth - (poolSteps - 1) * stepRun;

    System.Random rng;
    Transform root;
    Room[,] rooms;
    bool[,] doorEast, doorNorth, wideEast, wideNorth;
    Room startRoom, exitRoom;
    GameObject hatch;
    readonly List<Transform> waterSlabs = new List<Transform>();
    readonly List<ReflectionProbe> probes = new List<ReflectionProbe>();
    readonly Dictionary<Vector3, Mesh> meshCache = new Dictionary<Vector3, Mesh>();
    Material floorMat, wallMat, ceilMat, panelMat, waterMat, valveMat, hubMat, hatchMat, copingMat;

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
        BuildIntro();
        AddAudio();
        StartCoroutine(RenderProbes());
    }

    // ---------- maze ----------
    IEnumerable<Room> Neighbours(Room r)
    {
        if (r.x < gridX - 1 && doorEast[r.x, r.z]) yield return rooms[r.x + 1, r.z];
        if (r.x > 0 && doorEast[r.x - 1, r.z]) yield return rooms[r.x - 1, r.z];
        if (r.z < gridZ - 1 && doorNorth[r.x, r.z]) yield return rooms[r.x, r.z + 1];
        if (r.z > 0 && doorNorth[r.x, r.z - 1]) yield return rooms[r.x, r.z - 1];
    }

    void BuildMaze()
    {
        rooms = new Room[gridX, gridZ];
        for (int x = 0; x < gridX; x++)
            for (int z = 0; z < gridZ; z++)
                rooms[x, z] = new Room { x = x, z = z, center = new Vector3(x * roomSize, 0, z * roomSize) };

        doorEast = new bool[gridX, gridZ];
        doorNorth = new bool[gridX, gridZ];
        wideEast = new bool[gridX, gridZ];
        wideNorth = new bool[gridX, gridZ];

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

        for (int x = 0; x < gridX; x++)
            for (int z = 0; z < gridZ; z++)
            {
                if (x < gridX - 1 && !doorEast[x, z] && rng.NextDouble() < extraDoorChance) doorEast[x, z] = true;
                if (z < gridZ - 1 && !doorNorth[x, z] && rng.NextDouble() < extraDoorChance) doorNorth[x, z] = true;
            }

        // some doorways become wide openings (long halls)
        for (int x = 0; x < gridX; x++)
            for (int z = 0; z < gridZ; z++)
            {
                if (doorEast[x, z] && rng.NextDouble() < wideOpeningChance) wideEast[x, z] = true;
                if (doorNorth[x, z] && rng.NextDouble() < wideOpeningChance) wideNorth[x, z] = true;
            }

        startRoom = rooms[0, 0];
        startRoom.dist = 0;
        exitRoom = startRoom;
        var q = new Queue<Room>();
        q.Enqueue(startRoom);
        while (q.Count > 0)
        {
            var r = q.Dequeue();
            if (r.dist > exitRoom.dist) exitRoom = r;
            foreach (var n in Neighbours(r))
                if (n.dist < 0) { n.dist = r.dist + 1; q.Enqueue(n); }
        }
    }

    // ---------- rooms ----------
    void BuildRoom(Room r)
    {
        Vector3 c = r.center;
        r.pool = r != startRoom && (r == exitRoom || rng.NextDouble() < poolChance);
        r.floorY = r.pool ? -PoolDepth : 0f;

        if (r.pool) BuildBasin(c);
        else Box("Floor", c + Vector3.down * 0.25f, new Vector3(roomSize, 0.5f, roomSize), floorMat);

        Box("Ceiling", c + Vector3.up * (wallHeight + 0.25f), new Vector3(roomSize, 0.5f, roomSize), ceilMat);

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

        // pillar patterns: 0 = four corners, 1 = corners + center, 2 = six columns
        if (r != startRoom && rng.NextDouble() < pillarChance)
        {
            float p = r.pool ? Mathf.Max(1.5f, BasinHalf - 1.5f) : q;
            float height = wallHeight - r.floorY;
            float midY = (wallHeight + r.floorY) / 2f;
            int pattern = rng.Next(3);

            var spots = new List<Vector2>();
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    spots.Add(new Vector2(sx * p, sz * p));
            if (pattern == 1) spots.Add(Vector2.zero);
            if (pattern == 2) { spots.Add(new Vector2(-p, 0)); spots.Add(new Vector2(p, 0)); }

            foreach (var s in spots)
                Box("Pillar", c + new Vector3(s.x, midY, s.y), new Vector3(1.2f, height, 1.2f), wallMat);
        }

        if (r.pool)
        {
            float w = (roomSize / 2f - rimWidth) * 2f - 0.1f;
            var water = Box("Water", c + Vector3.up * WaterFullY, new Vector3(w, 0.02f, w), waterMat, false);
            waterSlabs.Add(water.transform);
            AddProbe(c);
        }

        if (r == exitRoom)
            hatch = Box("ExitHatch", c + Vector3.up * (r.floorY + 0.04f), new Vector3(4f, 0.08f, 4f), hatchMat, false);
    }

    void BuildBasin(Vector3 c)
    {
        float half = roomSize / 2f;
        float rimHalf = half - rimWidth;
        float depth = PoolDepth;
        float prev = half;

        for (int i = 0; i < poolSteps; i++)
        {
            float inner = rimHalf - i * stepRun;
            float top = -i * stepDrop;
            Ring(c, prev, inner, top, top + depth + 0.5f, floorMat);
            prev = inner;
        }
        Box("PoolFloor", c + Vector3.down * (depth + 0.25f), new Vector3(prev * 2f, 0.5f, prev * 2f), floorMat);
        Ring(c, rimHalf + 0.4f, rimHalf, 0.06f, 0.06f, copingMat);
    }

    void Ring(Vector3 c, float outer, float inner, float top, float thick, Material mat)
    {
        float w = outer - inner;
        float mid = (outer + inner) / 2f;
        float y = top - thick / 2f;
        Box("RingS", c + new Vector3(0, y, -mid), new Vector3(outer * 2f, thick, w), mat);
        Box("RingN", c + new Vector3(0, y, mid), new Vector3(outer * 2f, thick, w), mat);
        Box("RingW", c + new Vector3(-mid, y, 0), new Vector3(w, thick, inner * 2f), mat);
        Box("RingE", c + new Vector3(mid, y, 0), new Vector3(w, thick, inner * 2f), mat);
    }

    // ---------- reflections ----------
    void AddProbe(Vector3 c)
    {
        var g = new GameObject("WaterProbe");
        g.transform.SetParent(root, false);
        g.transform.position = c + Vector3.up * 2f;
        var p = g.AddComponent<ReflectionProbe>();
        p.mode = ReflectionProbeMode.Realtime;
        p.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        p.resolution = reflectionResolution;
        p.size = new Vector3(roomSize, wallHeight + PoolDepth + 1f, roomSize);
        p.center = new Vector3(0, (wallHeight - PoolDepth) / 2f - 2f, 0);
        p.boxProjection = true;
        p.intensity = 1f;
        probes.Add(p);
    }

    IEnumerator RenderProbes()
    {
        yield return null;   // wait one frame so everything exists
        foreach (var p in probes) if (p) p.RenderProbe();
    }

    // ---------- walls and arches ----------
    void BuildWalls()
    {
        float h = roomSize / 2f;
        for (int z = 0; z < gridZ; z++)
        {
            Wall(new Vector3(-h, 0, z * roomSize), false, false);
            for (int x = 0; x < gridX; x++)
                Wall(new Vector3(x * roomSize + h, 0, z * roomSize), false,
                     x < gridX - 1 && doorEast[x, z], x < gridX - 1 && wideEast[x, z]);
        }
        for (int x = 0; x < gridX; x++)
        {
            Wall(new Vector3(x * roomSize, 0, -h), true, false);
            for (int z = 0; z < gridZ; z++)
                Wall(new Vector3(x * roomSize, 0, z * roomSize + h), true,
                     z < gridZ - 1 && doorNorth[x, z], z < gridZ - 1 && wideNorth[x, z]);
        }
    }

    void Wall(Vector3 c, bool alongX, bool door, bool wide = false)
    {
        float L = roomSize + wallThickness;
        if (!door) { Seg(c, alongX, 0, L, 0, wallHeight); return; }

        float dw = wide ? wideOpeningWidth : doorWidth;
        float side = (L - dw) / 2f;
        float off = (dw + side) / 2f;
        Seg(c, alongX, -off, side, 0, wallHeight);
        Seg(c, alongX, off, side, 0, wallHeight);

        float spring = doorHeight - archRise;
        float radius = dw / 2f;
        int steps = wide ? archSteps * 2 : archSteps;
        float rowH = archRise / steps;
        for (int i = 0; i < steps; i++)
        {
            float t = ((i + 0.5f) * rowH) / archRise;
            float halfOpen = radius * Mathf.Sqrt(1f - t * t);
            float w = radius - halfOpen;
            if (w < 0.05f) continue;
            float mid = halfOpen + w / 2f;
            Seg(c, alongX, -mid, w, spring + i * rowH, rowH);
            Seg(c, alongX, mid, w, spring + i * rowH, rowH);
        }
        Seg(c, alongX, 0, dw, doorHeight, wallHeight - doorHeight);
    }

    void Seg(Vector3 c, bool alongX, float offset, float length, float yBottom, float height)
    {
        Vector3 size = alongX ? new Vector3(length, height, wallThickness) : new Vector3(wallThickness, height, length);
        Vector3 pos = c + (alongX ? Vector3.right : Vector3.forward) * offset + Vector3.up * (yBottom + height / 2f);
        Box("Wall", pos, size, wallMat);
    }

    // ---------- valves ----------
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
            MakeValve(candidates[i].center + new Vector3(roomSize / 2f - rimWidth / 2f, 0, roomSize / 4f + 1.5f));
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
            player.rotation = Quaternion.identity;
            if (cc) cc.enabled = true;
        }

        if (exitZone)
        {
            exitZone.transform.position = exitRoom.center + Vector3.up * (exitRoom.floorY + 1.5f);
            exitZone.transform.rotation = Quaternion.identity;
            var bc = exitZone.GetComponent<BoxCollider>();
            if (bc) { bc.isTrigger = true; bc.center = Vector3.zero; bc.size = new Vector3(3.5f, 3f, 3.5f); }
        }

        var drain = root.gameObject.AddComponent<PoolDrain>();
        drain.water = waterSlabs;
        drain.waterMaterial = waterMat;
        drain.exitZone = exitZone;
        drain.exitHatch = hatch;
        drain.fullY = WaterFullY;
        drain.drainedY = -PoolDepth - 0.3f;
        drain.drainSpeed = 0.09f;
        if (hatch) hatch.SetActive(false);

        if (entity)
        {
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
                g.transform.position = list[i].center + Vector3.up * list[i].floorY;
                pts[i] = g.transform;
            }
            var ai = entity.GetComponent<EntityAI>();
            if (ai) ai.patrolPoints = pts;

            Room spawn = exitRoom;
            foreach (var r in rooms)
                if (r != startRoom && r != exitRoom && r.dist >= Mathf.Max(2, exitRoom.dist / 2)) { spawn = r; break; }
            entity.transform.position = spawn.center + Vector3.up * (spawn.floorY + 0.1f);
            entity.SetActive(true);
        }
    }

    void AddAudio()
    {
        var a = root.gameObject.AddComponent<PoolAudio>();
        a.player = player;
        if (player) a.wading = player.GetComponent<WadingEffect>();
    }

    // ---------- intro ----------
    void BuildIntro()
    {
        if (intro == null || player == null) return;
        if (intro.playerCamera == null) intro.playerCamera = player.GetComponentInChildren<Camera>();
        if (intro.player == null) intro.player = player.GetComponent<PlayerController>();
        if (intro.playerCamera == null) return;

        var route = new List<Room> { exitRoom };
        Room cur = exitRoom;
        while (cur != startRoom)
        {
            Room prev = null;
            foreach (var n in Neighbours(cur)) if (n.dist == cur.dist - 1) { prev = n; break; }
            if (prev == null) break;
            route.Add(prev);
            cur = prev;
        }

        int keep = Mathf.Min(4, route.Count);
        if (keep < 2) return;

        var positions = new List<Vector3>();
        for (int i = route.Count - keep; i < route.Count; i++)
        {
            float y = (i == route.Count - keep) ? 0.6f : 1.7f;
            positions.Add(route[i].center + Vector3.up * y);
        }
        positions[positions.Count - 1] = intro.playerCamera.transform.position;

        var pts = new Transform[positions.Count];
        for (int i = 0; i < positions.Count; i++)
        {
            var g = new GameObject("IntroWP_" + i);
            g.transform.SetParent(root, false);
            g.transform.position = positions[i];
            if (i < positions.Count - 1)
            {
                Vector3 dir = positions[i + 1] - positions[i];
                dir.y *= 0.15f;
                g.transform.rotation = Quaternion.LookRotation(dir.normalized);
            }
            else g.transform.rotation = Quaternion.identity;
            pts[i] = g.transform;
        }

        string[] lines =
        {
            "You wake up. Warm air. Wet tile. A hum behind the walls.",
            "The pools never end. Something is walking through them.",
            "Turn the valves. Drain the pool. Find the way out."
        };
        int legs = positions.Count - 1;
        var captions = new string[legs];
        for (int i = 0; i < legs; i++) captions[i] = lines[lines.Length - legs + i];

        intro.waypoints = pts;
        intro.captions = captions;
        intro.secondsPerLeg = 4.5f;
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
        copingMat = MakeMat(new Color(0.72f, 0.88f, 0.95f), tileTex, 0.7f);
        valveMat = MakeMat(new Color(0.8f, 0.1f, 0.1f), null, 0.4f);
        hubMat = MakeMat(new Color(0.95f, 0.75f, 0.1f), null, 0.4f);

        panelMat = MakeMat(Color.black, null, 0.1f);
        panelMat.EnableKeyword("_EMISSION");
        panelMat.SetColor("_EmissionColor", new Color(0.9f, 0.97f, 1f) * 2.5f);

        hatchMat = MakeMat(Color.black, null, 0.1f);
        hatchMat.EnableKeyword("_EMISSION");
        hatchMat.SetColor("_EmissionColor", new Color(0.5f, 1f, 0.7f) * 3f);

        // water: transparent, premultiplied so reflections stay strong, with moving ripples
        waterMat = MakeMat(new Color(0.55f, 0.85f, 0.95f, 0.55f), MakeWaterTexture(), 0.97f);
        waterMat.SetTexture("_BumpMap", MakeWaterNormal());
        waterMat.SetFloat("_BumpScale", 0.8f);
        waterMat.EnableKeyword("_NORMALMAP");
        waterMat.SetFloat("_Surface", 1f);
        waterMat.SetFloat("_Blend", 1f);                                   // premultiply
        waterMat.SetFloat("_SrcBlend", (float)BlendMode.One);
        waterMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        waterMat.SetFloat("_ZWrite", 0f);
        waterMat.SetOverrideTag("RenderType", "Transparent");
        waterMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        waterMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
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

    // ripple normal map (stores the normal in both RGB and the DXT5nm layout, so it works on any platform)
    Texture2D MakeWaterNormal()
    {
        const int N = 128;
        const float strength = 0.18f;
        const float TwoPi = 6.2832f;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float a1 = TwoPi * (3 * u + 2 * v);
                float a2 = TwoPi * (2 * u - 4 * v);
                float a3 = TwoPi * (5 * u + v) + 1f;
                float dhdu = 0.5f * Mathf.Cos(a1) * 3f + 0.5f * Mathf.Cos(a2) * 2f + 0.3f * Mathf.Cos(a3) * 5f;
                float dhdv = 0.5f * Mathf.Cos(a1) * 2f - 0.5f * Mathf.Cos(a2) * 4f + 0.3f * Mathf.Cos(a3) * 1f;
                var n = new Vector3(-dhdu * strength, -dhdv * strength, 1f).normalized;
                float nx = n.x * 0.5f + 0.5f, ny = n.y * 0.5f + 0.5f, nz = n.z * 0.5f + 0.5f;
                px[y * N + x] = new Color(nx, ny, nz, nx);
            }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply(true);
        return tex;
    }

    // ---------- box helper (UVs in meters so tiles never stretch) ----------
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