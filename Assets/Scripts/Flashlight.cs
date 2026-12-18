using UnityEngine;

// Attach to a Spot Light that is a child of the Camera. F toggles it.
[RequireComponent(typeof(Light))]
public class Flashlight : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.F;
    public float maxBattery = 100f;
    public float drainPerSecond = 2f;     // 100 battery lasts about 50 seconds
    public float baseIntensity = 8f;
    public AudioSource clickSound;

    public float Battery { get; private set; }
    Light spot;
    bool on = true;

    void Start()
    {
        spot = GetComponent<Light>();
        Battery = maxBattery;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (Input.GetKeyDown(toggleKey) && Battery > 0f)
        {
            on = !on;
            if (clickSound) clickSound.Play();
        }

        if (on && Battery > 0f)
        {
            Battery = Mathf.Max(0, Battery - drainPerSecond * Time.deltaTime);
            float intensity = baseIntensity;
            if (Battery < 20f) // flicker when low
                intensity *= Random.value > 0.85f ? 0.2f : Mathf.Lerp(0.5f, 1f, Battery / 20f);
            spot.intensity = intensity;
            spot.enabled = true;
        }
        else spot.enabled = false;
    }

    public void AddBattery(float amount) => Battery = Mathf.Min(maxBattery, Battery + amount);
}
