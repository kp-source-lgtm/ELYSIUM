#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Editor-only rig for capturing gameplay video. Turn it on with Tools > Film Mode > Enabled.
// You keep playing from the normal gameplay camera; a second "film" camera renders the chosen
// shot into a render texture, which FilmRecorder (Assets/Editor) writes to Clips/.
[DefaultExecutionOrder(10000)]
public class FilmDirector : MonoBehaviour
{
    public const string EnabledPrefKey = "LateBloomers.FilmMode.Enabled";
    public const int FilmWidth = 1920;
    public const int FilmHeight = 1080;

    public enum PreviewMode { Corner, Fullscreen, Off }

    private enum ShotKind
    {
        Gameplay,      // copies the normal camera
        World,         // fixed offset in world space
        FollowFacing,  // sits relative to the player's facing and swings round slowly as they turn
        LockedFacing,  // relative to the facing at the moment you pick the shot; press again to re-aim
        Orbit,
        Tripod
    }

    private class Shot
    {
        public string Name;
        public ShotKind Kind;
        public Vector3 Offset;
        public Vector3 LookOffset;
        public float FieldOfView;
    }

    // Offsets are in metres. For the facing shots +Z is where the player faces, +X is their right.
    private static readonly Shot[] Shots =
    {
        new Shot { Name = "Gameplay", Kind = ShotKind.Gameplay },
        new Shot { Name = "Over shoulder", Kind = ShotKind.FollowFacing, Offset = new Vector3(0.55f, 1.65f, -1.9f), LookOffset = new Vector3(0.2f, 1.3f, 4f), FieldOfView = 50f },
        new Shot { Name = "Hero front", Kind = ShotKind.LockedFacing, Offset = new Vector3(0.7f, 0.55f, 2.4f), LookOffset = new Vector3(0f, 1.25f, 0f), FieldOfView = 42f },
        new Shot { Name = "Side tracking", Kind = ShotKind.LockedFacing, Offset = new Vector3(3f, 1.1f, 0.4f), LookOffset = new Vector3(0f, 1.1f, 0.6f), FieldOfView = 45f },
        new Shot { Name = "Low worm's-eye", Kind = ShotKind.World, Offset = new Vector3(-2.2f, 0.25f, -3.2f), LookOffset = new Vector3(0f, 1.6f, 0f), FieldOfView = 55f },
        new Shot { Name = "Close orbit", Kind = ShotKind.Orbit, Offset = new Vector3(0f, 1.4f, -3.4f), LookOffset = new Vector3(0f, 1.15f, 0f), FieldOfView = 45f },
        new Shot { Name = "Tripod", Kind = ShotKind.Tripod, LookOffset = new Vector3(0f, 1.2f, 0f) },
        new Shot { Name = "High close", Kind = ShotKind.World, Offset = new Vector3(0f, 5.5f, -2.6f), LookOffset = new Vector3(0f, 0.8f, 0f), FieldOfView = 45f },
    };

    private static readonly float[] SlowMotionScales = { 0.5f, 0.3f, 0.15f };

    // Set by FilmRecorder so the overlay can show recording state.
    public static bool IsRecording;
    public static float RecordingStartTime;
    public static string LastSavedClip;
    public static event Action RecordToggleRequested;

    public static FilmDirector Instance { get; private set; }

    public RenderTexture FilmTexture { get; private set; }
    public bool RecordFilmCamera { get; private set; } = true;
    public string CurrentShotName => Shots[shotIndex].Name;

    [SerializeField] private float followSmoothTime = 0.12f;
    [SerializeField] private float rotationSharpness = 10f;
    [SerializeField] private float facingSharpness = 2.5f;
    [SerializeField] private float orbitDegreesPerSecond = 18f;
    [SerializeField] private float wallPadding = 0.2f;

    private Camera filmCamera;
    private Camera gameplayCamera;
    private Camera settingsCopiedFrom;
    private Transform player;
    private Health playerHealth;
    private CharacterController playerController;
    private int obstacleMask;

    private int shotIndex;
    private PreviewMode previewMode = PreviewMode.Corner;
    private bool showHelp = true;
    private string toast;
    private float toastUntil;

    private Vector3 followVelocity;
    private bool snapNextFrame = true;
    private float shotYaw;
    private float orbitAngle;
    private Vector3 tripodPosition;

    private bool invincible;
    private bool infiniteSuper;
    private Supercharge playerSupercharge;

    private bool hudHidden;
    private float nextHudScanTime;
    private readonly List<Canvas> hiddenCanvases = new List<Canvas>();

    private bool slowMotionToggled;
    private int slowMotionIndex = 1;
    private bool frozen;
    private float baseFixedDeltaTime;

    private GUIStyle labelStyle;
    private GUIStyle toastStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (!UnityEditor.EditorPrefs.GetBool(EnabledPrefKey, false) || Instance != null)
            return;

