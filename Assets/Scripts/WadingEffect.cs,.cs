using UnityEngine;

public class WadingEffect : MonoBehaviour
{
    public float wadeMultiplier = 0.6f;

    PlayerController pc;
    CharacterController cc;
    PoolDrain drain;
    float baseWalk, baseSprint;

    void Start()
    {
        pc = GetComponent<PlayerController>();
        cc = GetComponent<CharacterController>();
        baseWalk = pc.walkSpeed;
        baseSprint = pc.sprintSpeed;
        drain = FindAnyObjectByType<PoolDrain>();
    }

    void Update()
    {
        bool wading = false;
        if (drain != null)
        {
            float feet = cc.bounds.min.y;
            foreach (var w in drain.water)
            {
                if (w == null || w.position.y <= drain.drainedY + 0.1f) continue;   // drained
                var r = w.GetComponent<Renderer>();
                if (r == null) continue;
                var b = r.bounds;
                bool inside = transform.position.x > b.min.x && transform.position.x < b.max.x &&
                              transform.position.z > b.min.z && transform.position.z < b.max.z;
                if (inside && feet < w.position.y - 0.05f) { wading = true; break; }
            }
        }

        float m = wading ? wadeMultiplier : 1f;
        pc.walkSpeed = baseWalk * m;
        pc.sprintSpeed = baseSprint * m;
    }
}