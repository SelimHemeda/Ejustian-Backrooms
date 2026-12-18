using UnityEngine;

// Put on a Box Collider (Is Trigger) inside the elevator. Disable the component at start;
// ElevatorButton enables it once the doors are open.
public class ExitZone : MonoBehaviour
{
    void Start() => enabled = false;

    void OnTriggerEnter(Collider other)
    {
        if (enabled && other.CompareTag("Player")) GameManager.Instance.Win();
    }
}
