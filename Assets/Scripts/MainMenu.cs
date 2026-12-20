using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to an empty object in the MainMenu scene (the builder tool does this for you).
public class MainMenu : MonoBehaviour
{
    public string level0Scene = "Level0";
    public string level1Scene = "Level1";
    public string level2Scene = "Level2_Garage";

    public GameObject mainPanel, levelPanel, creditsPanel;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowMain();
    }

    // Buttons
    public void Play() => StartLevel(level0Scene);          // new game from Level 0
    public void PlayLevel0() => StartLevel(level0Scene);
    public void PlayLevel1() => StartLevel(level1Scene);
    public void PlayLevel2() => StartLevel(level2Scene);

    public void ShowMain() => Show(mainPanel);
    public void ShowLevels() => Show(levelPanel);
    public void ShowCredits() => Show(creditsPanel);

    void Show(GameObject target)
    {
        if (mainPanel) mainPanel.SetActive(target == mainPanel);
        if (levelPanel) levelPanel.SetActive(target == levelPanel);
        if (creditsPanel) creditsPanel.SetActive(target == creditsPanel);
    }

    void StartLevel(string scene)
    {
        GameSession.Reset();
        SceneManager.LoadScene(scene);
    }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}