using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.SceneManagement;

// Starts/stops Unity Recorder takes when FilmDirector asks (F9 in play mode).
// Each take is saved to <project>/Clips/<scene>_<shot>_<timestamp>.mp4.
[InitializeOnLoad]
public static class FilmRecorder
{
    private const string MenuEnabled = "Tools/Film Mode/Enabled";
    private const string MenuFlip = "Tools/Film Mode/Flip Film Cam Clips Vertically";
    private const string MenuOpenFolder = "Tools/Film Mode/Open Clips Folder";
    private const string FlipPrefKey = "LateBloomers.FilmMode.Flip";
    private const float FrameRate = 60f;

    private static RecorderController controller;
    private static string currentClipPath;

    static FilmRecorder()
    {
        FilmDirector.RecordToggleRequested -= ToggleRecording;
        FilmDirector.RecordToggleRequested += ToggleRecording;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static string ClipsFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Clips"));

    [MenuItem(MenuEnabled)]
    private static void ToggleEnabled()
    {
        bool enabled = !EditorPrefs.GetBool(FilmDirector.EnabledPrefKey, false);
        EditorPrefs.SetBool(FilmDirector.EnabledPrefKey, enabled);
        Debug.Log(enabled
            ? "Film Mode on: the film rig spawns next time you enter Play mode."
            : "Film Mode off.");
    }

    [MenuItem(MenuEnabled, true)]
    private static bool ToggleEnabledValidate()
    {
        Menu.SetChecked(MenuEnabled, EditorPrefs.GetBool(FilmDirector.EnabledPrefKey, false));
        return true;
    }

    [MenuItem(MenuFlip)]
    private static void ToggleFlip()
    {
        EditorPrefs.SetBool(FlipPrefKey, !EditorPrefs.GetBool(FlipPrefKey, false));
    }

    [MenuItem(MenuFlip, true)]
    private static bool ToggleFlipValidate()
    {
        Menu.SetChecked(MenuFlip, EditorPrefs.GetBool(FlipPrefKey, false));
        return true;
    }

    [MenuItem(MenuOpenFolder)]
    private static void OpenClipsFolder()
    {
        Directory.CreateDirectory(ClipsFolder);
        EditorUtility.RevealInFinder(ClipsFolder + Path.DirectorySeparatorChar);
    }

    private static void ToggleRecording()
    {
        if (controller != null && controller.IsRecording())
            StopRecording();
        else
            StartRecording();
    }

    private static void StartRecording()
    {
        FilmDirector director = FilmDirector.Instance;
        if (director == null)
            return;

        Directory.CreateDirectory(ClipsFolder);

        MovieRecorderSettings movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Film Take";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            // The "High" preset goes through the legacy path and comes out as Constrained Baseline at
            // ~15 Mbps, which turns particles and fast motion into blocky smears. Custom lets us pick
            // the H.264 High profile and a bitrate that holds up for 60 fps combat footage.
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom,
            EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High,
            TargetBitRate = 60f,
            GopSize = 30,
            NumConsecutiveBFrames = 2
        };
        movie.AudioInputSettings.PreserveAudio = true;

        if (director.RecordFilmCamera)
        {
            movie.ImageInputSettings = new RenderTextureInputSettings
            {
                RenderTexture = director.FilmTexture,
                FlipFinalOutput = EditorPrefs.GetBool(FlipPrefKey, false)
            };
        }
        else
        {
            movie.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = FilmDirector.FilmWidth,
                OutputHeight = FilmDirector.FilmHeight
            };
        }

        string shot = director.RecordFilmCamera ? director.CurrentShotName : "GameView";
        string fileName = $"{SceneManager.GetActiveScene().name}_{Sanitise(shot)}_{DateTime.Now:yyyyMMdd_HHmmss}";
        currentClipPath = Path.Combine(ClipsFolder, fileName);
        movie.OutputFile = currentClipPath;

        RecorderControllerSettings settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = FrameRate;
        settings.CapFrameRate = true;

        controller = new RecorderController(settings);
        controller.PrepareRecording();
        if (!controller.StartRecording())
        {
            Debug.LogError("Film Mode: Unity Recorder failed to start. Check the Console for Recorder errors.");
            controller = null;
            return;
        }

        FilmDirector.IsRecording = true;
        FilmDirector.RecordingStartTime = Time.realtimeSinceStartup;
        Debug.Log($"Film Mode: recording {fileName}.mp4");
    }

    private static void StopRecording()
    {
        if (controller == null)
            return;

        if (controller.IsRecording())
            controller.StopRecording();
        controller = null;

        FilmDirector.IsRecording = false;
        FilmDirector.LastSavedClip = Path.GetFileName(currentClipPath) + ".mp4";
        Debug.Log($"Film Mode: saved {currentClipPath}.mp4");
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingPlayMode)
            StopRecording();
    }

    private static string Sanitise(string value)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars())
            value = value.Replace(invalid, '-');
        return value.Replace(' ', '-');
    }
}
