using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerHack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;

    [Header("Hack Timing")]
    [SerializeField] private float selectionTimeScale = 0.2f;
    [SerializeField] private float hackCooldown = 3f;

    private PlayerInput playerInput;
    private InputAction hackAction;
    private PlayerController playerController;
    private Supercharge supercharge;

    private bool isSelecting;
    private HackableEnemy hoveredEnemy;
    private float baseFixedDeltaTime;
    private float cooldownEndTime;

    public bool HackUnlocked { get; set; } = true;
    public bool IsSelecting => isSelecting;
    public float CooldownRemaining => Mathf.Max(0f, cooldownEndTime - Time.time);

    public event System.Action EnemyHacked;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        playerController = GetComponent<PlayerController>();
        supercharge = GetComponent<Supercharge>();
        baseFixedDeltaTime = Time.fixedDeltaTime;

        // get the Hack action from PlayerControls
        hackAction = playerInput.actions.FindAction(
            "Hack",
            throwIfNotFound: true
        );

        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (playerController != null)
            playerController.Stunned += HandleStunned;
    }

    private void OnDisable()
    {
        if (playerController != null)
            playerController.Stunned -= HandleStunned;

        if (isSelecting)
            ExitSelectionMode();
    }

    private void HandleStunned()
    {
        if (isSelecting)
            ExitSelectionMode();
    }

    private void Update()
    {
        bool canHack = HackUnlocked
            && (playerController == null || (!playerController.IsStunned && playerController.InCombat))
            && (supercharge == null || !supercharge.IsFiring);

        if (!canHack)
        {
            if (isSelecting)
                ExitSelectionMode();

            return;
        }

        if (isSelecting)
            CheckHoveredEnemy();

        if (!hackAction.WasPressedThisFrame())
            return;

        // first Q enters selection mode
        if (!isSelecting)
        {
            if (CooldownRemaining > 0f)
                return;

            EnterSelectionMode();
            CheckHoveredEnemy();
            return;
        }

        // second Q hacks the hovered enemy, or cancels if nothing is hovered
        HackableEnemy target = hoveredEnemy;
        ExitSelectionMode();

        if (target != null)
        {
            target.Hack();
            cooldownEndTime = Time.time + hackCooldown;
            EnemyHacked?.Invoke();
        }
    }

    private void EnterSelectionMode()
    {
        isSelecting = true;

        if (Time.timeScale > 0f)
        {
            Time.timeScale = selectionTimeScale;
            Time.fixedDeltaTime = baseFixedDeltaTime * selectionTimeScale;
        }

        // show outline on every hackable enemy
        HackableEnemy[] enemies = FindObjectsByType<HackableEnemy>(FindObjectsSortMode.None);

        foreach (HackableEnemy enemy in enemies)
        {
            enemy.SetSelectable(true);
        }
    }

    private void CheckHoveredEnemy()
    {
        // remove hover effect from previous enemy
        if (hoveredEnemy != null)
            hoveredEnemy.SetHovered(false);

        hoveredEnemy = null;

        Vector2 mousePosition = Mouse.current.position.ReadValue();

        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            HackableEnemy enemy =
                hit.collider.GetComponentInParent<HackableEnemy>();

            if (enemy != null)
            {
                hoveredEnemy = enemy;
                hoveredEnemy.SetHovered(true);
            }
        }
    }

    private void ExitSelectionMode()
    {
        isSelecting = false;

        if (Mathf.Approximately(Time.timeScale, selectionTimeScale))
            Time.timeScale = 1f;

        Time.fixedDeltaTime = baseFixedDeltaTime;

        if (hoveredEnemy != null)
        {
            hoveredEnemy.SetHovered(false);
            hoveredEnemy = null;
        }

        // remove outlines from all enemies
        HackableEnemy[] enemies =
            FindObjectsByType<HackableEnemy>(
                FindObjectsSortMode.None
            );

        foreach (HackableEnemy enemy in enemies)
        {
            enemy.SetSelectable(false);
        }
    }
}