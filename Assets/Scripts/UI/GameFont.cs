using TMPro;
using UnityEngine;

public static class GameFont
{
    private const string GameplayFontPath = "Fonts/Audiowide-Regular";

    public static TMP_FontAsset Gameplay => PickupCallout.GetFontAsset(Resources.Load<Font>(GameplayFontPath));

    public static void Apply(TMP_Text text)
    {
        TMP_FontAsset font = Gameplay;

        if (text != null && font != null)
            text.font = font;
    }
}
