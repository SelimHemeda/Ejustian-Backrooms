using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Place in Assets/Editor/. Menu: Backrooms > Move Elevator Into Wall
// Cuts a doorway in the east wall and puts the elevator cabin BEHIND the wall,
// so nothing sticks out into the garage. Works on the existing Level2_Garage scene.
public static class ElevatorRecess
{
    static GameObject Make(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, "Move elevator into wall");
        go.name = name;
        if (parent) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (mat) go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    static void Place(string name, Vector3 pos, Vector3? scale = null)
    {
        var g = GameObject.Find(name);
        if (g == null) { Debug.LogWarning("Elevator tool: could not find " + name); return; }
        Undo.RecordObject(g.transform, "Move elevator into wall");
        g.transform.position = pos;
        if (scale.HasValue) g.transform.localScale = scale.Value;
    }

    [MenuItem("Backrooms/Move Elevator Into Wall")]
    public static void Run()
    {
        var wallE = GameObject.Find("Wall_E");
        var cabinN = GameObject.Find("Cabin_N");
        if (wallE == null || cabinN == null)
        {
            EditorUtility.DisplayDialog("Can't find the elevator",
                "Open the Level2_Garage scene first. This tool needs the objects Wall_E and Cabin_N.\n" +
                "If you already ran it, the elevator is already in the wall.", "OK");
            return;
        }

        Material wallMat = wallE.GetComponent<Renderer>().sharedMaterial;
        Material metalMat = cabinN.GetComponent<Renderer>().sharedMaterial;
        Transform shell = wallE.transform.parent;
        Transform elev = cabinN.transform.parent;

        // 1) Remove the old cabin that stuck out into the garage
        Undo.DestroyObjectImmediate(cabinN);
        var cabinS = GameObject.Find("Cabin_S"); if (cabinS) Undo.DestroyObjectImmediate(cabinS);
        var lintel = GameObject.Find("Lintel"); if (lintel) Undo.DestroyObjectImmediate(lintel);

        // 2) Cut a doorway (z 10..13) in the east wall: shrink Wall_E, add a second segment and a lintel
        Undo.RecordObject(wallE.transform, "Move elevator into wall");
        wallE.name = "Wall_E_S";
        wallE.transform.position = new Vector3(20.5f, 1.5f, -2.5f);
        wallE.transform.localScale = new Vector3(1, 3, 25);
        Make("Wall_E_N", shell, new Vector3(20.5f, 1.5f, 14f), new Vector3(1, 3, 2), wallMat);
        Make("Elevator_Lintel", elev, new Vector3(20.5f, 2.75f, 11.5f), new Vector3(1, 0.5f, 3), wallMat);

        // 3) Build the cabin behind the wall (x 21..24, z 10..13)
        Make("Cabin_N", elev, new Vector3(22.5f, 1.5f, 13.25f), new Vector3(3.5f, 3, 0.5f), metalMat);
        Make("Cabin_S", elev, new Vector3(22.5f, 1.5f, 9.75f), new Vector3(3.5f, 3, 0.5f), metalMat);
        Make("Cabin_Back", elev, new Vector3(24.25f, 1.5f, 11.5f), new Vector3(0.5f, 3, 4f), metalMat);
        Make("Cabin_Floor", elev, new Vector3(22.25f, -0.5f, 11.5f), new Vector3(4.5f, 1, 4f), metalMat);
        Make("Cabin_Ceiling", elev, new Vector3(22.25f, 3.5f, 11.5f), new Vector3(4.5f, 1, 4f), metalMat);

        // 4) Move the working parts: doors in the doorway, button on the wall, exit zone and light inside
        Place("ElevatorDoors", new Vector3(20.5f, 0f, 11.5f));
        Place("ElevatorButton", new Vector3(19.92f, 1.3f, 9.4f), new Vector3(0.15f, 0.5f, 0.3f));
        Place("ExitZone", new Vector3(22.5f, 1.25f, 11.5f));
        Place("ElevatorIndicator", new Vector3(22.5f, 2.7f, 11.5f));
        var ind = GameObject.Find("ElevatorIndicator");
        if (ind && ind.GetComponent<Light>()) ind.GetComponent<Light>().range = 3.2f;

        EditorSceneManager.MarkAllScenesDirty();
        EditorUtility.DisplayDialog("Elevator moved into the wall",
            "Done.\n\nNext:\n1) Select the Garage object and click Bake on its Nav Mesh Surface.\n" +
            "2) If you already added textures, select Garage and run Backrooms > Auto-Tile Selected Objects.\n" +
            "3) Press Ctrl+S to save.", "OK");
    }
}
