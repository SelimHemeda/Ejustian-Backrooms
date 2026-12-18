using UnityEngine;

// Attach to fuses and batteries: slow spin and float.
public class ItemSpin : MonoBehaviour
{
    Vector3 start;
    void Start() => start = transform.position;

    void Update()
    {
        transform.Rotate(0, 60 * Time.deltaTime, 0);
        transform.position = start + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.05f;
    }
}
