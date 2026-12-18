using System.Collections;
using UnityEngine;

// Attach to the elevator call button (with a Collider). Assign the two door objects.
public class ElevatorButton : MonoBehaviour, IInteractable
{
    public Transform leftDoor, rightDoor;
    public float openDistance = 1f;
    public float openTime = 2f;
    public ExitZone exitZone;       // trigger volume inside the elevator
    public Light indicator;         // optional: red -> green when powered
    public AudioSource openSound;

    bool powered, opened;

    public void SetPowered(bool value)
    {
        powered = value;
        if (indicator) indicator.color = value ? Color.green : Color.red;
    }

    public string GetPrompt() =>
        opened ? "" : powered ? "Call elevator"
        : $"Elevator has no power ({GameManager.Instance.FusesCollected}/{GameManager.Instance.fusesRequired} fuses)";

    public void Interact()
    {
        if (!powered || opened) return;
        opened = true;
        if (openSound) openSound.Play();
        StartCoroutine(OpenDoors());
    }

    IEnumerator OpenDoors()
    {
        Vector3 l0 = leftDoor.localPosition, r0 = rightDoor.localPosition;
        for (float t = 0; t < openTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0, 1, t / openTime) * openDistance;
            leftDoor.localPosition = l0 + Vector3.left * k;
            rightDoor.localPosition = r0 + Vector3.right * k;
            yield return null;
        }
        if (exitZone) exitZone.enabled = true;
    }
}
