using UnityEngine;

// Optional: scatter a few of these so the flashlight is a resource to manage.
public class BatteryItem : MonoBehaviour, IInteractable
{
    public float amount = 35f;
    public string GetPrompt() => "Pick up battery";

    public void Interact()
    {
        FindObjectOfType<Flashlight>().AddBattery(amount);
        Destroy(gameObject);
    }
}
