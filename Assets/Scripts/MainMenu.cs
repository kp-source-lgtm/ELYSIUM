using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "StartScene";

    // Hooked up to the Start button's OnClick.
    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    // Hooked up to the Quit button's OnClick.
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
