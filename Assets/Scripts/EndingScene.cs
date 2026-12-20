using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to an empty object in the Ending scene (the builder tool does this for you).
public class EndingScene : MonoBehaviour
{
    public CanvasGroup titleGroup;       // holds "YOU ESCAPED" and the time
    public TMP_Text timeText;
    public RectTransform credits;        // scrolling credits text
    public GameObject menuButton;
    public string menuScene = "MainMenu";

    public float fadeTime = 2.5f;
    public float buttonDelay = 5f;
    public float creditsSpeed = 55f;
    public float containerHeight = 380f;
    public float textHeight = 800f;

    bool buttonShown;

    IEnumerator Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (titleGroup) titleGroup.alpha = 0f;
        if (menuButton) menuButton.SetActive(false);

        if (timeText)
        {
            float t = GameSession.TotalTime;
            timeText.text = t > 0f ? $"Total time: {(int)(t / 60):00}:{(int)(t % 60):00}" : "";
        }

        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            if (titleGroup) titleGroup.alpha = Mathf.Clamp01(t / fadeTime);
            yield return null;
        }
        if (titleGroup) titleGroup.alpha = 1f;

        yield return new WaitForSeconds(Mathf.Max(0f, buttonDelay - fadeTime));
        buttonShown = true;
        if (menuButton) menuButton.SetActive(true);
    }

    void Update()
    {
        if (credits)
        {
            credits.anchoredPosition += Vector2.up * creditsSpeed * Time.deltaTime;
            if (credits.anchoredPosition.y > containerHeight + textHeight)
                credits.anchoredPosition = Vector2.zero;   // loop the credits
        }

        if (Input.GetKeyDown(KeyCode.Escape) ||
            (buttonShown && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))))
            LoadMenu();
    }

    public void LoadMenu()
    {
        GameSession.Reset();
        SceneManager.LoadScene(menuScene);
    }
}