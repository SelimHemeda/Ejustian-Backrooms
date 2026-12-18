using UnityEngine;

// Attach to the Camera. Looks at what is in front of the player; E interacts.
public class Interactor : MonoBehaviour
{
    public float range = 3f;
    public KeyCode interactKey = KeyCode.E;

    void Update()
    {
        if (Time.timeScale == 0f) return;

        IInteractable target = null;
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, range,
                            ~0, QueryTriggerInteraction.Ignore))
            target = hit.collider.GetComponentInParent<IInteractable>();

        HUD.Instance.SetPrompt(target != null ? $"[E] {target.GetPrompt()}" : "");
        if (target != null && Input.GetKeyDown(interactKey)) target.Interact();
    }
}
