using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
   public void PlayGame()
    {
        SceneManager.LoadSceneAsync("CharecterSelect");
    }

    public void Quit()
    {
        Application.Quit();
    }
}