        GameObject rig = new GameObject("[Film Director]");
        DontDestroyOnLoad(rig);
        rig.AddComponent<FilmDirector>();
    }

    private void Awake()
    {
        Instance = this;
        baseFixedDeltaTime = Time.fixedDeltaTime;
        obstacleMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Enemy", "UI", "Ignore Raycast");

        FilmTexture = new RenderTexture(FilmWidth, FilmHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            name = "FilmTexture"
        };
        FilmTexture.Create();

        GameObject cameraObject = new GameObject("Film Camera");
        cameraObject.transform.SetParent(transform, false);
        filmCamera = cameraObject.AddComponent<Camera>();
        filmCamera.enabled = false;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        RestoreHud();
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDeltaTime;

        if (FilmTexture != null)
        {
            FilmTexture.Release();
            Destroy(FilmTexture);
        }

        if (Instance == this)
            Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        gameplayCamera = null;
        settingsCopiedFrom = null;
        player = null;
        playerHealth = null;
        playerSupercharge = null;
        hiddenCanvases.Clear();
        snapNextFrame = true;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        for (int i = 0; i < Shots.Length; i++)
        {
            if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
                SelectShot(i);
        }

        if (keyboard.vKey.wasPressedThisFrame)
            previewMode = (PreviewMode)(((int)previewMode + 1) % 3);

        if (keyboard.f2Key.wasPressedThisFrame)
        {
            invincible = !invincible;
            ShowToast(invincible ? "Invincible ON" : "Invincible OFF");
        }

        if (keyboard.f11Key.wasPressedThisFrame)
        {
            infiniteSuper = !infiniteSuper;
            ShowToast(infiniteSuper ? "Infinite super ON" : "Infinite super OFF");
        }

        if (keyboard.f5Key.wasPressedThisFrame)
            SetHudHidden(!hudHidden);

        if (keyboard.f6Key.wasPressedThisFrame)
        {
            slowMotionToggled = !slowMotionToggled;
            ApplyTimeScale();
        }

        if (keyboard.f7Key.wasPressedThisFrame)
        {
            slowMotionIndex = (slowMotionIndex + 1) % SlowMotionScales.Length;
            ApplyTimeScale();
            ShowToast($"Slow-mo speed {SlowMotionScales[slowMotionIndex]}x");
        }

        if (keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.leftCtrlKey.wasReleasedThisFrame)
            ApplyTimeScale();

        if (keyboard.f8Key.wasPressedThisFrame)
        {
            frozen = !frozen;
            ApplyTimeScale();
        }

        if (keyboard.f9Key.wasPressedThisFrame)
            RecordToggleRequested?.Invoke();

        if (keyboard.f10Key.wasPressedThisFrame && !IsRecording)
            RecordFilmCamera = !RecordFilmCamera;

        if (keyboard.f12Key.wasPressedThisFrame)
            showHelp = !showHelp;

        if (hudHidden && Time.unscaledTime >= nextHudScanTime)
            HideCanvases();
    }

    private void LateUpdate()
    {
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;

        if (player == null)
        {
            player = FindPlayer();
            playerHealth = player != null ? player.GetComponent<Health>() : null;
            playerController = player != null ? player.GetComponent<CharacterController>() : null;
            playerSupercharge = player != null ? player.GetComponent<Supercharge>() : null;
        }

        // Re-applied every frame so it survives scene loads and respawned players.
        if (playerHealth != null)
            playerHealth.Invincible = invincible;
        if (playerSupercharge != null)
            playerSupercharge.AlwaysAvailable = infiniteSuper;

        bool recordingGameView = IsRecording && !RecordFilmCamera;
        bool needFilm = gameplayCamera != null && !recordingGameView
            && (IsRecording || previewMode != PreviewMode.Off);

        filmCamera.enabled = needFilm;
        if (!needFilm)
            return;

        MatchCameraSettings();
        UpdateShot();
    }

    private void SelectShot(int index)
    {
        Shot shot = Shots[index];
        Transform current = filmCamera.enabled ? filmCamera.transform : gameplayCamera != null ? gameplayCamera.transform : null;

        if (shot.Kind == ShotKind.Tripod && gameplayCamera != null)
        {
            // Plant the tripod wherever the gameplay camera is right now. Fly there first with
            // the free camera (F1) to choose the spot, then press 7.
            tripodPosition = gameplayCamera.transform.position;
        }

        if (shot.Kind == ShotKind.Orbit && player != null && current != null)
        {
            // Shot offsets sit behind the player (-Z), so start the orbit from the current side.
            Vector3 fromPlayer = current.position - player.position;
            orbitAngle = Mathf.Atan2(-fromPlayer.x, -fromPlayer.z) * Mathf.Rad2Deg;
        }

        if (player != null)
            shotYaw = player.eulerAngles.y;

        shotIndex = index;
        snapNextFrame = true;
        ShowToast($"Shot {index + 1}: {shot.Name}");
    }

    private void ShowToast(string message)
    {
        toast = message;
        toastUntil = Time.unscaledTime + 1.5f;
    }

    private void MatchCameraSettings()
    {
        // Camera.CopyFrom also copies the transform, so only do it when the source camera
        // changes, never per frame, or it drags the film camera back to the gameplay view.
        if (settingsCopiedFrom != gameplayCamera)
        {
            filmCamera.CopyFrom(gameplayCamera);
            filmCamera.targetTexture = FilmTexture;
            filmCamera.depth = gameplayCamera.depth - 1f;
            filmCamera.aspect = (float)FilmWidth / FilmHeight;

            UniversalAdditionalCameraData source = gameplayCamera.GetUniversalAdditionalCameraData();
            UniversalAdditionalCameraData target = filmCamera.GetUniversalAdditionalCameraData();
            if (source != null && target != null)
            {
                target.renderType = CameraRenderType.Base;
                target.renderPostProcessing = source.renderPostProcessing;
                target.antialiasing = source.antialiasing;
                target.antialiasingQuality = source.antialiasingQuality;
                target.renderShadows = source.renderShadows;
                target.volumeLayerMask = source.volumeLayerMask;
            }

            settingsCopiedFrom = gameplayCamera;
            snapNextFrame = true;
        }

        Shot shot = Shots[shotIndex];
        if (shot.Kind == ShotKind.Gameplay)
        {
            filmCamera.fieldOfView = gameplayCamera.fieldOfView;
            filmCamera.nearClipPlane = gameplayCamera.nearClipPlane;
        }
        else
        {
            if (shot.FieldOfView > 0f)
                filmCamera.fieldOfView = shot.FieldOfView;
            filmCamera.nearClipPlane = 0.05f;
        }
    }

    private void UpdateShot()
    {
        Shot shot = Shots[shotIndex];
        Transform cameraTransform = filmCamera.transform;
        float deltaTime = Time.unscaledDeltaTime;

        if (shot.Kind == ShotKind.Gameplay || player == null)
        {
            cameraTransform.SetPositionAndRotation(gameplayCamera.transform.position, gameplayCamera.transform.rotation);
            return;
        }

        Vector3 feet = FeetPosition();
        Vector3 desiredPosition;
        Vector3 lookTarget;

        switch (shot.Kind)
        {
            case ShotKind.FollowFacing:
            case ShotKind.LockedFacing:
            {
                if (shot.Kind == ShotKind.FollowFacing)
                    shotYaw = Mathf.LerpAngle(shotYaw, player.eulerAngles.y, 1f - Mathf.Exp(-facingSharpness * deltaTime));

                Quaternion yaw = Quaternion.Euler(0f, shotYaw, 0f);
                desiredPosition = feet + yaw * shot.Offset;
                lookTarget = feet + yaw * shot.LookOffset;
                break;
            }
            case ShotKind.Orbit:
            {
                orbitAngle += orbitDegreesPerSecond * deltaTime;
                Quaternion yaw = Quaternion.Euler(0f, orbitAngle, 0f);
                desiredPosition = feet + yaw * shot.Offset;
                lookTarget = feet + shot.LookOffset;
                break;
            }
            case ShotKind.Tripod:
                desiredPosition = tripodPosition;
                lookTarget = feet + shot.LookOffset;
                break;
            default:
                desiredPosition = feet + shot.Offset;
                lookTarget = feet + shot.LookOffset;
                break;
        }

        if (shot.Kind != ShotKind.Tripod)
            desiredPosition = PullInFrontOfWalls(feet + Vector3.up * 1.2f, desiredPosition);

        if (snapNextFrame)
        {
            followVelocity = Vector3.zero;
            cameraTransform.position = desiredPosition;
            cameraTransform.rotation = Quaternion.LookRotation(lookTarget - desiredPosition);
            snapNextFrame = false;
            return;
        }

        cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, desiredPosition, ref followVelocity,
            followSmoothTime, Mathf.Infinity, deltaTime);

        Vector3 lookDirection = lookTarget - cameraTransform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            float smoothing = 1f - Mathf.Exp(-rotationSharpness * deltaTime);
            cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, Quaternion.LookRotation(lookDirection), smoothing);
        }
    }

    // The player's pivot is the middle of its CharacterController capsule, not its feet, so
    // measure shot heights from the bottom of the capsule.
    private Vector3 FeetPosition()
    {
        if (playerController == null)
            return player.position;

        float scale = player.lossyScale.y;
        Vector3 centre = player.TransformPoint(playerController.center);
        return centre + Vector3.down * (playerController.height * 0.5f * scale);
    }

    // Close shots put the camera a couple of metres from the player, which often lands inside
    // a wall or pillar. Slide it in along the line to the player until it's clear.
    private Vector3 PullInFrontOfWalls(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;
        if (distance < 0.01f)
            return to;

        if (Physics.SphereCast(from, wallPadding, direction / distance, out RaycastHit hit, distance, obstacleMask,
                QueryTriggerInteraction.Ignore))
            return from + direction / distance * Mathf.Max(hit.distance - 0.05f, 0.3f);

        return to;
    }

    private void ApplyTimeScale()
    {
        float scale = 1f;
        if (frozen)
            scale = 0f;
        else if (slowMotionToggled || (Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed))
            scale = SlowMotionScales[slowMotionIndex];

        Time.timeScale = scale;
        if (scale > 0f)
            Time.fixedDeltaTime = baseFixedDeltaTime * scale;
    }

    private void SetHudHidden(bool hidden)
    {
        hudHidden = hidden;
        if (hidden)
            HideCanvases();
        else
            RestoreHud();
    }

    private void HideCanvases()
    {
        nextHudScanTime = Time.unscaledTime + 0.25f;
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || !canvas.enabled)
                continue;

            canvas.enabled = false;
            hiddenCanvases.Add(canvas);
        }
    }

    private void RestoreHud()
    {
        foreach (Canvas canvas in hiddenCanvases)
        {
            if (canvas != null)
                canvas.enabled = true;
        }
        hiddenCanvases.Clear();
    }

    private static Transform FindPlayer()
    {
        PlayerController controller = FindFirstObjectByType<PlayerController>();
        if (controller != null)
            return controller.transform;

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        return tagged != null ? tagged.transform : null;
    }

    private void OnGUI()
    {
        // Anything drawn here would end up in a Game View recording, so stay hidden then.
        if (IsRecording && !RecordFilmCamera)
            return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
            labelStyle.normal.textColor = Color.white;
            toastStyle = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            toastStyle.normal.textColor = Color.white;
        }

        if (filmCamera.enabled && FilmTexture != null)
        {
            if (previewMode == PreviewMode.Fullscreen)
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), FilmTexture, ScaleMode.ScaleToFit, false);
            }
            else if (previewMode == PreviewMode.Corner)
            {
                float width = Screen.width * 0.28f;
                float height = width * FilmHeight / FilmWidth;
                Rect frame = new Rect(Screen.width - width - 12f, 12f, width, height);
                GUI.DrawTexture(new Rect(frame.x - 2f, frame.y - 2f, frame.width + 4f, frame.height + 4f), Texture2D.whiteTexture);
                GUI.DrawTexture(frame, FilmTexture, ScaleMode.StretchToFill, false);
            }
        }

        if (Time.unscaledTime < toastUntil)
            GUI.Box(new Rect(Screen.width * 0.5f - 180f, Screen.height * 0.12f, 360f, 44f), toast, toastStyle);

        string record = IsRecording
            ? $"<color=#ff4444>● REC {Time.realtimeSinceStartup - RecordingStartTime:0.0}s</color>"
            : "<color=#aaaaaa>○ idle</color>";
        string source = RecordFilmCamera ? "film cam" : "game view";
        string time = frozen ? "FROZEN" : Mathf.Approximately(Time.timeScale, 1f) ? "1x" : $"{Time.timeScale:0.##}x";
        string god = invincible ? "   <color=#ffd84a><b>INVINCIBLE</b></color>" : "";
        if (infiniteSuper)
            god += "   <color=#ffb347><b>INFINITE SUPER</b></color>";

        string status = $"{record}{god}   shot <b>{shotIndex + 1} {CurrentShotName}</b>   rec source <b>{source}</b>   time <b>{time}</b>   HUD <b>{(hudHidden ? "off" : "on")}</b>";
        if (!IsRecording && !string.IsNullOrEmpty(LastSavedClip))
            status += $"\n<color=#88ff88>saved {LastSavedClip}</color>";

        if (showHelp)
        {
            status += "\n1-8 shots: Gameplay, Over shoulder, Hero front, Side tracking, Worm's-eye, Close orbit, Tripod, High close" +
                      "\n(press 3 / 4 again to re-aim them off the player's current facing)   V preview corner/full/off" +
                      "\nF1 free cam (then 7 = tripod there)   F2 invincible   F11 infinite super   F5 HUD   F6 / hold Ctrl slow-mo   F7 slow amount   F8 freeze" +
                      "\nF9 record start/stop   F10 rec source   F12 hide this help";
        }

        GUI.Box(new Rect(8f, 8f, 760f, showHelp ? 108f : 44f), GUIContent.none);
        GUI.Label(new Rect(16f, 12f, 750f, 110f), status, labelStyle);
    }
}
#endif
