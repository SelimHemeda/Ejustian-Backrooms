using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Place in Assets/Editor/. Adds two menu items under "Backrooms":
//   1) Auto-Tile Selected Objects            - fixes texture stretching on cube walls/floors/pillars
//   2) Replace Placeholder Cars With Selected - swaps the grey box cars for your Blender car
public static class TextureTools
{
    // One texture repeat covers this many meters (2 = a 2 m x 2 m tile)
    const float TileSize = 2f;

    // If your Blender car faces the wrong way, change to 90, -90 or 180
    const float CarYawOffset = 0f;

    static void Info(string title, string msg) => EditorUtility.DisplayDialog(title, msg, "OK");

    static float Snap(float v) => Mathf.Max(0.5f, Mathf.Round(v * 2f) / 2f);
    static string Fmt(float v) => v.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', '_');

    // ---------------------------------------------------------------
    [MenuItem("Backrooms/Auto-Tile Selected Objects")]
    public static void AutoTile()
    {
        if (Selection.gameObjects.Length == 0)
        {
            Info("Nothing selected", "Select the Garage object (or Shell, InteriorWalls, Pillars) in the Hierarchy first.");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Tiled")) AssetDatabase.CreateFolder("Assets/Materials", "Tiled");

        var cache = new Dictionary<string, Material>();
        int count = 0;

        foreach (var root in Selection.gameObjects)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Cube") continue;
                var cur = r.sharedMaterial;
                if (cur == null) continue;

                // Always rebuild from the original material (name before the '@')
                string baseName = cur.name.Split('@')[0];
                Material src = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{baseName}.mat");
                if (src == null) src = cur;

                Vector3 s = r.transform.lossyScale;
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));

                Vector2 tiling;
                if (s.y <= s.x && s.y <= s.z) tiling = new Vector2(s.x, s.z);       // floor / ceiling slab
                else if (s.z <= s.x) tiling = new Vector2(s.x, s.y);                // wall facing along Z
                else tiling = new Vector2(s.z, s.y);                                // wall facing along X
                tiling = new Vector2(Snap(tiling.x / TileSize), Snap(tiling.y / TileSize));

                string key = $"{baseName}@{Fmt(tiling.x)}x{Fmt(tiling.y)}";
                if (!cache.TryGetValue(key, out Material tiled))
                {
                    string path = $"Assets/Materials/Tiled/{key}.mat";
                    var temp = new Material(src);
                    temp.name = key;
                    temp.mainTextureScale = tiling;
                    var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (existing != null)
                    {
                        EditorUtility.CopySerialized(temp, existing);
                        Object.DestroyImmediate(temp);
                        tiled = existing;
                    }
                    else
                    {
                        AssetDatabase.CreateAsset(temp, path);
                        tiled = temp;
                    }
                    cache[key] = tiled;
                }

                Undo.RecordObject(r, "Auto-Tile");
                r.sharedMaterial = tiled;
                EditorUtility.SetDirty(r);
                count++;
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkAllScenesDirty();
        Info("Auto-Tile done", $"Updated {count} objects. Save the scene with Ctrl+S.");
    }

    // ---------------------------------------------------------------
    [MenuItem("Backrooms/Replace Placeholder Cars With Selected")]
    public static void ReplaceCars()
    {
        var prefab = Selection.activeObject as GameObject;
        if (prefab == null || !EditorUtility.IsPersistent(prefab))
        {
            Info("Select your car first", "In the Project window, click your Blender car (the FBX or a prefab of it), then run this again.");
            return;
        }
        var carsGO = GameObject.Find("Cars");
        if (carsGO == null)
        {
            Info("No 'Cars' object", "Open the Level2_Garage scene first. The scene needs the Cars group made by the builder.");
            return;
        }

        var old = new List<Transform>();
        foreach (Transform c in carsGO.transform) old.Add(c);

        int n = 0;
        foreach (var c in old)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, carsGO.transform);
            Undo.RegisterCreatedObjectUndo(inst, "Replace cars");
            inst.name = "BlenderCar_" + n;
            inst.transform.position = c.position;
            inst.transform.rotation = Quaternion.identity;
            AddBoxColliderIfMissing(inst);
            inst.transform.rotation = c.rotation * Quaternion.Euler(0, CarYawOffset, 0);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            Undo.DestroyObjectImmediate(c.gameObject);
            n++;
        }

        EditorSceneManager.MarkAllScenesDirty();
        Info("Cars replaced",
            $"Replaced {n} placeholder cars.\n\nNext: select the Garage object, find the NavMeshSurface component and click Bake. Then save with Ctrl+S.");
    }

    static void AddBoxColliderIfMissing(GameObject inst)
    {
        if (inst.GetComponentInChildren<Collider>() != null) return;
        var rs = inst.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;

        Bounds b = new Bounds();
        bool init = false;
        foreach (var r in rs)
        {
            Bounds wb = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = wb.center + Vector3.Scale(wb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = inst.transform.InverseTransformPoint(corner);
                if (!init) { b = new Bounds(local, Vector3.zero); init = true; }
                else b.Encapsulate(local);
            }
        }
        var bc = inst.AddComponent<BoxCollider>();
        bc.center = b.center;
        bc.size = b.size;
    }
}
