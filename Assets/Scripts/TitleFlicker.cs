using TMPro;
using UnityEngine;

// Makes a title flicker like a failing fluorescent light.
[RequireComponent(typeof(TMP_Text))]
public class TitleFlicker : MonoBehaviour
{
    public float flickersPerSecond = 0.6f;
    public float minBrightness = 0.15f;

    TMP_Text text;
    Color baseColor;
    float timer;

    void Start()
    {
        text = GetComponent<TMP_Text>();
        baseColor = text.color;
    }

    void Update()
    {
        if (timer > 0f)
        {
            timer -= Time.unscaledDeltaTime;
            float k = Random.value > 0.5f ? minBrightness : 0.6f;
            Color c = baseColor * k;
            c.a = baseColor.a;
            text.color = c;
        }
        else
        {
            text.color = baseColor;
            if (Random.value < flickersPerSecond * Time.unscaledDeltaTime)
                timer = Random.Range(0.05f, 0.35f);
        }
    }
}