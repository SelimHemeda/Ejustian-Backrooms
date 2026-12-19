using System.Collections;
using UnityEngine;

public class ValveItem : MonoBehaviour, IInteractable
{
    public Transform wheel;
    public AudioClip turnSound;
    bool used;

    public string GetPrompt() => used ? "Valve already open" : "Turn valve";

    public void Interact()
    {
        if (used) return;
        used = true;
        if (turnSound) AudioSource.PlayClipAtPoint(turnSound, transform.position);
        StartCoroutine(Spin());
        GameManager.Instance.CollectFuse();
    }

    IEnumerator Spin()
    {
        float t = 0f;
        while (t < 1.5f)
        {
            t += Time.deltaTime;
            if (wheel) wheel.Rotate(0f, 240f * Time.deltaTime, 0f);
            yield return null;
        }
    }
}