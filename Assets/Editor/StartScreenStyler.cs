using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// One-off helper: restyles the objects you built in the StartScreen scene
// (ULTRAKILL-style layout, white VT323 text) and adds the early access subtitle and Discord button.
// Open StartScreen, then run Tools > Late Bloomers > Style Start Screen. Safe to run again.
public static class StartScreenStyler
{
    private const string FontPath = "Assets/UI/Fonts/VT323-Regular.ttf";
    private const string FontAssetPath = "Assets/UI/Fonts/VT323 SDF.asset";

    private static readonly Color DiscordBlue = new Color(0.345f, 0.396f, 0.949f, 1f);

    [MenuItem("Tools/Late Bloomers/Style Start Screen")]
    private static void Style()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("Open the StartScreen scene first (no Canvas found).");
            return;
        }

        TMP_FontAsset font = GetOrCreateFontAsset();
        if (font == null) return;

        // Menu logic lives on its own object so it's easy to find.
        GameObject managerObject = GameObject.Find("MenuManager");
        if (managerObject == null)
        {
            managerObject = new GameObject("MenuManager");
            Undo.RegisterCreatedObjectUndo(managerObject, "Create MenuManager");
        }
        MainMenu menu = managerObject.GetComponent<MainMenu>();
        if (menu == null) menu = Undo.AddComponent<MainMenu>(managerObject);

        // Logo: centred near the top.
        Transform logo = canvas.transform.Find("Logo");
        if (logo != null)
        {
            SetRect(logo, new Vector2(0.5f, 0.5f), new Vector2(0, 290), new Vector2(700, 379));
            var logoImage = logo.GetComponent<Image>();
            Undo.RecordObject(logoImage, "Style logo");
            logoImage.preserveAspect = true;
        }

        // "-- EARLY ACCESS --" under the logo.
        var subtitle = GetOrCreateText(canvas.transform, "EarlyAccessText");
        SetRect(subtitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 75), new Vector2(900, 60));
        StyleText(subtitle, font, "-- EARLY ACCESS --", 52, Color.white, 8);

        // Main buttons: wide dark bars that turn grey on hover.
        StyleMenuButton(canvas.transform, "PlayButton", font, "PLAY", -45, menu.PlayGame);
        StyleMenuButton(canvas.transform, "OptionsButton", font, "OPTIONS", -165, null);
        StyleMenuButton(canvas.transform, "QuitButton", font, "QUIT", -285, menu.QuitGame);

        // Discord: small outlined button under the menu.
        BuildDiscordButton(canvas.transform, font, menu.OpenDiscord);

        EditorSceneManager.MarkSceneDirty(canvas.scene);
        EditorSceneManager.SaveScene(canvas.scene);
        PutSceneFirstInBuild(canvas.scene.path);
        Debug.Log("Start screen styled and saved.");
    }

    // The first scene in the build list is the one the game opens on.
    private static void PutSceneFirstInBuild(string path)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == path || !System.IO.File.Exists(s.path));
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
    }

    private static void StyleMenuButton(Transform canvas, string name, TMP_FontAsset font, string label, float y, UnityAction onClick)
    {
        Transform buttonTransform = canvas.Find(name);
        if (buttonTransform == null)
        {
            Debug.LogWarning("Couldn't find " + name + " under Canvas, skipping it.");
            return;
        }

        SetRect(buttonTransform, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(560, 100));

        var image = buttonTransform.GetComponent<Image>();
        Undo.RecordObject(image, "Style button");
        image.color = Color.white; // the Button tints this, so keep it white

        var button = buttonTransform.GetComponent<Button>();
        Undo.RecordObject(button, "Style button");
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = new Color(0.15f, 0.15f, 0.15f, 0.6f);
        colors.highlightedColor = new Color(0.5f, 0.5f, 0.5f, 0.9f);
        colors.pressedColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        SetOnClick(button, onClick);

        var text = buttonTransform.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null) StyleText(text, font, label, 76, Color.white, 6);
    }

    private static void BuildDiscordButton(Transform canvas, TMP_FontAsset font, UnityAction onClick)
    {
        Transform existing = canvas.Find("DiscordButton");
        GameObject discord;
        if (existing != null)
        {
            discord = existing.gameObject;
        }
        else
        {
            discord = new GameObject("DiscordButton", typeof(RectTransform), typeof(Image), typeof(Button));
            discord.layer = LayerMask.NameToLayer("UI");
            discord.transform.SetParent(canvas, false);
            Undo.RegisterCreatedObjectUndo(discord, "Create Discord button");
        }
        SetRect(discord.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(260, 64));

        // The outer Image is the coloured border...
        var border = discord.GetComponent<Image>();
        Undo.RecordObject(border, "Style Discord button");
        border.color = DiscordBlue;

        // ...and an inset "Fill" Image on top of it is the button face that changes colour on hover.
        Transform fillTransform = discord.transform.Find("Fill");
        if (fillTransform == null)
        {
            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.layer = discord.layer;
            fillObject.transform.SetParent(discord.transform, false);
            fillTransform = fillObject.transform;
        }
        var fillRect = (RectTransform)fillTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3, 3);
        fillRect.offsetMax = new Vector2(-3, -3);
        var fill = fillTransform.GetComponent<Image>();
        fill.color = Color.white;
        fill.raycastTarget = false;

        var label = GetOrCreateText(discord.transform, "Text (TMP)");
        var labelRect = (RectTransform)label.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        StyleText(label, font, "DISCORD", 40, Color.white, 4);
        label.raycastTarget = false;

        var button = discord.GetComponent<Button>();
        Undo.RecordObject(button, "Style Discord button");
        button.targetGraphic = fill;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.black;
        colors.highlightedColor = new Color(DiscordBlue.r, DiscordBlue.g, DiscordBlue.b, 0.45f);
        colors.pressedColor = new Color(DiscordBlue.r, DiscordBlue.g, DiscordBlue.b, 0.7f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        SetOnClick(button, onClick);
    }

    private static TextMeshProUGUI GetOrCreateText(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null && existing.TryGetComponent(out TextMeshProUGUI found)) return found;

        var textObject = new GameObject(name, typeof(RectTransform));
        textObject.layer = LayerMask.NameToLayer("UI");
        textObject.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(textObject, "Create " + name);
        return textObject.AddComponent<TextMeshProUGUI>();
    }

    private static void StyleText(TextMeshProUGUI text, TMP_FontAsset font, string content, float size, Color color, float spacing)
    {
        Undo.RecordObject(text, "Style text");
        text.font = font;
        text.text = content;
        text.enableAutoSizing = false;
        text.fontSize = size;
        text.color = color;
        text.characterSpacing = spacing;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        EditorUtility.SetDirty(text);
    }

    private static void SetRect(Transform transform, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)transform;
        Undo.RecordObject(rect, "Position UI");
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetOnClick(Button button, UnityAction action)
    {
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static TMP_FontAsset GetOrCreateFontAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null) return existing;

        var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (sourceFont == null)
        {
            Debug.LogError("Font not found at " + FontPath);
            return null;
        }

        // Same settings as right-click > Create > TextMeshPro > Font Asset.
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        fontAsset.name = "VT323 SDF";
        AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

        fontAsset.atlasTextures[0].name = "VT323 SDF Atlas";
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        fontAsset.material.name = "VT323 SDF Material";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

        AssetDatabase.SaveAssets();
        return fontAsset;
    }
}
