using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    public static HUD Instance;

    public TMP_Text objectiveText, promptText, timerText, endTitle, endTime;
    public Slider staminaBar, batteryBar;
    public GameObject endPanel;

    PlayerController player;
    Flashlight flashlight;

    void Awake() => Instance = this;

    void Start()
    {
        player = FindObjectOfType<PlayerController>();
        flashlight = FindObjectOfType<Flashlight>();
        endPanel.SetActive(false);
        promptText.text = "";
    }

    void Update()
    {
        staminaBar.value = player.Stamina / player.maxStamina;
        batteryBar.value = flashlight.Battery / flashlight.maxBattery;
        float t = GameManager.Instance.Elapsed;
        timerText.text = $"{(int)(t / 60):00}:{(int)(t % 60):00}";
    }

    public void SetPrompt(string s) => promptText.text = s;

    public void SetObjective(int have, int need, bool done) =>
        objectiveText.text = done ? "Power restored. Reach the elevator!" : $"Find the fuses: {have}/{need}";

    public void ShowEnd(bool won, float time)
    {
        endPanel.SetActive(true);
        endTitle.text = won ? "YOU ESCAPED" : "IT FOUND YOU";
        endTime.text = $"Time: {(int)(time / 60):00}:{(int)(time % 60):00}\nPress R to restart or M for the main menu";
    }
}
