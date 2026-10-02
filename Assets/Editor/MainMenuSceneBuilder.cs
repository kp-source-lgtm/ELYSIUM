using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Generates Assets/Scenes/MainMenu.unity (background, Start and Quit buttons, music)
// and puts it first in the build settings. Re-run to rebuild the scene from scratch.
public static class MainMenuSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string UiFolder = "Assets/UI/MainMenu/";
    private const string MusicPath = "Assets/Sounds/Late Bloomers OST.mp3";

    // Button layout, as fractions of the background image (measured from the top-left),
    // so the buttons line up under the title baked into the background.
    private const float ButtonLeft = 0.047f;
    private const float StartButtonFromTop = 0.53f;
    private const float QuitButtonFromTop = 0.66f;
    private const float ButtonScale = 0.8f;
    private const float LabelPadding = 40f; // transparent padding baked into the label PNGs

    [MenuItem("Tools/Late Bloomers/Build Main Menu Scene")]
    public static void Build()
    {
        Sprite background = ImportSprite(UiFolder + "MainMenuBackground.png");
        Sprite startLabel = ImportSprite(UiFolder + "ButtonStart.png");
        Sprite quitLabel = ImportSprite(UiFolder + "ButtonQuit.png");
        if (background == null || startLabel == null || quitLabel == null)
        {
            Debug.LogError("Main menu sprites are missing from " + UiFolder);
            return;
        }

        // Build in an additive scene so whatever scene is open (and unsaved) is left alone.
        Scene previousActive = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;

        var menuObject = new GameObject("MainMenu", typeof(MainMenu));
        var menu = menuObject.GetComponent<MainMenu>();

        AudioClip music = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        if (music != null)
        {
            var audio = menuObject.AddComponent<AudioSource>();
            audio.clip = music;
            audio.loop = true;
            audio.playOnAwake = true;
            audio.volume = 0.6f;
        }

        var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var backgroundObject = new GameObject("Background", typeof(Image), typeof(AspectRatioFitter));
        backgroundObject.transform.SetParent(canvasObject.transform, false);
        Stretch(backgroundObject.GetComponent<RectTransform>());
        var backgroundImage = backgroundObject.GetComponent<Image>();
        backgroundImage.sprite = background;
        backgroundImage.raycastTarget = false;
        var fitter = backgroundObject.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = background.rect.width / background.rect.height;

        Button startButton = CreateButton("StartButton", startLabel, backgroundObject.transform, StartButtonFromTop);
        Button quitButton = CreateButton("QuitButton", quitLabel, backgroundObject.transform, QuitButtonFromTop);
        UnityEventTools.AddPersistentListener(startButton.onClick, menu.StartGame);
        UnityEventTools.AddPersistentListener(quitButton.onClick, menu.QuitGame);

        startButton.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnDown = quitButton,
            selectOnUp = quitButton
        };
        quitButton.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = startButton,
            selectOnDown = startButton
        };

        var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystemObject.GetComponent<EventSystem>().firstSelectedGameObject = startButton.gameObject;

        EditorSceneManager.SaveScene(scene, ScenePath);
        if (previousActive.IsValid()) SceneManager.SetActiveScene(previousActive);
        EditorSceneManager.CloseScene(scene, true);

        AddToBuildSettingsFirst(ScenePath);
        Debug.Log("Built " + ScenePath + " and set it as the first scene in Build Settings.");
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
    }

    private static Button CreateButton(string name, Sprite label, Transform parent, float fromTop)
    {
        var buttonObject = new GameObject(name, typeof(Image), typeof(Button), typeof(MenuButtonHover));
        buttonObject.transform.SetParent(parent, false);

        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(ButtonLeft, 1f - fromTop);
        rect.pivot = new Vector2(LabelPadding / label.rect.width, 0.5f);
        rect.sizeDelta = label.rect.size * ButtonScale;
        rect.anchoredPosition = Vector2.zero;

        var image = buttonObject.GetComponent<Image>();
        image.sprite = label;

        var button = buttonObject.GetComponent<Button>();
        button.transition = Selectable.Transition.None; // MenuButtonHover handles feedback
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite ImportSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void AddToBuildSettingsFirst(string path)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
