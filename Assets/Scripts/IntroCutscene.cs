using System.Collections;
using UnityEngine;

// Attach to an empty object called "IntroCutscene".
// The player's camera flies through the waypoints while the game is frozen,
// with a subtitle on each leg. Press Space to skip.
public class IntroCutscene : MonoBehaviour
{
    public Camera playerCamera;          // Main Camera (inside Player)
    public PlayerController player;      // the Player
    public Transform[] waypoints;        // camera path (position + rotation of each empty object)
    [TextArea] public string[] captions; // one line per leg (waypoints - 1)
    public float secondsPerLeg = 3f;

    IEnumerator Start()
    {
        if (playerCamera == null || player == null || waypoints == null || waypoints.Length < 2)
            yield break;

        var cam = playerCamera.transform;
        Vector3 localPos = cam.localPosition;
        Quaternion localRot = cam.localRotation;
        var caption = HUD.Instance != null ? HUD.Instance.promptText : null;

        Time.timeScale = 0f;     // freezes the entity, timer and player input
        player.enabled = false;

        bool skip = false;
        for (int i = 0; i < waypoints.Length - 1 && !skip; i++)
        {
            if (caption != null && captions != null && i < captions.Length) caption.text = captions[i];

            float t = 0f;
            while (t < 1f)
            {
                if (Input.GetKeyDown(KeyCode.Space)) { skip = true; break; }
                t += Time.unscaledDeltaTime / secondsPerLeg;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                cam.position = Vector3.Lerp(waypoints[i].position, waypoints[i + 1].position, k);
                cam.rotation = Quaternion.Slerp(waypoints[i].rotation, waypoints[i + 1].rotation, k);
                yield return null;
            }
        }

        // Hand control back to the player
        cam.localPosition = localPos;
        cam.localRotation = localRot;
        if (caption != null) caption.text = "";
        player.enabled = true;
        Time.timeScale = 1f;
    }
}
