using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float walkSpeed = 3.5f;
    [SerializeField] private float rotationSpeed = 18f;
    [SerializeField] private float gravity = -20f;

    [Header("Dash")]
    [SerializeField] private float dashDistance = 5f;
    [SerializeField] private float dashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 0.65f;
    [SerializeField] private float dodgeBufferTime = 0.15f;
    [SerializeField] private float dashGraceTime = 0.1f;

    [Header("Sound")]
    [SerializeField] private AudioClip dashSound;
    [SerializeField] private float dashSoundVolume = 1f;

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Animator animator;

    private CharacterController characterController;
    private PlayerInput playerInput;
    private AudioSource audioSource;

    private InputAction moveAction;
    private InputAction aimAction;
    private InputAction dodgeAction;
    private InputAction sprintAction;

    private Vector3 movementDirection;
    private Vector3 lastMovementDirection = Vector3.forward;
    private Vector3 dashDirection;

    private float verticalVelocity;
    private float dashTimeRemaining;
    private float nextDashTime;
    private float dodgeBufferedUntil = float.NegativeInfinity;
    private float dashGraceEndTime;

    private bool isDashing;
    private float stunEndTime;
    private float movementLockEndTime;
    private float aimEndTime;
    private float facingLockEndTime;

    public bool InCombat { get; set; } = true;
    public bool DodgeUnlocked { get; set; } = true;
    // When false the player is rooted: no walking, dodging or attack lunges.
    public bool MovementUnlocked { get; set; } = true;
    // Outside combat the player walks unless sprint is held.
    public bool IsRunning => InCombat || (sprintAction != null && sprintAction.IsPressed());
    public bool IsDashing => isDashing;
    public bool IsDodgeInvulnerable => isDashing || Time.time < dashGraceEndTime;
    public bool IsStunned => Time.time < stunEndTime;
    public bool IsMovementLocked => Time.time < movementLockEndTime;

    public event Action Stunned;
    public event Action Dashed;

    private LayerMask DashExcludedLayers;
    private int enemyLayerMask;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerInput = GetComponent<PlayerInput>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        moveAction = playerInput.actions.FindAction("Move",throwIfNotFound: true);

        aimAction = playerInput.actions.FindAction("Aim",throwIfNotFound: true);

        dodgeAction = playerInput.actions.FindAction("Dodge",throwIfNotFound: true);

        sprintAction = playerInput.actions.FindAction("Sprint");

        if (mainCamera == null)
            mainCamera = Camera.main;

        enemyLayerMask = LayerMask.GetMask("Enemy");
    }

    private void Update()
    {
        if (IsStunned)
        {
            movementDirection = Vector3.zero;
            UpdateNormalMovement();
            return;
        }

        ReadMovementInput();

        if (dodgeAction.WasPressedThisFrame())
            dodgeBufferedUntil = Time.time + dodgeBufferTime;

        if (InCombat && DodgeUnlocked && MovementUnlocked && Time.time <= dodgeBufferedUntil && TryStartDash())
            dodgeBufferedUntil = float.NegativeInfinity;

        if (isDashing)
        {
            UpdateDash();
        }
        else if (IsLunging)
        {
            UpdateLunge();
        }
        else
        {
            if (IsMovementLocked)
                movementDirection = Vector3.zero;

            UpdateNormalMovement();
        }
        if (Time.time < facingLockEndTime)
            return;

        if (Time.time < aimEndTime && TryGetAimDirection(out Vector3 aimDirection))
            RotateTowards(aimDirection);
        else
            RotateTowards(lastMovementDirection);
    }

    private void ReadMovementInput()
    {
        Vector2 input = MovementUnlocked ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        movementDirection = new Vector3(input.x, 0f,input. y);

        movementDirection = Vector3.ClampMagnitude(movementDirection, 1f);

        if (movementDirection.sqrMagnitude > 0.01f)
            lastMovementDirection = movementDirection.normalized;
    }

    private void UpdateNormalMovement()
    {
        UpdateGravity();

        Vector3 velocity = movementDirection * (IsRunning ? moveSpeed : walkSpeed) + Vector3.up * verticalVelocity;

        characterController.Move(velocity * Time.deltaTime);
    }

    private bool TryStartDash()
    {
        if (isDashing || Time.time < nextDashTime)
            return false;

        CancelLunge();

        if (movementDirection.sqrMagnitude > 0.01f)
        {
            dashDirection = movementDirection.normalized;
        }
        else
        {
            dashDirection = transform.forward;
            dashDirection.y = 0f;
            dashDirection.Normalize();
        }

        DashExcludedLayers = characterController.excludeLayers;
        characterController.excludeLayers = DashExcludedLayers.value | enemyLayerMask;
        isDashing = true;
        animator.SetTrigger("Dash");

        if (dashSound != null)
            audioSource.PlayOneShot(dashSound, dashSoundVolume);
        dashTimeRemaining = dashDuration;
        nextDashTime = Time.time + dashCooldown;

        verticalVelocity = -2f;

        Dashed?.Invoke();
        return true;
    }

    private void CancelLunge()
    {
        lungeTimeRemaining = 0f;

        if (movementLockEndTime <= lungeStunEndTime)
            movementLockEndTime = Mathf.Min(movementLockEndTime, Time.time);

        lungeStunEndTime = Mathf.Min(lungeStunEndTime, Time.time);
    }

    private void UpdateDash()
    {
        UpdateGravity();

        float safeDuration = Mathf.Max(dashDuration, 0.01f);
        float dashSpeed = dashDistance / safeDuration;

        Vector3 velocity = dashDirection * dashSpeed + Vector3.up * verticalVelocity;

        characterController.Move(velocity * Time.deltaTime);

        dashTimeRemaining -= Time.deltaTime;

        if (dashTimeRemaining <= 0f)
        {
            FinishDash();
            dashGraceEndTime = Time.time + dashGraceTime;
        }
    }

    public void Stun(float duration)
    {
        if (duration <= 0f)
            return;

        stunEndTime = Mathf.Max(stunEndTime, Time.time + duration);
        movementDirection = Vector3.zero;
        lungeTimeRemaining = 0f;
        FinishDash();
        Stunned?.Invoke();
    }

    public void FaceAim(float duration)
    {
        aimEndTime = Mathf.Max(aimEndTime, Time.time + duration);

        if (TryGetAimDirection(out Vector3 aimDirection))
            transform.rotation = Quaternion.LookRotation(aimDirection);
    }

    public void LockFacingToAim(float duration)
    {
        if (TryGetAimDirection(out Vector3 aimDirection))
        {
            transform.rotation = Quaternion.LookRotation(aimDirection);
            lastMovementDirection = aimDirection;
        }

        facingLockEndTime = Mathf.Max(facingLockEndTime, Time.time + duration);
    }

    public void HoldStill(float duration)
    {
        Vector3 facing = transform.forward;
        facing.y = 0f;

        if (facing.sqrMagnitude > 0.01f)
            lastMovementDirection = facing.normalized;

        movementDirection = Vector3.zero;
        stunEndTime = Mathf.Max(stunEndTime, Time.time + duration);
    }

    public void LockMovement(float duration)
    {
        if (duration <= 0f)
            return;

        movementLockEndTime = Mathf.Max(movementLockEndTime, Time.time + duration);
    }

    private Vector3 lungeVelocity;
    private float lungeTimeRemaining;
    private float lungeStunEndTime;

    public bool IsLunging => lungeTimeRemaining > 0f;
    public bool IsLungeStunned => Time.time < lungeStunEndTime;

    public void StartLunge(Vector3 direction, float distance, float duration, float stunDuration)
    {
        direction.y = 0f;

        if (isDashing || !MovementUnlocked || direction.sqrMagnitude < 0.01f || duration <= 0f)
            return;

        lungeVelocity = direction.normalized * (distance / duration);
        lungeTimeRemaining = duration;

        lungeStunEndTime = Mathf.Max(lungeStunEndTime, Time.time + stunDuration);
        LockMovement(stunDuration);
    }

    private void UpdateLunge()
    {
        UpdateGravity();

        Vector3 velocity = lungeVelocity + Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);

        lungeTimeRemaining -= Time.deltaTime;
    }

    private void FinishDash()
    {
        if (!isDashing)
            return;

        characterController.excludeLayers = DashExcludedLayers;
        isDashing = false;
        dashTimeRemaining = 0f;
    }
    
    private void OnDisable()
    {
        FinishDash();
    }

    private void UpdateGravity()
    {
        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    private bool TryGetAimDirection(out Vector3 direction)
    {
        direction = Vector3.zero;

        if (mainCamera == null)
            return false;

        Ray pointerRay = mainCamera.ScreenPointToRay(aimAction.ReadValue<Vector2>());
        Plane groundPlane = new Plane(Vector3.up, transform.position);

        if (!groundPlane.Raycast(pointerRay, out float distance))
            return false;

        direction = pointerRay.GetPoint(distance) - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return false;

        direction.Normalize();
        return true;
    }

    private void RotateTowards(Vector3 direction)
    {
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        float smoothing = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);

        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, smoothing);
    }
}
