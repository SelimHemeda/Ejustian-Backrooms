using System.Collections.Generic;
using UnityEngine;

public class PoolDrain : MonoBehaviour
{
    public List<Transform> water = new List<Transform>();
    public Material waterMaterial;
    public ExitZone exitZone;
    public GameObject exitHatch;
    public float fullY = 0.45f, drainedY = -0.15f, drainSpeed = 0.05f;
    public Vector2 scrollSpeed = new Vector2(0.03f, 0.018f);

    float currentY;
    bool drained;

    void Start() => currentY = fullY;

    void Update()
    {
        if (waterMaterial) waterMaterial.mainTextureOffset += scrollSpeed * Time.deltaTime;

        var gm = GameManager.Instance;
        if (gm == null) return;

        float progress = Mathf.Clamp01((float)gm.FusesCollected / Mathf.Max(1, gm.fusesRequired));
        float target = Mathf.Lerp(fullY, drainedY, progress);
        currentY = Mathf.MoveTowards(currentY, target, drainSpeed * Time.deltaTime);

        foreach (var w in water)
        {
            var p = w.position;
            p.y = currentY;
            w.position = p;
        }

        if (!drained && progress >= 1f && Mathf.Approximately(currentY, drainedY))
        {
            drained = true;
            if (exitHatch) exitHatch.SetActive(true);
            if (exitZone) exitZone.enabled = true;
        }
    }

    void LateUpdate()
    {
        var gm = GameManager.Instance;
        if (gm == null || HUD.Instance == null || gm.Finished) return;
        HUD.Instance.objectiveText.text =
            drained ? "The pool is drained. Find the exit!" :
            gm.FusesCollected >= gm.fusesRequired ? "Draining..." :
            $"Turn the valves: {gm.FusesCollected}/{gm.fusesRequired}";
    }
}