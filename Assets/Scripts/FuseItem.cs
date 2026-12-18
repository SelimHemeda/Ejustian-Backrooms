using UnityEngine;

// Attach to each fuse object (needs a Collider).
public class FuseItem : MonoBehaviour, IInteractable
{
    public AudioClip pickupSound;
    public string GetPrompt() => "Pick up fuse";

    public void Interact()
    {
        if (pickupSound) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        GameManager.Instance.CollectFuse();
        Destroy(gameObject);
    }
}
