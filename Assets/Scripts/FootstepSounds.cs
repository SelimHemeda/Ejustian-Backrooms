using UnityEngine;

// Attach to the Player. Assign 2-4 footstep clips. Plays faster when sprinting.
[RequireComponent(typeof(CharacterController), typeof(AudioSource))]
public class FootstepSounds : MonoBehaviour
{
    public AudioClip[] steps;
    public float walkInterval = 0.55f;
    public float sprintInterval = 0.34f;
    public float volume = 0.6f;

    CharacterController cc;
    AudioSource src;
    PlayerController pc;
    float timer;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        src = GetComponent<AudioSource>();
        pc = GetComponent<PlayerController>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
    }

    void Update()
    {
        if (Time.timeScale == 0f || steps == null || steps.Length == 0) return;

        Vector3 v = cc.velocity; v.y = 0f;
        if (cc.isGrounded && v.magnitude > 0.5f)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                src.pitch = Random.Range(0.9f, 1.1f);
                src.PlayOneShot(steps[Random.Range(0, steps.Length)], volume);
                timer = (pc != null && pc.IsSprinting) ? sprintInterval : walkInterval;
            }
        }
        else timer = 0f;
    }
}
