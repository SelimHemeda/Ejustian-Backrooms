using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to an empty object in the MainMenu scene. The buttons call Play() and Quit().
public class MainMenu : MonoBehaviour
{
    public string firstLevel = "Level2_Garage";

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Play() => SceneManager.LoadScene(firstLevel);

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
