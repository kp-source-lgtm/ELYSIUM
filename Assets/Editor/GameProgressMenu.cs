using UnityEditor;
using UnityEngine;

public static class GameProgressMenu
{
    [MenuItem("Tools/Late Bloomers/Save File/Print")]
    private static void Print()
    {
        Debug.Log($"Save file at {GameProgress.SavePath}\n{GameProgress.Describe()}");
    }

    [MenuItem("Tools/Late Bloomers/Save File/Clear")]
    private static void Clear()
    {
        GameProgress.Clear();
        Debug.Log($"Save file cleared at {GameProgress.SavePath}");
    }

    [MenuItem("Tools/Late Bloomers/Save File/Open Folder")]
    private static void OpenFolder()
    {
        EditorUtility.RevealInFinder(GameProgress.SavePath);
    }
}
