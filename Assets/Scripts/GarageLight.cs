using UnityEngine;

// Attach to the few ceiling lights that still "work". Randomly flickers / dies for a moment.
[RequireComponent(typeof(Light))]
public class GarageLight : MonoBehaviour
{
    public float baseIntensity = 1.5f;
    public float flickerChancePerSecond = 0.4f;
    public Renderer emissiveRenderer;       // optional: the bulb mesh
    public AudioSource buzz;                // optional

    Light l;
    float timer;
    Material mat;
    Color emissionColor;

    void Start()
    {
        l = GetComponent<Light>();
        if (emissiveRenderer)
        {
            mat = emissiveRenderer.material;
            mat.EnableKeyword("_EMISSION");
            emissionColor = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.white;
        }
    }

    void Update()
    {
        if (timer > 0) timer -= Time.deltaTime;
        else if (Random.value < flickerChancePerSecond * Time.deltaTime) timer = Random.Range(0.05f, 0.6f);

        float k = timer > 0 ? (Random.value > 0.5f ? 0f : 0.35f) : 1f;
        l.intensity = baseIntensity * k;
        if (mat) mat.SetColor("_EmissionColor", emissionColor * k);
        if (buzz) buzz.volume = 0.2f + 0.3f * k;
    }
}
