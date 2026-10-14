using UnityEngine;
using UnityEngine.SceneManagement;

// Lives on the MenuManager object in the StartScreen scene.
// Each public method is hooked up to a button's On Click () list in the Inspector.
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "StartScene";
    [SerializeField] private string discordUrl = "https://discord.gg/nd8M4VHPn";

    public void PlayGame()
    {
        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OpenDiscord()
    {
        Application.OpenURL(discordUrl);
    }
}
