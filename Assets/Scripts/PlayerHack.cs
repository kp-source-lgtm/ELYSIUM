using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerHack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;

    private PlayerInput playerInput;
    private InputAction hackAction;
    private PlayerController playerController;

    private bool isSelecting;
    private HackableEnemy hoveredEnemy;

    public bool HackUnlocked { get; set; } = true;

    public event System.Action EnemyHacked;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        playerController = GetComponent<PlayerController>();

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
    }

    private void HandleStunned()
    {
        if (isSelecting)
            ExitSelectionMode();
    }

    private void Update()
    {
        if (playerController != null && playerController.IsStunned)
            return;

        if (playerController != null && !playerController.InCombat)
            return;

        if (!HackUnlocked)
            return;

        if (isSelecting)
            CheckHoveredEnemy();

        if (!hackAction.WasPressedThisFrame())
            return;

        // first Q enters selection mode
        if (!isSelecting)
        {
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
            EnemyHacked?.Invoke();
        }
    }

    private void EnterSelectionMode()
    {
        isSelecting = true;

        // show outline on every hackable enemy
        HackableEnemy[] enemies = FindObjectsByType<HackableEnemy>(FindObjectsSortMode.None);

        Debug.Log("Hackable enemies found: " + enemies.Length);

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