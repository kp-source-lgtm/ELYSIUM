using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class Supercharge : MonoBehaviour
{
    [Header("Charge")]
    [SerializeField] private float chargeDuration = 4f;

    [Header("Cannon")]
    [SerializeField] private GameObject laserPrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private float muzzleForwardOffset = 1.15f;
    [SerializeField] private float muzzleHeight = 0.2f;

    private PlayerInput playerInput;
    private InputAction superchargeAction;
    private Health ownerHealth;
    private PlayerController playerController;
    private float currentCharge;

    public float CurrentCharge => currentCharge;
    public float ChargeDuration => chargeDuration;
    public bool IsFullyCharged => currentCharge >= chargeDuration;
    public float NormalizedCharge =>
        chargeDuration > 0f
            ? Mathf.Clamp01(currentCharge / chargeDuration)
            : 0f;

    public event Action<float, float> ChargeChanged;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        if (playerInput != null && playerInput.actions != null)
            superchargeAction = playerInput.actions.FindAction("Supercharge");

        ownerHealth = GetComponent<Health>();
        playerController = GetComponent<PlayerController>();

        if (muzzle == null)
            CreateMuzzle();

        if (GetComponent<SuperchargeBar>() == null)
            gameObject.AddComponent<SuperchargeBar>();

        currentCharge = 0f;
        NotifyChargeChanged();
    }

    private void Update()
    {
        if (!IsFullyCharged)
        {
            currentCharge = Mathf.Min(currentCharge + Time.deltaTime, chargeDuration);
            NotifyChargeChanged();
        }

        if (playerController != null && playerController.IsStunned)
            return;

        if (WasSuperPressed())
            TryFire();
    }

    private bool WasSuperPressed()
    {
        if (superchargeAction != null)
            return superchargeAction.WasPressedThisFrame();

        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.leftShiftKey.wasPressedThisFrame;
    }

    private void TryFire()
    {
        if (!IsFullyCharged)
            return;

        FireLaser();
        currentCharge = 0f;
        NotifyChargeChanged();
    }

    private void FireLaser()
    {
        Vector3 fireDirection = transform.forward;
        fireDirection.y = 0f;

        if (fireDirection.sqrMagnitude < 0.01f)
            fireDirection = Vector3.forward;
        else
            fireDirection.Normalize();

        Vector3 origin = muzzle != null
            ? muzzle.position
            : transform.position
                + Vector3.up * muzzleHeight
                + fireDirection * muzzleForwardOffset;

        GameObject laserObject = laserPrefab != null
            ? Instantiate(laserPrefab)
            : new GameObject("SuperLaser");

        SuperLaser laser = laserObject.GetComponent<SuperLaser>();
        if (laser == null)
            laser = laserObject.AddComponent<SuperLaser>();

        laser.Initialize(origin, fireDirection, ownerHealth);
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
        ChargeChanged?.Invoke(currentCharge, chargeDuration);
    }
}
