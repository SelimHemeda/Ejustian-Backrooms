using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Place in Assets/Editor/. Then use the menu: Backrooms > Build Level 2 Garage
public static class Level2Builder
{
    // ---------- Materials ----------
    static Material Mat(string name, Color c, float smooth = 0.15f, float metal = 0f, Color? emission = null)
    {
        string path = $"Assets/Materials/Garage_{name}.mat";
        AssetDatabase.DeleteAsset(path);
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------- Helpers ----------
    static Transform Group(string name, Transform parent = null)
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent, false);
        return g.transform;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, float yaw = 0f, bool isStatic = true)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localEulerAngles = new Vector3(0, yaw, 0);
        if (mat) go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = isStatic;
        return go;
    }

    static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, float yaw = 0f, bool isStatic = true)
        => Prim(PrimitiveType.Cube, name, parent, pos, scale, mat, yaw, isStatic);

    static Light MakeLight(string name, Transform parent, Vector3 pos, LightType type, Color c, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = type;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // ---------- UI helpers ----------
    static TextMeshProUGUI Txt(string name, Transform parent, string text, int size, TextAlignmentOptions align,
                               Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        return t;
    }

    static Slider Bar(string name, Transform parent, Vector2 pos, Color fill)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(300, 18);

        var f = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(go.transform, false);
        var fr = f.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        f.GetComponent<Image>().color = fill;

        var s = go.AddComponent<Slider>();
        s.fillRect = fr; s.minValue = 0; s.maxValue = 1; s.value = 1;
        s.interactable = false; s.transition = Selectable.Transition.None;
        return s;
    }

    // ---------- Main ----------
    [MenuItem("Backrooms/Build Level 2 Garage")]
    public static void Build()
    {
        if (TMP_Settings.instance == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro missing",
                "Import TMP Essentials first:\nWindow > TextMeshPro > Import TMP Essential Resources, then run this again.", "OK");
            return;
        }
        Type surfaceType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        if (surfaceType == null)
        {
            EditorUtility.DisplayDialog("AI Navigation package missing",
                "Install it: Window > Package Manager > Unity Registry > AI Navigation > Install. Then run this again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Materials (swap the colors for AmbientCG textures later)
        var floorM = Mat("Floor", new Color(0.30f, 0.30f, 0.30f), 0.35f);
        var wallM = Mat("Wall", new Color(0.36f, 0.36f, 0.34f), 0.1f);
        var ceilM = Mat("Ceiling", new Color(0.22f, 0.22f, 0.22f), 0.05f);
        var pillarM = Mat("Pillar", new Color(0.33f, 0.33f, 0.32f), 0.1f);
        var carM = Mat("Car", new Color(0.08f, 0.09f, 0.12f), 0.6f, 0.3f);
        var lineM = Mat("Line", new Color(0.85f, 0.85f, 0.8f), 0.1f);
        var metalM = Mat("Metal", new Color(0.45f, 0.45f, 0.5f), 0.6f, 0.9f);
        var crateM = Mat("Crate", new Color(0.35f, 0.25f, 0.15f), 0.1f);
        var lampM = Mat("Lamp", new Color(1f, 0.95f, 0.8f), 0.2f, 0f, new Color(2.2f, 2f, 1.6f));
        var fuseM = Mat("Fuse", new Color(1f, 0.8f, 0.1f), 0.3f, 0f, new Color(1.6f, 1.1f, 0.1f));
        var battM = Mat("Battery", new Color(0.1f, 0.8f, 0.4f), 0.3f, 0f, new Color(0.1f, 0.9f, 0.4f));
        var buttonM = Mat("Button", new Color(0.8f, 0.1f, 0.1f), 0.3f, 0f, new Color(1.2f, 0.1f, 0.1f));
        var entityM = Mat("Entity", new Color(0.02f, 0.02f, 0.02f), 0.2f);
        var eyeM = Mat("Eye", Color.red, 0.2f, 0f, new Color(4f, 0.1f, 0.1f));

        // ---------- Garage geometry ----------
        var garage = Group("Garage").gameObject;
        var shell = Group("Shell", garage.transform);
        Cube("Floor", shell, new Vector3(0, -0.5f, 0), new Vector3(40, 1, 30), floorM);
        Cube("Ceiling", shell, new Vector3(0, 3.5f, 0), new Vector3(40, 1, 30), ceilM);
        Cube("Wall_N", shell, new Vector3(0, 1.5f, 15.5f), new Vector3(42, 3, 1), wallM);
        Cube("Wall_S", shell, new Vector3(0, 1.5f, -15.5f), new Vector3(42, 3, 1), wallM);
        Cube("Wall_E", shell, new Vector3(20.5f, 1.5f, 0), new Vector3(1, 3, 30), wallM);
        Cube("Wall_W", shell, new Vector3(-20.5f, 1.5f, 0), new Vector3(1, 3, 30), wallM);

        // Interior walls: storage room (NW), hiding nook (S), stairwell room (SE), two baffles
        var walls = Group("InteriorWalls", garage.transform);
        Cube("Storage_S", walls, new Vector3(-17.5f, 1.5f, 7), new Vector3(5, 3, 0.4f), wallM);
        Cube("Storage_E", walls, new Vector3(-11, 1.5f, 11), new Vector3(0.4f, 3, 8), wallM);
        Cube("Nook_A", walls, new Vector3(0, 1.5f, -11), new Vector3(10, 3, 0.4f), wallM);
        Cube("Nook_B", walls, new Vector3(-5, 1.5f, -13), new Vector3(0.4f, 3, 4), wallM);
        Cube("Stair_N", walls, new Vector3(13, 1.5f, -6), new Vector3(6, 3, 0.4f), wallM);
        Cube("Stair_W", walls, new Vector3(10, 1.5f, -10.5f), new Vector3(0.4f, 3, 9), wallM);
        Cube("Baffle_1", walls, new Vector3(-6, 1.5f, -3), new Vector3(8, 3, 0.4f), wallM);
        Cube("Baffle_2", walls, new Vector3(6, 1.5f, 4), new Vector3(8, 3, 0.4f), wallM);

        // Pillars (4 x 3 grid)
        var pillars = Group("Pillars", garage.transform);
        foreach (float x in new[] { -12f, -4f, 4f, 12f })
            foreach (float z in new[] { -8f, 0f, 8f })
                Cube($"Pillar_{x}_{z}", pillars, new Vector3(x, 1.5f, z), new Vector3(0.9f, 3, 0.9f), pillarM);

        // Cars (x, z, yaw)
        var cars = Group("Cars", garage.transform);
        float[,] carData = {
            { -18, -4, 0 }, { -8.5f, 13.5f, 90 }, { -2.5f, 13.5f, 90 }, { 5.5f, 13.5f, 90 }, { 11.5f, 13.5f, 90 },
            { 14, 0, 0 }, { -6, 6, 0 }, { 1, -4, 90 } };
        for (int i = 0; i < carData.GetLength(0); i++)
        {
            var car = Group($"Car_{i}", cars);
            car.localPosition = new Vector3(carData[i, 0], 0, carData[i, 1]);
            car.localEulerAngles = new Vector3(0, carData[i, 2], 0);
            Cube("Body", car, new Vector3(0, 0.6f, 0), new Vector3(2, 0.9f, 4.5f), carM);
            Cube("Cabin", car, new Vector3(0, 1.35f, -0.2f), new Vector3(1.7f, 0.6f, 2.4f), carM);
        }

        // Parking lines
        var lines = Group("ParkingLines", garage.transform);
        for (float x = -12; x <= 15; x += 3)
            Cube("Line", lines, new Vector3(x, 0.01f, 13.5f), new Vector3(0.12f, 0.02f, 4.6f), lineM);

        // Elevator static parts (east wall, around z = 11.5)
        var elev = Group("ElevatorShell", garage.transform);
        Cube("Cabin_N", elev, new Vector3(18.55f, 1.5f, 13.25f), new Vector3(2.9f, 3, 0.5f), metalM);
        Cube("Cabin_S", elev, new Vector3(18.55f, 1.5f, 9.75f), new Vector3(2.9f, 3, 0.5f), metalM);
        Cube("Lintel", elev, new Vector3(17, 2.75f, 11.5f), new Vector3(0.2f, 0.5f, 3f), metalM);

        // ---------- Bake NavMesh (static geometry only) ----------
        var surface = garage.AddComponent(surfaceType);
        bool baked = false;
        try
        {
            surfaceType.GetMethod("BuildNavMesh").Invoke(surface, null);
            var data = surfaceType.GetProperty("navMeshData").GetValue(surface) as UnityEngine.Object;
            if (data != null && !AssetDatabase.Contains(data))
            {
                AssetDatabase.DeleteAsset("Assets/Scenes/Level2_NavMesh.asset");
                AssetDatabase.CreateAsset(data, "Assets/Scenes/Level2_NavMesh.asset");
            }
            baked = data != null;
        }
        catch (Exception e) { Debug.LogWarning("NavMesh bake failed: " + e.Message); }

        // ---------- Atmosphere ----------
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.012f, 0.012f, 0.015f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.06f;
        RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.025f);

        // ---------- Ceiling lights (flickering) ----------
        var lamps = Group("CeilingLights");
        Vector3[] lampPos = {
            new Vector3(-15.5f, 2.95f, -11), new Vector3(0, 2.95f, 10), new Vector3(12, 2.95f, -3),
            new Vector3(-14, 2.95f, 11), new Vector3(14, 2.95f, 10) };
        foreach (var p in lampPos)
        {
            var fx = Cube("Fixture", lamps, p, new Vector3(0.9f, 0.08f, 0.3f), lampM, 0, false);
            var l = MakeLight("Light", fx.transform, new Vector3(0, -0.3f, 0), LightType.Point, new Color(1f, 0.9f, 0.7f), 1.5f, 9f);
            var gl = l.gameObject.AddComponent<GarageLight>();
            gl.baseIntensity = 1.5f;
            gl.emissiveRenderer = fx.GetComponent<Renderer>();
        }

        // ---------- Elevator (doors, button, exit trigger) ----------
        var doorsRoot = Group("ElevatorDoors");
        doorsRoot.position = new Vector3(17, 0, 11.5f);
        doorsRoot.eulerAngles = new Vector3(0, 90, 0);
        var leftDoor = Cube("DoorLeft", doorsRoot, new Vector3(-0.75f, 1.25f, 0), new Vector3(1.5f, 2.5f, 0.2f), metalM, 0, false);
        var rightDoor = Cube("DoorRight", doorsRoot, new Vector3(0.75f, 1.25f, 0), new Vector3(1.5f, 2.5f, 0.2f), metalM, 0, false);

        var indicator = MakeLight("ElevatorIndicator", null, new Vector3(18.5f, 2.7f, 11.5f), LightType.Point, Color.red, 1.2f, 5f);

        var button = Cube("ElevatorButton", null, new Vector3(16.5f, 0.6f, 9.2f), new Vector3(0.3f, 1.2f, 0.3f), buttonM, 0, false);
        var eb = button.AddComponent<ElevatorButton>();
        eb.leftDoor = leftDoor.transform;
        eb.rightDoor = rightDoor.transform;
        eb.openDistance = 1.2f;
        eb.indicator = indicator;

        var exit = new GameObject("ExitZone");
        exit.transform.position = new Vector3(18.5f, 1.25f, 11.5f);
        var bc = exit.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.size = new Vector3(2.4f, 2.5f, 2.4f);
        eb.exitZone = exit.AddComponent<ExitZone>();

        // ---------- Player ----------
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(-15.5f, 1.05f, -12);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.35f; cc.center = Vector3.zero;
        var pc = player.AddComponent<PlayerController>();

        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        camGO.transform.SetParent(player.transform, false);
        camGO.transform.localPosition = new Vector3(0, 0.65f, 0);
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.fieldOfView = 70; cam.nearClipPlane = 0.05f;
        camGO.AddComponent<AudioListener>();
        camGO.AddComponent<Interactor>();
        pc.cameraHolder = camGO.transform;

        var fl = MakeLight("Flashlight", camGO.transform, new Vector3(0.15f, -0.1f, 0.2f), LightType.Spot, new Color(1f, 0.96f, 0.85f), 6f, 20f);
        fl.spotAngle = 50f; fl.innerSpotAngle = 30f; fl.shadows = LightShadows.Soft;
        fl.gameObject.AddComponent<Flashlight>();

        // ---------- Fuses (on crates, each with a faint glow) ----------
        var fuses = Group("Fuses");
        Vector3[] fusePos = { new Vector3(-18, 0, 13.5f), new Vector3(9, 0, -1), new Vector3(18.5f, 0, -13.5f) };
        for (int i = 0; i < fusePos.Length; i++)
        {
            Cube($"Crate_{i}", fuses, fusePos[i] + new Vector3(0, 0.25f, 0), new Vector3(0.5f, 0.5f, 0.5f), crateM);
            var f = Prim(PrimitiveType.Cylinder, $"Fuse_{i}", fuses, fusePos[i] + new Vector3(0, 0.68f, 0), new Vector3(0.22f, 0.18f, 0.22f), fuseM, 0, false);
            f.AddComponent<FuseItem>();
            MakeLight("Glow", f.transform, new Vector3(0, 1f, 0), LightType.Point, new Color(1f, 0.8f, 0.2f), 0.6f, 3f);
        }

        // ---------- Batteries ----------
        var batts = Group("Batteries");
        Vector3[] battPos = { new Vector3(-10, 0.15f, -6), new Vector3(0, 0.15f, 8), new Vector3(10, 0.15f, -2), new Vector3(15, 0.15f, -12) };
        for (int i = 0; i < battPos.Length; i++)
        {
            var b = Cube($"Battery_{i}", batts, battPos[i], new Vector3(0.2f, 0.3f, 0.2f), battM, 0, false);
            b.AddComponent<BatteryItem>();
        }

        // ---------- Patrol points + Entity ----------
        var pp = Group("PatrolPoints");
        Vector3[] ppPos = { new Vector3(-14, 0, 11), new Vector3(0, 0, 12), new Vector3(8, 0, 9), new Vector3(16, 0, 5),
                            new Vector3(14, 0, -10), new Vector3(2, 0, -7), new Vector3(-8, 0, -7), new Vector3(-16, 0, 0) };
        var ppList = new Transform[ppPos.Length];
        for (int i = 0; i < ppPos.Length; i++)
        {
            var g = new GameObject($"Patrol_{i}");
            g.transform.SetParent(pp, false);
            g.transform.position = ppPos[i];
            ppList[i] = g.transform;
        }

        var ent = Prim(PrimitiveType.Capsule, "Entity", null, new Vector3(0, 1.2f, 0), new Vector3(0.8f, 1.2f, 0.8f), entityM, 0, false);
        UnityEngine.Object.DestroyImmediate(ent.GetComponent<Collider>());
        foreach (float ex in new[] { -0.15f, 0.15f })
        {
            var eye = Prim(PrimitiveType.Sphere, "Eye", ent.transform, new Vector3(ex, 0.6f, 0.42f), new Vector3(0.12f, 0.08f, 0.1f), eyeM, 0, false);
            UnityEngine.Object.DestroyImmediate(eye.GetComponent<Collider>());
        }
        var agent = ent.AddComponent<NavMeshAgent>();
        agent.baseOffset = 1.2f; agent.radius = 0.4f; agent.height = 2.4f; agent.acceleration = 14f;
        var ai = ent.AddComponent<EntityAI>();
        ai.player = player.transform;
        ai.patrolPoints = ppList;

        // ---------- HUD ----------
        var canvasGO = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        var hud = canvasGO.AddComponent<HUD>();
        var ct = canvasGO.transform;

        hud.objectiveText = Txt("Objective", ct, "Find the fuses: 0/3", 38, TextAlignmentOptions.TopLeft,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -25), new Vector2(900, 60));
        hud.timerText = Txt("Timer", ct, "00:00", 38, TextAlignmentOptions.TopRight,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -25), new Vector2(300, 60));
        hud.promptText = Txt("Prompt", ct, "", 36, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 170), new Vector2(1200, 60));
        Txt("StaminaLabel", ct, "STAMINA", 22, TextAlignmentOptions.BottomLeft,
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 88), new Vector2(300, 30));
        hud.staminaBar = Bar("StaminaBar", ct, new Vector2(30, 66), new Color(0.3f, 0.8f, 0.3f));
        Txt("BatteryLabel", ct, "BATTERY", 22, TextAlignmentOptions.BottomLeft,
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 40), new Vector2(300, 30));
        hud.batteryBar = Bar("BatteryBar", ct, new Vector2(30, 18), new Color(0.95f, 0.85f, 0.2f));

        var dot = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
        dot.transform.SetParent(ct, false);
        dot.GetComponent<Image>().color = new Color(1, 1, 1, 0.6f);
        var dr = dot.GetComponent<RectTransform>();
        dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f); dr.sizeDelta = new Vector2(5, 5);

        var panel = new GameObject("EndPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(ct, false);
        panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.8f);
        var pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
        hud.endTitle = Txt("EndTitle", panel.transform, "YOU ESCAPED", 90, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(1400, 150));
        hud.endTime = Txt("EndTime", panel.transform, "", 40, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1000, 150));
        hud.endPanel = panel;
        panel.SetActive(false);

        // ---------- Game manager ----------
        var gmGO = new GameObject("GameManager");
        var gm = gmGO.AddComponent<GameManager>();
        gm.fusesRequired = 3;
        gm.elevator = eb;

        // ---------- Save ----------
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level2_Garage.unity");
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        EditorUtility.DisplayDialog("Level 2 built",
            "Scene saved: Assets/Scenes/Level2_Garage.unity\n\nPress Play to test." +
            (baked ? "" : "\n\nNavMesh bake failed: select the Garage object and click Bake on its NavMeshSurface."), "OK");
    }
}
