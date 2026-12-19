using UnityEngine;

public class PoolAudio : MonoBehaviour
{
    public Transform player;
    public WadingEffect wading;

    [Header("Optional: your own clips (leave empty to use the generated sounds)")]
    public AudioClip humClip, dripClip, splashClip, wadeClip;

    [Header("Volumes")]
    [Range(0, 1)] public float humVolume = 0.15f;
    [Range(0, 1)] public float dripVolume = 0.6f;
    [Range(0, 1)] public float splashVolume = 0.8f;
    [Range(0, 1)] public float wadeVolume = 0.35f;
    public bool addReverb = true;

    const int SR = 44100;
    CharacterController cc;
    bool wasWading;
    float dripTimer, stepTimer;

    void Start()
    {
        if (!humClip) humClip = MakeHum();
        if (!dripClip) dripClip = MakeDrip();
        if (!splashClip) splashClip = MakeNoise("splash", 0.7f, 6f, 0.25f, 2.5f);
        if (!wadeClip) wadeClip = MakeNoise("wade", 0.4f, 9f, 0.18f, 2f);

        var hum = gameObject.AddComponent<AudioSource>();
        hum.clip = humClip;
        hum.loop = true;
        hum.volume = humVolume;
        hum.spatialBlend = 0f;
        hum.Play();

        if (player) cc = player.GetComponent<CharacterController>();
        dripTimer = Random.Range(1f, 3f);

        if (addReverb && player)
        {
            var listener = player.GetComponentInChildren<AudioListener>();
            if (listener && !listener.GetComponent<AudioReverbFilter>())
            {
                var rf = listener.gameObject.AddComponent<AudioReverbFilter>();
                rf.reverbPreset = AudioReverbPreset.Bathroom;
            }
        }
    }

    void Update()
    {
        if (!player || Time.timeScale == 0f) return;

        dripTimer -= Time.deltaTime;
        if (dripTimer <= 0f)
        {
            dripTimer = Random.Range(1.5f, 5f);
            Vector2 o = Random.insideUnitCircle.normalized * Random.Range(4f, 14f);
            PlayAt(dripClip, player.position + new Vector3(o.x, Random.Range(0f, 1.5f), o.y), dripVolume, Random.Range(0.8f, 1.3f));
        }

        bool w = wading != null && wading.IsWading;
        if (w && !wasWading) PlayAt(splashClip, player.position, splashVolume, Random.Range(0.9f, 1.1f));
        if (!w && wasWading) PlayAt(splashClip, player.position, splashVolume * 0.6f, 1.2f);
        wasWading = w;

        if (w && cc && cc.velocity.magnitude > 0.5f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = Mathf.Clamp(1.5f / cc.velocity.magnitude, 0.25f, 0.8f);
                PlayAt(wadeClip, player.position, wadeVolume, Random.Range(0.85f, 1.15f));
            }
        }
    }

    void PlayAt(AudioClip clip, Vector3 pos, float vol, float pitch)
    {
        if (!clip) return;
        var g = new GameObject("sfx");
        g.transform.position = pos;
        var s = g.AddComponent<AudioSource>();
        s.clip = clip;
        s.volume = vol;
        s.pitch = pitch;
        s.spatialBlend = 1f;
        s.minDistance = 2f;
        s.maxDistance = 30f;
        s.Play();
        Destroy(g, clip.length / pitch + 0.2f);
    }

    // ---------- generated sounds ----------
    static AudioClip Make(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    static AudioClip MakeHum()
    {
        var d = new float[SR];   // exactly 1 second, whole cycles, so it loops seamlessly
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            d[i] = 0.5f * Mathf.Sin(2f * Mathf.PI * 60f * t)
                 + 0.3f * Mathf.Sin(2f * Mathf.PI * 120f * t)
                 + 0.15f * Mathf.Sin(2f * Mathf.PI * 180f * t)
                 + 0.08f * Mathf.Sin(2f * Mathf.PI * 360f * t);
        }
        return Make("hum", d);
    }

    static AudioClip MakeDrip()
    {
        int n = (int)(SR * 0.5f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = Mathf.Lerp(2200f, 900f, Mathf.Clamp01(t * 8f));
            phase += 2f * Mathf.PI * f / SR;
            d[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 14f) * 0.8f;
        }
        int delay = (int)(SR * 0.13f);
        for (int i = n - 1; i >= delay; i--) d[i] += d[i - delay] * 0.35f;   // small echo
        return Make("drip", d);
    }

    static AudioClip MakeNoise(string name, float length, float decay, float lowpass, float gain)
    {
        int n = (int)(SR * length);
        var d = new float[n];
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            prev += ((Random.value * 2f - 1f) - prev) * lowpass;
            d[i] = Mathf.Clamp(prev * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 80f) * gain, -1f, 1f);
        }
        return Make(name, d);
    }
}