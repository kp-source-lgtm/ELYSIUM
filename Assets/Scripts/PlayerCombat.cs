using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private int attackDamage = 25;
    [SerializeField] private float attackRadius = 1.15f;
    [SerializeField] private float attackDuration = 0.25f;
    [SerializeField] private float damageMoment = 0.12f;
    [SerializeField] private float attackCooldown = 0.45f;

    [Header("Sword Swing")]
    [SerializeField] private float swingStartAngle = -65f;
    [SerializeField] private float swingEndAngle = 65f;

    [Header("Dash Attack")]
    [SerializeField] private int dashAttackDamage = 30;
    [SerializeField] private Vector3 dashHitboxSize = new Vector3(2f, 1.5f, 2f);
    [SerializeField] private Vector3 dashHitboxOffset = Vector3.zero;
    [SerializeField] private float dashAttackWindow = 1f;

    [Header("Kill Force")]
    [SerializeField] private float meleeKillForce = 8f;
    [SerializeField] private float dashKillForce = 45f;

    [Header("Sound")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private float attackSoundVolume = 1f;

    [Header("References")]
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private Animator animator;

    private PlayerInput playerInput;
    private InputAction attackAction;
    private PlayerController playerController;
    private Supercharge supercharge;
    private Coroutine attackRoutine;
    private AudioSource audioSource;

    private float nextAttackTime;
    private bool isAttacking;

    private readonly HashSet<Health> dashHitEnemies = new HashSet<Health>();
    private float lastAttackPressTime = float.NegativeInfinity;
    private bool isDashAttacking;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        playerController = GetComponent<PlayerController>();
        supercharge = GetComponent<Supercharge>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        attackAction = playerInput.actions.FindAction("Attack", throwIfNotFound: true
        );
    }

    private void OnEnable()
    {
        if (playerController != null)
            playerController.Stunned += CancelAttack;
    }

    private void OnDisable()
    {
        if (playerController != null)
            playerController.Stunned -= CancelAttack;

        CancelAttack();
    }

    private void Update()
    {
        if (playerController != null && playerController.IsStunned)
            return;

        if (playerController != null && !playerController.InCombat)
            return;

        bool isDashing = playerController != null && playerController.IsDashing;

        if (attackAction.WasPressedThisFrame())
        {
            lastAttackPressTime = Time.time;
            TryAttack();
        }

        if (isDashing && Time.time - lastAttackPressTime <= dashAttackWindow)
            StartDashAttack();

        if (isDashAttacking)
        {
            if (isDashing)
                ApplyDashAttackDamage();
            else
                isDashAttacking = false;
        }
    }

    private void TryAttack()
    {
        if (isAttacking || Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;

        if (playerController != null)
            playerController.FaceAim(attackDuration);

        attackRoutine = StartCoroutine(AttackSequence());
    }

    private IEnumerator AttackSequence()
    {
        isAttacking = true;

        animator.SetTrigger("Attack");

        if (attackSound != null)
            audioSource.PlayOneShot(attackSound, attackSoundVolume);

        float elapsed = 0f;
        bool damageApplied = false;

        while (elapsed < attackDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / attackDuration);
            float angle = Mathf.Lerp(swingStartAngle, swingEndAngle, progress
            );

            weaponPivot.localRotation = Quaternion.Euler(0f, angle, 0f);

            if (!damageApplied && elapsed >= damageMoment)
            {
                ApplyAttackDamage();
                damageApplied = true;
            }

            yield return null;
        }

        weaponPivot.localRotation = Quaternion.identity;
        isAttacking = false;
        attackRoutine = null;
    }

    private void CancelAttack()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (weaponPivot != null)
            weaponPivot.localRotation = Quaternion.identity;

        isAttacking = false;
        isDashAttacking = false;
    }

    private void StartDashAttack()
    {
        if (isDashAttacking)
            return;

        isDashAttacking = true;
        lastAttackPressTime = float.NegativeInfinity;
        dashHitEnemies.Clear();
        ApplyDashAttackDamage();
    }

    private void ApplyDashAttackDamage()
    {
        Vector3 center = transform.position + transform.rotation * dashHitboxOffset;

        Physics.SyncTransforms();

        Collider[] hitColliders = Physics.OverlapBox(center, dashHitboxSize * 0.5f, transform.rotation, enemyLayers, QueryTriggerInteraction.Collide);

        foreach (Collider hitCollider in hitColliders)
        {
            Health enemyHealth = hitCollider.GetComponentInParent<Health>();

            if (enemyHealth == null)
                continue;

            if (dashHitEnemies.Add(enemyHealth))
                DealDamage(enemyHealth, dashAttackDamage, transform.forward * dashKillForce);
        }
    }

    private void ApplyAttackDamage()
    {
        if (playerController != null && playerController.IsStunned)
            return;

        Collider[] hitColliders = Physics.OverlapSphere(attackPoint.position, attackRadius, enemyLayers, QueryTriggerInteraction.Collide
        );


        HashSet<Health> damagedEnemies = new HashSet<Health>();

        foreach (Collider hitCollider in hitColliders)
        {
            Health enemyHealth = hitCollider.GetComponentInParent<Health>();

            if (enemyHealth == null)
                continue;

            if (damagedEnemies.Add(enemyHealth))
                DealDamage(enemyHealth, attackDamage, MeleeDirection(enemyHealth.transform) * meleeKillForce);
        }
    }

    private Vector3 MeleeDirection(Transform enemy)
    {
        Vector3 direction = enemy.position - transform.position;
        direction.y = 0f;

        return direction.sqrMagnitude > 0.01f
            ? direction.normalized
            : transform.forward;
    }

    private void DealDamage(Health enemyHealth, int damage, Vector3 knockback)
    {
        if (enemyHealth.IsDead)
            return;

        int dealt = Mathf.Min(damage, enemyHealth.CurrentHealth);
        enemyHealth.TakeDamage(damage, knockback);

        if (supercharge != null)
            supercharge.AddCharge(dealt);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(dashHitboxOffset, dashHitboxSize);
        Gizmos.matrix = Matrix4x4.identity;

        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
}
