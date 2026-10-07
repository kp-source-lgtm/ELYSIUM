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

    [Header("References")]
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private Animator animator;

    private PlayerInput playerInput;
    private InputAction attackAction;
    private PlayerController playerController;
    private Coroutine attackRoutine;

    private float nextAttackTime;
    private bool isAttacking;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        playerController = GetComponent<PlayerController>();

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

        if (attackAction.WasPressedThisFrame())
            TryAttack();
    }

    private void TryAttack()
    {
        if (isAttacking || Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + attackCooldown;
        attackRoutine = StartCoroutine(AttackSequence());
    }

    private IEnumerator AttackSequence()
    {
        isAttacking = true;

        animator.SetTrigger("Attack");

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
                enemyHealth.TakeDamage(attackDamage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
}