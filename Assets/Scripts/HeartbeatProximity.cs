using UnityEngine;

// Attach to an empty child of the Player called "Heartbeat" that has an AudioSource
// (heartbeat clip). The closer the entity is, the louder and faster the heartbeat.
[RequireComponent(typeof(AudioSource))]
public class HeartbeatProximity : MonoBehaviour
{
    public Transform entity;
    public float maxDistance = 14f;   // silent when the entity is farther than this
    public float maxVolume = 0.9f;
    public float minPitch = 0.9f;
    public float maxPitch = 1.4f;

    AudioSource src;

    void Start()
    {
        src = GetComponent<AudioSource>();
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
        src.Play();
    }

    void Update()
    {
        if (entity == null) return;
        float d = Vector3.Distance(transform.position, entity.position);
        float t = 1f - Mathf.Clamp01(d / maxDistance);
        src.volume = Mathf.Lerp(0f, maxVolume, t * t);
        src.pitch = Mathf.Lerp(minPitch, maxPitch, t);
    }
}
