using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class FreeCamera : MonoBehaviour
{
    [Header("Toggle")]
    [SerializeField] private Key toggleKey = Key.F1;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float fastMultiplier = 3f;
    [SerializeField] private float lookSensitivity = 0.15f;

    [Header("Player")]
    [SerializeField] private Transform player;

    private bool isActive;
    private float yaw;
    private float pitch;

    private Vector3 savedPosition;
    private Quaternion savedRotation;

    private Camera cam;
    private bool savedCameraEnabled;

    private PlayerInput playerInput;
    private bool playerInputWasActive;

    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private readonly List<Behaviour> pausedBehaviours = new List<Behaviour>();

    public bool IsActive => isActive;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame)
        {
            if (isActive)
                Deactivate();
            else
                Activate();
        }

        if (isActive)
            UpdateFreeMovement(keyboard, Mouse.current);
    }

    private void Activate()
    {
        isActive = true;

        savedPosition = transform.position;
        savedRotation = transform.rotation;

        Vector3 euler = transform.eulerAngles;
        yaw = euler.y;
        pitch = euler.x > 180f ? euler.x - 360f : euler.x;

        if (cam != null)
        {
            savedCameraEnabled = cam.enabled;
            cam.enabled = true;
        }

        pausedBehaviours.Clear();
        PauseBehaviour(GetComponent<FixedCameraFollow>());
        PauseBehaviour(GetComponent<TowerDemoCamera>());

        Transform playerRoot = FindPlayer();
        if (playerRoot == null)
            return;

        playerInput = playerRoot.GetComponentInChildren<PlayerInput>();
        if (playerInput != null)
        {
            playerInputWasActive = playerInput.inputIsActive;
            if (playerInputWasActive)
                playerInput.DeactivateInput();
        }

        hiddenRenderers.Clear();
        foreach (Renderer playerRenderer in playerRoot.GetComponentsInChildren<Renderer>())
        {
            if (!playerRenderer.enabled)
                continue;

            playerRenderer.enabled = false;
            hiddenRenderers.Add(playerRenderer);
        }
    }

    private void Deactivate()
    {
        isActive = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        transform.SetPositionAndRotation(savedPosition, savedRotation);

        if (cam != null && !savedCameraEnabled && OtherCameraEnabled())
            cam.enabled = false;

        foreach (Behaviour behaviour in pausedBehaviours)
        {
            if (behaviour != null)
                behaviour.enabled = true;
        }
        pausedBehaviours.Clear();

        foreach (Renderer playerRenderer in hiddenRenderers)
        {
            if (playerRenderer != null)
                playerRenderer.enabled = true;
        }
        hiddenRenderers.Clear();

        if (playerInput != null && playerInputWasActive)
            playerInput.ActivateInput();
        playerInput = null;
    }

    private void OnDisable()
    {
        if (isActive)
            Deactivate();
    }

    private void UpdateFreeMovement(Keyboard keyboard, Mouse mouse)
    {
        float deltaTime = Time.unscaledDeltaTime;

        if (mouse != null)
        {
            bool looking = mouse.rightButton.isPressed;
            Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !looking;

            if (looking)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -89f, 89f);
            }
        }

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        if (keyboard == null)
            return;

        Vector3 move = Vector3.zero;
        if (keyboard.wKey.isPressed) move += transform.forward;
        if (keyboard.sKey.isPressed) move -= transform.forward;
        if (keyboard.dKey.isPressed) move += transform.right;
        if (keyboard.aKey.isPressed) move -= transform.right;
        if (keyboard.eKey.isPressed) move += Vector3.up;
        if (keyboard.qKey.isPressed) move -= Vector3.up;

        if (move.sqrMagnitude > 1f)
            move.Normalize();

        float speed = moveSpeed;
        if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
            speed *= fastMultiplier;

        transform.position += move * speed * deltaTime;
    }

    private void PauseBehaviour(Behaviour behaviour)
    {
        if (behaviour == null || !behaviour.enabled)
            return;

        behaviour.enabled = false;
        pausedBehaviours.Add(behaviour);
    }

    private bool OtherCameraEnabled()
    {
        foreach (Camera other in Camera.allCameras)
        {
            if (other != cam)
                return true;
        }
        return false;
    }

    private Transform FindPlayer()
    {
        if (player != null)
            return player;

        PlayerController controller = FindFirstObjectByType<PlayerController>();
        if (controller != null)
            return controller.transform;

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
            return tagged.transform;

        GameObject named = GameObject.Find("Player");
        return named != null ? named.transform : null;
    }
}
