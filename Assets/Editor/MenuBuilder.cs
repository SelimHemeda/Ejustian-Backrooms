using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Place in Assets/Editor/. Two menu items:
//   Backrooms > Build Main Menu Scene
//   Backrooms > Add Pause Menu To Current Scene
public static class MenuBuilder
{
    const string MenuPath = "Assets/Scenes/MainMenu.unity";
    const string LevelPath = "Assets/Scenes/Level2_Garage.unity";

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

    static Button MakeButton(Transform parent, string label, Vector2 pos)
    {
        var go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = Color.white;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(420, 80);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        var c = btn.colors;
        c.normalColor = new Color(0.12f, 0.12f, 0.12f, 0.95f);
        c.highlightedColor = new Color(0.40f, 0.10f, 0.10f, 1f);
        c.pressedColor = new Color(0.25f, 0.05f, 0.05f, 1f);
        c.selectedColor = c.normalColor;
        btn.colors = c;

        Txt("Label", go.transform, label, 40, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 70));
        return btn;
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

    static void EnsureBuildScenes()
    {
        var list = new List<EditorBuildSettingsScene>();
        if (File.Exists(MenuPath)) list.Add(new EditorBuildSettingsScene(MenuPath, true));
        if (File.Exists(LevelPath)) list.Add(new EditorBuildSettingsScene(LevelPath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ---------------------------------------------------------------
    [MenuItem("Backrooms/Build Main Menu Scene")]
    public static void BuildMainMenu()
    {
        if (TMP_Settings.instance == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro missing",
                "Import TMP Essentials first (Window > TextMeshPro > Import TMP Essential Resources), then run this again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.025f);
        camGO.AddComponent<AudioListener>();

        var canvas = MakeCanvas("Menu Canvas");
        var ct = canvas.transform;

        var title = Txt("Title", ct, "EJUSTIAN BACKROOMS", 110, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 280), new Vector2(1600, 160));
        title.color = new Color(0.9f, 0.85f, 0.55f);
        var sub = Txt("Subtitle", ct, "Level 2: The Dark Garage", 44, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 70));
        sub.color = new Color(0.7f, 0.7f, 0.7f);

        var play = MakeButton(ct, "PLAY", new Vector2(0, 20));
        var quit = MakeButton(ct, "QUIT", new Vector2(0, -90));

        Txt("Controls", ct, "WASD move   |   Shift sprint   |   F flashlight   |   E interact   |   Esc pause",
            28, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(1700, 50))
            .color = new Color(0.6f, 0.6f, 0.6f);

        var logic = new GameObject("MainMenu");
        var menu = logic.AddComponent<MainMenu>();
        UnityEventTools.AddPersistentListener(play.onClick, menu.Play);
        UnityEventTools.AddPersistentListener(quit.onClick, menu.Quit);

        EnsureEventSystem();

        EditorSceneManager.SaveScene(scene, MenuPath);
        EnsureBuildScenes();
        EditorUtility.DisplayDialog("Main menu built",
            "Saved Assets/Scenes/MainMenu.unity and added it to the build.\n\nPress Play to test it. Then reopen Level2_Garage from Assets/Scenes.", "OK");
    }

    // ---------------------------------------------------------------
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
            EditorUtility.DisplayDialog("No HUD Canvas", "Open Level2_Garage first. The pause menu goes onto its HUD Canvas.", "OK");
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
            new Vector2(0.5f, 0.5f), new Vector2(0, 240), new Vector2(1000, 140));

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
