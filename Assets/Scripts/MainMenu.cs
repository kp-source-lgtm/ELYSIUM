using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Lives on the MenuManager object in the StartScreen scene.
// Each public method is hooked up to a button's On Click () list in the Inspector.
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "StartScene";
    [SerializeField] private string discordUrl = "https://discord.gg/nd8M4VHPn";
    [SerializeField] private string returningPlayerScene = "Assets/Scenes/Level1Tutorial/SceneElevator.unity";

    [Header("Continue")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Color disabledLabelColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);

    private static bool launchChecked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetLaunchCheck()
    {
        launchChecked = false;
    }

    private void Start()
    {
        bool firstMenuThisLaunch = !launchChecked;
        launchChecked = true;

        if (firstMenuThisLaunch &&
            !string.IsNullOrEmpty(returningPlayerScene) &&
            GameProgress.TutorialComplete &&
            SceneManager.GetActiveScene().path != returningPlayerScene &&
            Application.CanStreamedLevelBeLoaded(returningPlayerScene))
        {
            SceneManager.LoadScene(returningPlayerScene, LoadSceneMode.Single);
            return;
        }

        if (continueButton != null && !GameProgress.CanContinue)
        {
            continueButton.interactable = false;

            TextMeshProUGUI label = continueButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.color = disabledLabelColor;
        }
    }

    public void PlayGame()
    {
        GameProgress.Travel(gameSceneName, null, EntryReason.NewArea);
    }

    public void ContinueGame()
    {
        if (!GameProgress.Continue())
            PlayGame();
    }

    public void NewGame()
    {
        GameProgress.Clear();
        PlayGame();
    }

    public void QuitGame()
    {
        GameProgress.Save();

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
