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
    [SerializeField] private string runStartScene = "Assets/Scenes/Level1Tutorial/Battlefield1.unity";
    [SerializeField] private string runStartSpawnId = "FromArea3";

    [Header("Continue")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Color disabledLabelColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);

    [Header("Replay Tutorial")]
    [SerializeField] private string replayTutorialLabel = "REPLAY TUTORIAL";

    [Header("Button Labels")]
    [SerializeField] private float labelPadding = 28f;
    [SerializeField] private float labelHeightFill = 0.8f;

    private const string ReplayTutorialButtonName = "ReplayTutorialButton";

    private static bool launchChecked = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetLaunchCheck()
    {
        launchChecked = false;
    }

    private void Start()
    {
        bool firstMenuThisLaunch = !launchChecked;
        launchChecked = true;

        if ((!firstMenuThisLaunch) &&
            (!string.IsNullOrEmpty(returningPlayerScene)) &&
            (GameProgress.TutorialComplete) &&
            (SceneManager.GetActiveScene().path != returningPlayerScene) &&
            (Application.CanStreamedLevelBeLoaded(returningPlayerScene)))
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

        AddReplayTutorialButton();
        FitButtonLabels();
    }

    private void FitButtonLabels()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsSortMode.None);
        TextMeshProUGUI[] labels = new TextMeshProUGUI[buttons.Length];
        float scale = 1f;
        float baseSize = 0f;

        for (int i = 0; i < buttons.Length; i++)
        {
            TextMeshProUGUI label = buttons[i].GetComponentInChildren<TextMeshProUGUI>(true);

            if (label == null || string.IsNullOrEmpty(label.text))
                continue;

            labels[i] = label;
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            baseSize = Mathf.Max(baseSize, label.fontSize);
        }

        if (baseSize <= 0f)
            return;

        for (int i = 0; i < labels.Length; i++)
        {
            TextMeshProUGUI label = labels[i];

            if (label == null)
                continue;

            label.fontSize = baseSize;
            Rect area = ((RectTransform)buttons[i].transform).rect;
            Vector2 preferred = label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity);
            float availableWidth = Mathf.Max(area.width - labelPadding * 2f, 1f);
            float availableHeight = Mathf.Max(area.height * labelHeightFill, 1f);

            if (preferred.x > 0f)
                scale = Mathf.Min(scale, availableWidth / preferred.x);

            if (preferred.y > 0f)
                scale = Mathf.Min(scale, availableHeight / preferred.y);
        }

        float fittedSize = Mathf.Floor(baseSize * scale);

        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] != null)
                labels[i].fontSize = fittedSize;
        }
    }

    private void AddReplayTutorialButton()
    {
        if (!GameProgress.TutorialComplete)
            return;

        Button newGameButton = FindMenuButton(nameof(NewGame));

        if (newGameButton == null || GameObject.Find(ReplayTutorialButtonName) != null)
            return;

        Button replayButton = Instantiate(newGameButton, newGameButton.transform.parent);
        replayButton.name = ReplayTutorialButtonName;
        replayButton.onClick = new Button.ButtonClickedEvent();
        replayButton.onClick.AddListener(ReplayTutorial);

        TextMeshProUGUI label = replayButton.GetComponentInChildren<TextMeshProUGUI>(true);

        if (label != null)
            label.text = replayTutorialLabel;

        Button quitButton = FindMenuButton(nameof(QuitGame));
        RectTransform newGameRect = (RectTransform)newGameButton.transform;
        RectTransform replayRect = (RectTransform)replayButton.transform;

        if (continueButton == null || quitButton == null)
        {
            replayRect.anchoredPosition = newGameRect.anchoredPosition + new Vector2(0f, -newGameRect.rect.height * 1.3f);
            return;
        }

        RectTransform continueRect = (RectTransform)continueButton.transform;
        RectTransform quitRect = (RectTransform)quitButton.transform;

        replayButton.transform.SetSiblingIndex(newGameButton.transform.GetSiblingIndex() + 1);

        float spacing = newGameRect.anchoredPosition.y - continueRect.anchoredPosition.y;
        float top = continueRect.anchoredPosition.y - spacing * 0.6f;
        float bottom = quitRect.anchoredPosition.y;
        float step = (bottom - top) / 3f;

        RectTransform[] order = { continueRect, newGameRect, replayRect, quitRect };

        for (int i = 0; i < order.Length; i++)
            order[i].anchoredPosition = new Vector2(order[i].anchoredPosition.x, top + step * i);
    }

    private static Button FindMenuButton(string methodName)
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentMethodName(i) == methodName)
                    return button;
            }
        }

        return null;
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
        GameProgress.ClearKeepingTutorial();

        if (GameProgress.TutorialComplete && !string.IsNullOrEmpty(runStartScene))
        {
            GameProgress.Travel(runStartScene, runStartSpawnId, EntryReason.NewArea);
            return;
        }

        PlayGame();
    }

    public void ReplayTutorial()
    {
        GameProgress.ClearKeepingTutorial();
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
