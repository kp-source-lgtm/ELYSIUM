using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class Supercharge : MonoBehaviour
{
    [Header("Charge")]
    [SerializeField] private float damageToCharge = 400f;

    [Header("Cannon")]
    [Tooltip("On: fire the rolling core. Off: fire the original laser beam.")]
    [SerializeField] private bool useRollingCore = true;
    [SerializeField] private GameObject laserPrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private float muzzleForwardOffset = 1.15f;
    [SerializeField] private float muzzleHeight = 0.2f;

    [Header("Recoil")]
    [SerializeField] private Animator animator;
    [SerializeField] private float recoilDistance = 1.6f;
    [SerializeField] private float recoilDuration = 0.18f;
    [SerializeField] private float recoilRecovery = 0.6f;

    private PlayerInput playerInput;
    private InputAction superchargeAction;
    private Health ownerHealth;
    private PlayerController playerController;
    private PlayerHack hack;
    private PlayerParry parry;
    private float currentCharge;
    private float firingEndTime;

    private const string ModePrefKey = "SuperMode";

    public float CurrentCharge => currentCharge;
    public float MaximumCharge => damageToCharge;
    public bool IsFullyCharged => currentCharge >= damageToCharge;
    public bool IsFiring => Time.time < firingEndTime;
    public float NormalizedCharge =>
        damageToCharge > 0f
            ? Mathf.Clamp01(currentCharge / damageToCharge)
            : 0f;

    public bool SuperchargeUnlocked { get; set; } = true;

    public bool UsingBall => useRollingCore;
    public string ModeName => useRollingCore ? "BALL" : "CANNON";

    // Set by film mode: keeps the super topped up and usable outside of combat.
    public bool AlwaysAvailable { get; set; }

    public event Action<float, float> ChargeChanged;
    public event Action Fired;
    public event Action ModeChanged;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        if (playerInput != null && playerInput.actions != null)
            superchargeAction = playerInput.actions.FindAction("Supercharge");

        ownerHealth = GetComponent<Health>();
        playerController = GetComponent<PlayerController>();
        hack = GetComponent<PlayerHack>();
        parry = GetComponent<PlayerParry>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (muzzle == null)
            CreateMuzzle();

        if (PlayerPrefs.HasKey(ModePrefKey))
            useRollingCore = PlayerPrefs.GetInt(ModePrefKey) == 1;

        currentCharge = 0f;
        NotifyChargeChanged();
    }

    private void Update()
    {
        // Refill silently (no "charged" vignette) once the previous shot has finished.
        if (AlwaysAvailable && !IsFullyCharged && !IsFiring)
        {
            currentCharge = damageToCharge;
            NotifyChargeChanged();
        }

        if (WasSwapPressed())
            ToggleMode();

        if (playerController != null && playerController.IsStunned)
            return;

        if (playerController != null && !playerController.InCombat && !AlwaysAvailable)
            return;

        if ((SuperchargeUnlocked || AlwaysAvailable) && WasSuperPressed())
            TryFire();
    }

    public void AddCharge(float amount)
    {
        if (amount <= 0f || IsFullyCharged)
            return;

        currentCharge = Mathf.Min(currentCharge + amount, damageToCharge);
        NotifyChargeChanged();

        if (IsFullyCharged)
            FlashChargedVignette();
    }

    public void SetCharge(float value)
    {
        currentCharge = Mathf.Clamp(value, 0f, damageToCharge);
        NotifyChargeChanged();
    }

    private void FlashChargedVignette()
    {
        if (parry != null)
            parry.FlashParryVignette();
        else
            DamageFeedback.FlashVignette(Color.white, 0.5f, 0.3f);
    }

    private bool WasSuperPressed()
    {
        if (superchargeAction != null)
            return superchargeAction.WasPressedThisFrame();

        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.leftShiftKey.wasPressedThisFrame;
    }

    private bool WasSwapPressed()
    {
        if (!SuperchargeUnlocked && !AlwaysAvailable)
            return false;

        if (Time.timeScale <= 0f || PauseMenu.IsPaused || IsFiring)
            return false;

        if (playerInput != null && !playerInput.inputIsActive)
            return false;

        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.eKey.wasPressedThisFrame;
    }

    public void ToggleMode()
    {
        SetMode(!useRollingCore);
    }

    public void SetMode(bool useBall)
    {
        if (useRollingCore == useBall)
            return;

        useRollingCore = useBall;
        PlayerPrefs.SetInt(ModePrefKey, useBall ? 1 : 0);
        PlayerPrefs.Save();
        ModeChanged?.Invoke();
    }

    private void TryFire()
    {
        if (!IsFullyCharged || IsFiring)
            return;

        if (hack != null && hack.IsSelecting)
            return;

        FireLaser();
        currentCharge = 0f;
        NotifyChargeChanged();
        Fired?.Invoke();
    }

    public void GetAim(out Vector3 origin, out Vector3 direction)
    {
        direction = transform.forward;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            direction = Vector3.forward;
        else
            direction.Normalize();

        origin = muzzle != null
            ? muzzle.position
            : transform.position
                + Vector3.up * muzzleHeight
                + direction * muzzleForwardOffset;
    }

    private void FireLaser()
    {
        if (useRollingCore)
        {
            FireRollingCore();
            return;
        }

        GameObject laserObject = laserPrefab != null
            ? Instantiate(laserPrefab)
            : new GameObject("SuperLaser");

        SuperLaser laser = laserObject.GetComponent<SuperLaser>();
        if (laser == null)
            laser = laserObject.AddComponent<SuperLaser>();

        firingEndTime = Time.time + laser.TotalDuration;

        if (playerController != null)
        {
            playerController.LockMovement(laser.TotalDuration);
            playerController.FaceAim(laser.TotalDuration);
        }

        if (animator != null)
        {
            animator.ResetTrigger("CannonFire");
            animator.SetTrigger("CannonCharge");
        }

        laser.Initialize(this, ownerHealth);
    }

    private void FireRollingCore()
    {
        // borrow the laser prefab's sound and burn effect so the two supers stay consistent
        SuperLaser laserAsset = laserPrefab != null ? laserPrefab.GetComponent<SuperLaser>() : null;

        GameObject orbObject = new GameObject("RollingCore");
        SuperOrb orb = orbObject.AddComponent<SuperOrb>();

        firingEndTime = Time.time + orb.LockDuration;

        if (playerController != null)
        {
            playerController.LockMovement(orb.LockDuration);
            playerController.FaceAim(orb.LockDuration);
        }

        if (animator != null)
        {
            animator.ResetTrigger("CannonFire");
            animator.SetTrigger("CannonCharge");
        }

        orb.Initialize(
            this,
            ownerHealth,
            laserAsset != null ? laserAsset.LaserSound : null,
            laserAsset != null ? laserAsset.LaserSoundBlastTime : 0f,
            laserAsset != null ? laserAsset.LaserSoundVolume : 0.6f,
            laserAsset != null ? laserAsset.BurnEffectPrefab : null
        );
    }

    public void OnLaserFired(Vector3 direction)
    {
        if (animator != null)
            animator.SetTrigger("CannonFire");

        if (playerController != null)
            playerController.StartLunge(-direction, recoilDistance, recoilDuration, recoilRecovery);
    }

    private void CreateMuzzle()
    {
        GameObject muzzleObject = new GameObject("CannonMuzzle");
        muzzleObject.transform.SetParent(transform, false);
        muzzleObject.transform.localPosition = new Vector3(
            0f,
            muzzleHeight,
            muzzleForwardOffset
        );
        muzzle = muzzleObject.transform;
    }

    private void NotifyChargeChanged()
    {
        ChargeChanged?.Invoke(currentCharge, damageToCharge);
    }
}
