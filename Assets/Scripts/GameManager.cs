using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int fusesRequired = 3;
    public string nextScene = "";   // leave empty on the LAST level; set to the next level's scene name otherwise
    public ElevatorButton elevator;
    public int FusesCollected { get; private set; }
    public float Elapsed { get; private set; }
    public bool Finished { get; private set; }

    void Awake() { Instance = this; Time.timeScale = 1f; }

    void Start() { if (HUD.Instance != null) HUD.Instance.SetObjective(FusesCollected, fusesRequired, false); }

    void Update()
    {
        if (!Finished) Elapsed += Time.deltaTime;
        else if (Input.GetKeyDown(KeyCode.R))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void CollectFuse()
    {
        FusesCollected++;
        bool done = FusesCollected >= fusesRequired;
        if (done && elevator) elevator.SetPowered(true);
        if (HUD.Instance != null) HUD.Instance.SetObjective(FusesCollected, fusesRequired, done);
    }

    public void Win()
    {
        if (Finished) return;
        GameSession.TotalTime += Elapsed;
        if (!string.IsNullOrEmpty(nextScene))
        {
            var p = FindObjectOfType<PlayerController>();
            if (p != null) GameSession.CarriedStamina = p.Stamina;   // stamina carries to the next level
            SceneManager.LoadScene(nextScene);
        }
        else End(true);
    }

    // The entity caught the player: play the jump scare if there is one, then show the end screen
    public void GameOver()
    {
        if (Finished) return;
        if (JumpScare.Instance != null) JumpScare.Instance.Play();
        else End(false);
    }

    public void GameOverNow() => End(false);

    void End(bool won)
    {
        if (Finished) return;
        Finished = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (HUD.Instance != null) HUD.Instance.ShowEnd(won, Elapsed);
    }
}