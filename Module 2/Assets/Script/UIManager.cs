using UnityEngine;
using UnityEngine.SceneManagement;


public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject winPanel;
    public GameObject endPanel;

    [Header("References")]
    public RoomGenerator roomGenerator;

    [Header("Behavior")]
    public bool pauseTimeOnMenu = true;

    void Awake()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
        if (winPanel != null)
            winPanel.SetActive(false);
        if (endPanel != null)
            endPanel.SetActive(false);

        if (pauseTimeOnMenu)
            Time.timeScale = 0f;
    }

    public void OnPlayPressed()
    {
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (pauseTimeOnMenu)
            Time.timeScale = 1f;

        if (roomGenerator != null)
            roomGenerator.Generate();
    }

    public void OnQuitPressed()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void OnPlayAgainPressed()
    {
        if (pauseTimeOnMenu)
            Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ShowWin()
    {
        if (winPanel != null)
            winPanel.SetActive(true);
        if (pauseTimeOnMenu)
            Time.timeScale = 0f;
    }

    public void ShowEnd()
    {
        if (endPanel != null)
            endPanel.SetActive(true);
        if (pauseTimeOnMenu)
            Time.timeScale = 0f;
    }

    public void HideWin()
    {
        if (winPanel != null)
            winPanel.SetActive(false);
    }

    public void HideEnd()
    {
        if (endPanel != null)
            endPanel.SetActive(false);
    }
}
