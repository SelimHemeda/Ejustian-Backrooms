using UnityEngine;

// Attach to the Camera. Assign the Player's PlayerController.
public class HeadBob : MonoBehaviour
{
    public PlayerController player;
    public float walkAmp = 0.04f, sprintAmp = 0.07f, freq = 9f;
    Vector3 start; float t; CharacterController cc;

    void Start() { start = transform.localPosition; cc = player.GetComponent<CharacterController>(); }

    void Update()
    {
        if (cc.isGrounded && cc.velocity.magnitude > 0.1f)
        {
            t += Time.deltaTime * freq * (player.IsSprinting ? 1.4f : 1f);
            float a = player.IsSprinting ? sprintAmp : walkAmp;
            transform.localPosition = start + new Vector3(Mathf.Cos(t * 0.5f) * a * 0.5f, Mathf.Sin(t) * a, 0);
        }
        else transform.localPosition = Vector3.Lerp(transform.localPosition, start, Time.deltaTime * 8f);
    }
}
