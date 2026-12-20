using UnityEngine;

public class ExitZone : MonoBehaviour
{
    bool triggered;

    void OnTriggerStay(Collider other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        triggered = true;
        GameManager.Instance.Win();
    }
}