using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ElevatorMenuBuilder
{
    private const string ElevatorScene = "Assets/Scenes/Level1Tutorial/SceneElevator.unity";
    private const string FontAssetPath = "Assets/UI/Fonts/VT323 SDF.asset";
    private const string LogoPath = "Assets/UI/Logo.png";
    private const string TutorialStartScene = "Scenes/Level1Tutorial/BeginningArea";

    private const float ColumnX = 524f;
    private const float FirstButtonY = -141f;
    private const float ButtonSpacing = 129f;
    private static readonly Vector2 ButtonSize = new Vector2(560f, 100f);

    [MenuItem("Tools/Late Bloomers/Build Elevator Menu")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        Sprite buttonSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        Scene scene = EditorSceneManager.OpenScene(ElevatorScene, OpenSceneMode.Single);

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "MenuCanvas" || root.name == "MenuManager" || root.name == "EventSystem")
                Object.DestroyImmediate(root);
        }

        GameObject managerObject = new GameObject("MenuManager");
        MainMenu menu = managerObject.AddComponent<MainMenu>();

        GameObject canvasObject = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject logoObject = CreateUI("Logo", canvasObject.transform, typeof(Image));
        SetRect(logoObject.transform, new Vector2(ColumnX, 191f), new Vector2(700f, 379f));
        Image logoImage = logoObject.GetComponent<Image>();
        logoImage.sprite = logo;
        logoImage.preserveAspect = true;

        Button continueButton = CreateButton(canvasObject.transform, "ContinueButton", "CONTINUE", 0, font, buttonSprite, menu.ContinueGame);
        CreateButton(canvasObject.transform, "NewGameButton", "NEW GAME", 1, font, buttonSprite, menu.NewGame);
        CreateButton(canvasObject.transform, "QuitButton", "QUIT", 2, font, buttonSprite, menu.QuitGame);

        SerializedObject serializedMenu = new SerializedObject(menu);
        serializedMenu.FindProperty("gameSceneName").stringValue = TutorialStartScene;
        serializedMenu.FindProperty("returningPlayerScene").stringValue = string.Empty;
        serializedMenu.FindProperty("continueButton").objectReferenceValue = continueButton;
        serializedMenu.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings();

        Debug.Log("Elevator menu built and saved.");
    }

    private static Button CreateButton(Transform parent, string name, string label, int index, TMP_FontAsset font, Sprite sprite, UnityAction onClick)
    {
        GameObject buttonObject = CreateUI(name, parent, typeof(Image), typeof(Button));
        SetRect(buttonObject.transform, new Vector2(ColumnX, FirstButtonY - index * ButtonSpacing), ButtonSize);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = Color.white;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = new Color(0.15f, 0.15f, 0.15f, 0.6f);
        colors.highlightedColor = new Color(0.5f, 0.5f, 0.5f, 0.9f);
        colors.pressedColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        UnityEventTools.AddPersistentListener(button.onClick, onClick);

        GameObject textObject = CreateUI("Text (TMP)", buttonObject.transform);
        RectTransform textRect = (RectTransform)textObject.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.text = label;
        text.enableAutoSizing = false;
        text.fontSize = 100f;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.characterSpacing = 6f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        return button;
    }

    private static GameObject CreateUI(string name, Transform parent, params System.Type[] components)
    {
        List<System.Type> types = new List<System.Type> { typeof(RectTransform) };
        types.AddRange(components);

        GameObject uiObject = new GameObject(name, types.ToArray());
        uiObject.layer = LayerMask.NameToLayer("UI");
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }

    private static void SetRect(Transform transform, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == ElevatorScene))
            return;

        scenes.Add(new EditorBuildSettingsScene(ElevatorScene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
    }
}
