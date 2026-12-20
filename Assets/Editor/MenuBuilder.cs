using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Place in Assets/Editor/ (replaces the old MenuBuilder.cs). Menu items under "Backrooms":
//   Build Main Menu Scene         - title, Play (Level 0), Level Select (0/1/2), Credits, Quit
//   Build Ending Scene            - "YOU ESCAPED" screen with scrolling credits
//   Link Levels In Order          - Level 0 -> Level 1 -> Level 2 -> Ending
//   Add Pause Menu To Current Scene
public static class MenuBuilder
{
    const string MenuPath = "Assets/Scenes/MainMenu.unity";
    const string EndingPath = "Assets/Scenes/Ending.unity";

    static readonly Color TitleColor = new Color(0.93f, 0.88f, 0.55f);
    static readonly Color DimText = new Color(0.65f, 0.65f, 0.65f);

    // ---------------------------------------------------------------- helpers
    static string FindScenePath(string prefix)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Scene"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith("Assets/")) continue;
            string n = Path.GetFileNameWithoutExtension(path);
            if (n.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) return path;
        }
        return null;
    }

    static string NameOf(string path) => string.IsNullOrEmpty(path) ? null : Path.GetFileNameWithoutExtension(path);

    static void EnsureBuildScenes()
    {
        var list = new List<EditorBuildSettingsScene>();
        void Add(string p) { if (!string.IsNullOrEmpty(p) && File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true)); }
        Add(MenuPath);
        Add(FindScenePath("Level0"));
        Add(FindScenePath("Level1"));
        Add(FindScenePath("Level2"));
        Add(EndingPath);
        EditorBuildSettings.scenes = list.ToArray();
    }

    static Sprite MakeGradientSprite(string fileName, bool vignette)
    {
        if (!AssetDatabase.IsValidFolder("Assets/UI")) AssetDatabase.CreateFolder("Assets", "UI");
        string path = $"Assets/UI/{fileName}.png";
        if (!File.Exists(path))
        {
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2f) / (n / 2f);
                    float dy = (y - n / 2f) / (n / 2f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = vignette
                        ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.25f, d))
                        : Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static TextMeshProUGUI Txt(string name, Transform parent, string text, int size, TextAlignmentOptions align,
                               Vector2 anchor, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        return t;
    }

    static Image Img(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size, bool stretch)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        if (stretch)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
        return img;
    }

    static Button MakeButton(Transform parent, string label, Vector2 pos, float width = 420f)
    {
        var go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = Color.white;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(width, 80);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var c = btn.colors;
        c.normalColor = new Color(0.10f, 0.10f, 0.09f, 0.92f);
        c.highlightedColor = new Color(0.45f, 0.36f, 0.08f, 1f);
        c.pressedColor = new Color(0.30f, 0.24f, 0.05f, 1f);
        c.selectedColor = c.normalColor;
        btn.colors = c;

        Txt("Label", go.transform, label, 38, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width - 20f, 70));
        return btn;
    }

    static GameObject Panel(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go;
    }

    static Canvas MakeCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        return canvas;
    }

    static void EnsureEventSystem()
    {
        if (GameObject.Find("EventSystem") != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    static void MakeCamera()
    {
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.015f, 0.015f, 0.018f);
        camGO.AddComponent<AudioListener>();
    }

    static bool CheckReady()
    {
        if (TMP_Settings.instance == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro missing",
                "Import TMP Essentials first (Window > TextMeshPro > Import TMP Essential Resources), then run this again.", "OK");
            return false;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        return true;
    }

    // ---------------------------------------------------------------- main menu
    [MenuItem("Backrooms/Build Main Menu Scene")]
    public static void BuildMainMenu()
    {
        if (!CheckReady()) return;

        string l0 = FindScenePath("Level0"), l1 = FindScenePath("Level1"), l2 = FindScenePath("Level2");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera();

        var canvas = MakeCanvas("Menu Canvas");
        var ct = canvas.transform;

        // Atmosphere: warm glow behind the title, dark vignette over the edges
        Img("Glow", ct, MakeGradientSprite("Glow", false), new Color(0.85f, 0.72f, 0.20f, 0.20f), new Vector2(0, 250), new Vector2(2000, 1100), false);
        Img("Vignette", ct, MakeGradientSprite("Vignette", true), Color.black, Vector2.zero, Vector2.zero, true);

        var title = Txt("Title", ct, "EJUSTIAN BACKROOMS", 120, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1800, 180));
        title.color = TitleColor;
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 8f;
        title.gameObject.AddComponent<TitleFlicker>();

        Txt("Subtitle", ct, "Three levels. One way out.", 44, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 225), new Vector2(1200, 70)).color = DimText;

        // ---- main panel
        var main = Panel("MainPanel", ct);
        var play = MakeButton(main.transform, "PLAY", new Vector2(0, 80));
        var levels = MakeButton(main.transform, "LEVEL SELECT", new Vector2(0, -30));
        var credits = MakeButton(main.transform, "CREDITS", new Vector2(0, -140));
        var quit = MakeButton(main.transform, "QUIT", new Vector2(0, -250));

        // ---- level select panel
        var lvl = Panel("LevelPanel", ct);
        Txt("Header", lvl.transform, "SELECT LEVEL", 46, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 130), new Vector2(1000, 70)).color = DimText;
        var b0 = MakeButton(lvl.transform, "LEVEL 0  -  THE YELLOW HALLS", new Vector2(0, 40), 760f);
        var b1 = MakeButton(lvl.transform, "LEVEL 1  -  THE POOLROOMS", new Vector2(0, -70), 760f);
        var b2 = MakeButton(lvl.transform, "LEVEL 2  -  THE DARK GARAGE", new Vector2(0, -180), 760f);
        var back1 = MakeButton(lvl.transform, "BACK", new Vector2(0, -290));
        lvl.SetActive(false);

        // ---- credits panel
        var cred = Panel("CreditsPanel", ct);
        Txt("Header", cred.transform, "CREATED BY", 46, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1000, 70)).color = DimText;
        Txt("Names", cred.transform,
            "Selim Amr Hemeda\nYoussef Mohamed Samir\nZiad Amr Bedir\n\nMade with Unity\nTextures: ambientCG (CC0)\nSounds and models: see the project credits list",
            38, TextAlignmentOptions.Top, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1400, 420));
        var back2 = MakeButton(cred.transform, "BACK", new Vector2(0, -290));
        cred.SetActive(false);

        // ---- footer
        Txt("Controls", ct, "WASD move   |   Shift sprint   |   F flashlight   |   E interact   |   Esc pause",
            28, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(1700, 50)).color = DimText;

        // ---- logic
        var logic = new GameObject("MainMenu");
        var menu = logic.AddComponent<MainMenu>();
        menu.level0Scene = NameOf(l0) ?? menu.level0Scene;
        menu.level1Scene = NameOf(l1) ?? menu.level1Scene;
        menu.level2Scene = NameOf(l2) ?? menu.level2Scene;
        menu.mainPanel = main; menu.levelPanel = lvl; menu.creditsPanel = cred;

        UnityEventTools.AddPersistentListener(play.onClick, menu.Play);
        UnityEventTools.AddPersistentListener(levels.onClick, menu.ShowLevels);
        UnityEventTools.AddPersistentListener(credits.onClick, menu.ShowCredits);
        UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);
        UnityEventTools.AddPersistentListener(b0.onClick, menu.PlayLevel0);
        UnityEventTools.AddPersistentListener(b1.onClick, menu.PlayLevel1);
        UnityEventTools.AddPersistentListener(b2.onClick, menu.PlayLevel2);
        UnityEventTools.AddPersistentListener(back1.onClick, menu.ShowMain);
        UnityEventTools.AddPersistentListener(back2.onClick, menu.ShowMain);

        EnsureEventSystem();
        EditorSceneManager.SaveScene(scene, MenuPath);
        EnsureBuildScenes();

        string report = "Saved Assets/Scenes/MainMenu.unity.\n\nPlay starts: " + menu.level0Scene +
                        "\nLevel 1: " + menu.level1Scene + "\nLevel 2: " + menu.level2Scene;
        if (l0 == null || l1 == null || l2 == null)
            report += "\n\nNot every level scene was found (names must start with Level0, Level1, Level2). " +
                      "Fix the names in the MainMenu object's Inspector.";
        EditorUtility.DisplayDialog("Main menu built", report, "OK");
    }

    // ---------------------------------------------------------------- ending
    [MenuItem("Backrooms/Build Ending Scene")]
    public static void BuildEnding()
    {
        if (!CheckReady()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeCamera();

        var canvas = MakeCanvas("Ending Canvas");
        var ct = canvas.transform;

        Img("Glow", ct, MakeGradientSprite("Glow", false), new Color(0.85f, 0.72f, 0.20f, 0.18f), new Vector2(0, 260), new Vector2(2000, 1100), false);
        Img("Vignette", ct, MakeGradientSprite("Vignette", true), Color.black, Vector2.zero, Vector2.zero, true);

        // Title block (fades in)
        var block = new GameObject("TitleBlock", typeof(RectTransform), typeof(CanvasGroup));
        block.transform.SetParent(ct, false);
        var br = (RectTransform)block.transform;
        br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;

        var title = Txt("Title", block.transform, "YOU ESCAPED", 140, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 360), new Vector2(1800, 200));
        title.color = TitleColor;
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 10f;
        var flick = title.gameObject.AddComponent<TitleFlicker>();
        flick.flickersPerSecond = 0.25f;
        flick.minBrightness = 0.45f;

        Txt("Subtitle", block.transform, "You made it out of the Backrooms... for now.", 40, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1500, 60)).color = DimText;
        var time = Txt("Time", block.transform, "", 44, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 195), new Vector2(1000, 60));
        time.color = Color.white;

        // Scrolling credits (clipped by a mask so they only show in this box)
        var box = new GameObject("CreditsBox", typeof(RectTransform), typeof(RectMask2D));
        box.transform.SetParent(ct, false);
        var boxRt = (RectTransform)box.transform;
        boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.pivot = new Vector2(0.5f, 0.5f);
        boxRt.anchoredPosition = new Vector2(0, -80);
        boxRt.sizeDelta = new Vector2(1400, 380);

        var credTxt = Txt("Credits", box.transform,
            "EJUSTIAN BACKROOMS\n\nA game by\nSelim Amr Hemeda\nYoussef Mohamed Samir\nZiad Amr Bedir\n\n" +
            "Level 0: The Yellow Halls\nLevel 1: The Poolrooms\nLevel 2: The Dark Garage\n\n" +
            "Built with Unity\nTextures: ambientCG (CC0)\nSounds and models: see the project credits list\n\nThanks for playing",
            38, TextAlignmentOptions.Top, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1400, 800));
        credTxt.color = new Color(0.85f, 0.85f, 0.85f);
        var credRt = credTxt.rectTransform;
        credRt.pivot = new Vector2(0.5f, 1f);         // text hangs below the box, then scrolls up into it
        credRt.anchoredPosition = Vector2.zero;

        var menuBtn = MakeButton(ct, "MAIN MENU", new Vector2(0, -400));

        var logic = new GameObject("EndingScene");
        var end = logic.AddComponent<EndingScene>();
        end.titleGroup = block.GetComponent<CanvasGroup>();
        end.timeText = time;
        end.credits = credRt;
        end.menuButton = menuBtn.gameObject;
        UnityEventTools.AddPersistentListener(menuBtn.onClick, end.LoadMenu);

        EnsureEventSystem();
        EditorSceneManager.SaveScene(scene, EndingPath);
        EnsureBuildScenes();
        EditorUtility.DisplayDialog("Ending scene built",
            "Saved Assets/Scenes/Ending.unity and added it to the build.\n\nNext: run Backrooms > Link Levels In Order so the last level goes to it.", "OK");
    }

    // ---------------------------------------------------------------- link levels
    [MenuItem("Backrooms/Link Levels In Order")]
    public static void LinkLevels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var paths = new List<string>();
        foreach (var prefix in new[] { "Level0", "Level1", "Level2" })
        {
            string p = FindScenePath(prefix);
            if (p != null) paths.Add(p);
        }
        if (paths.Count == 0)
        {
            EditorUtility.DisplayDialog("No levels found", "No scenes named Level0..., Level1... or Level2... were found in Assets.", "OK");
            return;
        }

        var order = new List<string>();
        foreach (var p in paths) order.Add(NameOf(p));
        if (File.Exists(EndingPath)) order.Add("Ending");

        string report = "";
        for (int i = 0; i < paths.Count; i++)
        {
            var scene = EditorSceneManager.OpenScene(paths[i], OpenSceneMode.Single);
            var gm = Object.FindFirstObjectByType<GameManager>();
            string created = "";
            if (gm == null)
            {
                gm = new GameObject("GameManager").AddComponent<GameManager>();
                created = "  (GameManager was missing, so I added one)";
            }
            gm.nextScene = i + 1 < order.Count ? order[i + 1] : "";
            EditorUtility.SetDirty(gm);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report += $"{order[i]}  ->  {(gm.nextScene == "" ? "(win screen)" : gm.nextScene)}{created}\n";
        }

        EnsureBuildScenes();
        if (File.Exists(MenuPath)) EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        EditorUtility.DisplayDialog("Levels linked", report +
            "\nEach level still needs an exit that calls GameManager.Instance.Win().", "OK");
    }

    // ---------------------------------------------------------------- pause menu
    [MenuItem("Backrooms/Add Pause Menu To Current Scene")]
    public static void AddPauseMenu()
    {
        if (TMP_Settings.instance == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro missing",
                "Import TMP Essentials first (Window > TextMeshPro > Import TMP Essential Resources).", "OK");
            return;
        }
        var canvasGO = GameObject.Find("HUD Canvas");
        if (canvasGO == null)
        {
            EditorUtility.DisplayDialog("No HUD Canvas", "Open a level scene first. The pause menu goes onto its HUD Canvas.", "OK");
            return;
        }

        var oldPanel = canvasGO.transform.Find("PausePanel");
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);
        var oldLogic = GameObject.Find("PauseMenu");
        if (oldLogic != null) Object.DestroyImmediate(oldLogic);

        var panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGO.transform, false);
        panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.85f);
        var pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;

        Txt("PausedTitle", panel.transform, "PAUSED", 100, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 240), new Vector2(1000, 140)).color = TitleColor;

        var resume = MakeButton(panel.transform, "RESUME", new Vector2(0, 90));
        var restart = MakeButton(panel.transform, "RESTART", new Vector2(0, -20));
        var menuBtn = MakeButton(panel.transform, "MAIN MENU", new Vector2(0, -130));

        var logic = new GameObject("PauseMenu");
        var pm = logic.AddComponent<PauseMenu>();
        pm.panel = panel;
        UnityEventTools.AddPersistentListener(resume.onClick, pm.Resume);
        UnityEventTools.AddPersistentListener(restart.onClick, pm.Restart);
        UnityEventTools.AddPersistentListener(menuBtn.onClick, pm.LoadMenu);

        panel.SetActive(false);
        EnsureEventSystem();

        EditorSceneManager.MarkAllScenesDirty();
        EnsureBuildScenes();
        EditorUtility.DisplayDialog("Pause menu added",
            "Press Esc while playing to pause. Save the scene with Ctrl+S.", "OK");
    }
}