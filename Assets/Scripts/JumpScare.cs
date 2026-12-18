using System.Collections;
using UnityEngine;

// Attach to an empty object called "JumpScare". When the entity catches the player,
// the camera snaps to the entity's face, zooms in and shakes with a loud sound,
// then the "IT FOUND YOU" screen appears.
public class JumpScare : MonoBehaviour
{
    public static JumpScare Instance;

    public Transform entity;             // the Entity object
    public Camera playerCamera;          // Main Camera (inside Player)
    public PlayerController player;     // the Player
    public AudioSource stingSource;      // loud scream / hit sound (2D, Play On Awake off)
    public GameObject redFlash;          // optional full-screen red image (leave empty to skip)

    public float headOffset = 0.9f;      // how far above the entity's center its face is
    public float lookTime = 0.2f;        // how fast the camera snaps to the face
    public float scareTime = 1.4f;       // how long the scare lasts
    public float shake = 0.06f;          // camera shake strength
    public float zoomFov = 45f;          // field of view during the scare

    bool playing;

    void Awake() => Instance = this;

    public void Play()
    {
        if (!playing) StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        playing = true;

        // Stop everything that would fight with the scare
        if (player)
        {
            player.enabled = false;
            var steps = player.GetComponent<FootstepSounds>();
            if (steps) steps.enabled = false;
        }
        var bob = playerCamera.GetComponent<HeadBob>();
        if (bob) bob.enabled = false;

        var ai = entity.GetComponent<EntityAI>();
        if (ai) ai.enabled = false;
        var agent = entity.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent) { agent.isStopped = true; agent.updateRotation = false; }

        // Entity turns to face the player
        Vector3 flat = player.transform.position - entity.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.01f) entity.rotation = Quaternion.LookRotation(flat);

        if (stingSource) stingSource.Play();
        if (redFlash) redFlash.SetActive(true);

        Transform cam = playerCamera.transform;
        Vector3 baseLocal = cam.localPosition;
        Quaternion fromRot = cam.rotation;
        float fromFov = playerCamera.fieldOfView;

        // 1) Snap the view to the entity's face and zoom in
        for (float t = 0f; t < lookTime; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / lookTime);
            Vector3 head = entity.position + Vector3.up * headOffset;
            cam.rotation = Quaternion.Slerp(fromRot, Quaternion.LookRotation(head - cam.position), k);
            playerCamera.fieldOfView = Mathf.Lerp(fromFov, zoomFov, k);
            yield return null;
        }

        // 2) Hold on the face and shake
        for (float t = 0f; t < scareTime; t += Time.deltaTime)
        {
            Vector3 head = entity.position + Vector3.up * headOffset;
            cam.rotation = Quaternion.LookRotation(head - cam.position);
            cam.localPosition = baseLocal + Random.insideUnitSphere * shake;
            yield return null;
        }

        cam.localPosition = baseLocal;
        playerCamera.fieldOfView = fromFov;
        if (redFlash) redFlash.SetActive(false);

        GameManager.Instance.GameOverNow();
    }
}
