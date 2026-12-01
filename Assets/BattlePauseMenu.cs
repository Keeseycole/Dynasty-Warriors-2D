using UnityEngine;
using UnityEngine.SceneManagement;

public class BattlePauseMenu : MonoBehaviour
{
    [Header("⏸️ Pause Toggle & Panel")]
    public KeyCode pauseKey = KeyCode.Escape;
    public GameObject pauseMenuPanel;

    [Header("🚪 Quit Destination")]
    [Tooltip("Exact name of the scene to load when quitting (matches BattleEndManager).")]
    public string returnSceneName = "CharecterSelect";

    private bool isPaused = false;

    private void Start()
    {
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(pauseKey))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
    }

    public void QuitBattle()
    {
        // Always restore normal time before changing scenes so the next menu isn't frozen
        isPaused = false;
        Time.timeScale = 1f;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopMusic();
        }

        if (CharacterSelectManager.Instance != null)
        {
            CharacterSelectManager.Instance.LoadGameScene(returnSceneName);
        }
        else
        {
            SceneManager.LoadScene(returnSceneName);
        }
    }
}
