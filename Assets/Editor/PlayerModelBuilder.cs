using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Place in Assets/Editor/. Menu: Backrooms > Add Player Flashlight And Arm
// Builds a simple flashlight and a gloved arm in front of the first-person camera,
// and moves the spotlight to the tip of the flashlight.
public static class PlayerModelBuilder
{
    static Material Mat(string name, Color c, float smooth, float metal, Color? emission = null)
    {
        string path = $"Assets/Materials/Player_{name}.mat";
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
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        Undo.RegisterCreatedObjectUndo(go, "Add player model");
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;   // so the model never blocks the flashlight beam
        r.receiveShadows = false;
        Object.DestroyImmediate(go.GetComponent<Collider>());   // so it never pushes against walls
        return go;
    }

    [MenuItem("Backrooms/Add Player Flashlight And Arm")]
    public static void Run()
    {
        var camGO = GameObject.Find("Main Camera");
        if (camGO == null)
        {
            EditorUtility.DisplayDialog("No camera", "Open Level2_Garage first. This needs the Main Camera inside Player.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");

        var old = camGO.transform.Find("PlayerModel");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var bodyM = Mat("Flashlight", new Color(0.07f, 0.07f, 0.08f), 0.5f, 0.7f);
        var sleeveM = Mat("Sleeve", new Color(0.12f, 0.13f, 0.10f), 0.1f, 0f);
        var gloveM = Mat("Glove", new Color(0.10f, 0.08f, 0.06f), 0.15f, 0f);
        var lensM = Mat("Lens", new Color(1f, 0.96f, 0.85f), 0.3f, 0f, new Color(1.5f, 1.4f, 1.1f));

        var root = new GameObject("PlayerModel");
        Undo.RegisterCreatedObjectUndo(root, "Add player model");
        root.transform.SetParent(camGO.transform, false);
        root.transform.localPosition = new Vector3(0.22f, -0.21f, 0.38f);
        root.transform.localRotation = Quaternion.identity;

        // Flashlight: body, head, glowing lens
        Part(PrimitiveType.Cylinder, "Body", root.transform, Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.05f, 0.09f, 0.05f), bodyM);
        Part(PrimitiveType.Cylinder, "Head", root.transform, new Vector3(0, 0, 0.115f), new Vector3(90, 0, 0), new Vector3(0.07f, 0.025f, 0.07f), bodyM);
        Part(PrimitiveType.Cylinder, "Lens", root.transform, new Vector3(0, 0, 0.141f), new Vector3(90, 0, 0), new Vector3(0.058f, 0.003f, 0.058f), lensM);

        // Gloved hand wrapped around the flashlight and a sleeve going back toward the camera
        Part(PrimitiveType.Sphere, "Hand", root.transform, new Vector3(0, -0.025f, -0.02f), Vector3.zero, new Vector3(0.08f, 0.07f, 0.08f), gloveM);
        Part(PrimitiveType.Capsule, "Forearm", root.transform, new Vector3(0.02f, -0.075f, -0.17f), new Vector3(72, 0, 0), new Vector3(0.07f, 0.16f, 0.07f), sleeveM);

        // Move the spotlight to the tip of the flashlight
        var spot = camGO.transform.Find("Flashlight");
        if (spot != null)
        {
            Undo.RecordObject(spot, "Move flashlight light");
            spot.localPosition = new Vector3(0.22f, -0.21f, 0.54f);
            spot.localRotation = Quaternion.identity;
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog("Player model added",
            "A flashlight and gloved arm now appear at the bottom right of the screen.\n\nPress Play to see it, then press Ctrl+S to save.", "OK");
    }
}
