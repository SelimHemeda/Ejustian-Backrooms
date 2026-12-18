using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to an empty object in the level scene. Esc pauses and resumes.
// After a win or game over: R restarts (GameManager) and M returns to the main menu.
public class PauseMenu : MonoBehaviour
{
    public GameObject panel;
    public string menuScene = "MainMenu";

    bool paused;

    void Start()
    {
        if (panel) panel.SetActive(false);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.Finished)
        {
            if (Input.GetKeyDown(KeyCode.M)) LoadMenu();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (paused) Resume(); else Pause();
        }
    }

    public void Pause()
    {
        paused = true;
        panel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        paused = false;
        panel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuScene);
    }
}
