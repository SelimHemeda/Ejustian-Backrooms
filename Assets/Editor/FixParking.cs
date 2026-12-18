using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Place in Assets/Editor/. Menu: Backrooms > Fix Car Parking
// Lines up every car with the parking lines. Works with the grey placeholder cars
// (Car_0...) and with your Blender cars (BlenderCar_0...).
public static class FixParking
{
    // Must match CarYawOffset in TextureTools.cs. Change to 90, -90 or 180 if your
    // Blender car points the wrong way after running this tool.
    const float CarYawOffset = 0f;

    // x, z of each car (cars are in the same order as under the Cars object)
    static readonly Vector2[] Spots =
    {
        new Vector2(-18f, -4f),     // 0  west side
        new Vector2(-7.5f, 12.6f),  // 1  north row
        new Vector2(-1.5f, 12.6f),  // 2  north row
        new Vector2(4.5f, 12.6f),   // 3  north row
        new Vector2(10.5f, 12.6f),  // 4  north row
        new Vector2(14f, 0f),       // 5  east aisle
        new Vector2(-6.5f, 6f),     // 6  west-middle
        new Vector2(1f, -4f),       // 7  south-middle
    };

    const float BayWidth = 3f;   // distance between two lines
    const float LineLength = 4.8f;

    static void AddLine(Transform parent, float x, float z, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, "Fix parking");
        go.name = "Line";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, 0.01f, z);
        go.transform.localScale = new Vector3(0.12f, 0.02f, LineLength);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        go.isStatic = true;
    }

    [MenuItem("Backrooms/Fix Car Parking")]
    public static void Run()
    {
        var carsGO = GameObject.Find("Cars");
        if (carsGO == null)
        {
            EditorUtility.DisplayDialog("No 'Cars' object", "Open the Level2_Garage scene first.", "OK");
            return;
        }

        // 1) Put each car in its bay, facing along the lines
        int n = Mathf.Min(Spots.Length, carsGO.transform.childCount);
        for (int i = 0; i < n; i++)
        {
            var c = carsGO.transform.GetChild(i);
            Undo.RecordObject(c, "Fix parking");
            c.position = new Vector3(Spots[i].x, 0f, Spots[i].y);
            float yaw = c.name.StartsWith("BlenderCar") ? CarYawOffset : 0f;
            c.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // 2) Rebuild the parking lines around the cars
        var linesGO = GameObject.Find("ParkingLines");
        Material lineMat = null;
        Transform parent;
        if (linesGO != null)
        {
            parent = linesGO.transform;
            if (parent.childCount > 0)
            {
                var rend = parent.GetChild(0).GetComponent<Renderer>();
                if (rend != null) lineMat = rend.sharedMaterial;
            }
            for (int i = parent.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);
        }
        else
        {
            var g = new GameObject("ParkingLines");
            Undo.RegisterCreatedObjectUndo(g, "Fix parking");
            var garage = GameObject.Find("Garage");
            if (garage != null) g.transform.SetParent(garage.transform, false);
            parent = g.transform;
        }
        if (lineMat == null) lineMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Garage_Line.mat");

        // North row: one continuous row of bays (cars sit in every other bay)
        for (float x = -9f; x <= 12f; x += BayWidth) AddLine(parent, x, 12.6f, lineMat);

        // Other cars: a bay of two lines each
        int[] others = { 0, 5, 6, 7 };
        foreach (int i in others)
        {
            AddLine(parent, Spots[i].x - BayWidth / 2f, Spots[i].y, lineMat);
            AddLine(parent, Spots[i].x + BayWidth / 2f, Spots[i].y, lineMat);
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog("Parking fixed",
            "Cars are now between the lines.\n\nNext: select the Garage object, click Bake on its Nav Mesh Surface, then press Ctrl+S.", "OK");
    }
}
