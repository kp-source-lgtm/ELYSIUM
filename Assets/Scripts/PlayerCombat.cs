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
    [SerializeField] private float attackCooldown = 0.45f;
    [SerializeField] private float attackFacingDuration = 0.6f;

    [Header("Melee Hitbox")]
    [SerializeField] private float meleeHitboxWidth = 2.4f;
    [SerializeField] private float meleeHitboxHeight = 2f;
    [SerializeField] private float meleeHitboxReach = 1.6f;
    [SerializeField] private float meleeHitboxBack = 0.4f;
    [SerializeField] private float meleeHitboxStart = 0f;

    [Header("Sword Swing")]
    [SerializeField] private float swingStartAngle = -65f;
    [SerializeField] private float swingEndAngle = 65f;

    [Header("Dash Attack")]
    [SerializeField] private int dashAttackDamage = 30;
    [SerializeField] private Vector3 dashHitboxSize = new Vector3(2f, 1.5f, 2f);
    [SerializeField] private Vector3 dashHitboxOffset = Vector3.zero;
    [SerializeField] private float dashAttackWindow = 1f;

    [Header("Attack Lunge")]
    [SerializeField] private bool lungeOnAttack = true;
    [SerializeField] private float lungeDistance = 2.5f;
    [SerializeField] private float lungeDuration = 0.12f;
    [SerializeField] private float lungeStunDuration = 0.5f;

    [Header("Kill Force")]
    [SerializeField] private float meleeKillForce = 8f;
    [SerializeField] private float dashKillForce = 45f;

    [Header("Effects")]
    [SerializeField] private GameObject slashEffect;
    [SerializeField] private float slashEffectDelay = 0.08f;
    [SerializeField] private Vector3 slashEffectOffset = new Vector3(0f, 0.1f, 0.6f);
    [SerializeField] private Vector3 slashEffectRotation = Vector3.zero;
    [SerializeField] private float slashEffectScale = 0.5f;
    [SerializeField] private GameObject hitEffect;
    [SerializeField] private float hitEffectScale = 0.6f;
    [SerializeField] private float effectLifetime = 1f;
    [SerializeField] private GameObject sparkEffect;
    [SerializeField] private float sparkEffectScale = 0.6f;
    [SerializeField] private float sparkConeAngle = 30f;
    [SerializeField] private float sparkUpwardTilt = 0.25f;
    [SerializeField] private float sparkLifetime = 1.5f;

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
    private readonly HashSet<Health> swingHitEnemies = new HashSet<Health>();
    private Vector3 swingOrigin;
    private Vector3 swingForward = Vector3.forward;
    private float lastAttackPressTime = float.NegativeInfinity;
    private bool isDashAttacking;

    public bool AttackUnlocked { get; set; } = true;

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

        if (AttackUnlocked && attackAction.WasPressedThisFrame())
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

        if (lungeOnAttack && playerController != null && playerController.IsLungeStunned)
            return;

        nextAttackTime = Time.time + attackCooldown;

        float stun = Mathf.Max(lungeStunDuration, attackDuration, lungeDuration);

        if (playerController != null)
            playerController.LockFacingToAim(Mathf.Max(lungeOnAttack ? stun : attackDuration, attackFacingDuration));

        BeginSwingHitbox();

        if (lungeOnAttack && playerController != null)
            playerController.StartLunge(transform.forward, lungeDistance, lungeDuration, stun);

        attackRoutine = StartCoroutine(AttackSequence());
    }

    private IEnumerator AttackSequence()
    {
        isAttacking = true;

        if (playerController == null || !playerController.IsDashing)
            animator.SetTrigger("Attack");

        if (attackSound != null)
            audioSource.PlayOneShot(attackSound, attackSoundVolume);

        float elapsed = 0f;
        bool slashSpawned = false;

        while (elapsed < attackDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / attackDuration);
            float angle = Mathf.Lerp(swingStartAngle, swingEndAngle, progress
            );

            weaponPivot.localRotation = Quaternion.Euler(0f, angle, 0f);

            if (!slashSpawned && elapsed >= slashEffectDelay)
            {
                slashSpawned = true;

                if (playerController == null || !playerController.IsDashing)
                    SpawnSlashEffect();
            }

            if (elapsed >= meleeHitboxStart)
                ApplyAttackDamage();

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

            if (dashHitEnemies.Add(enemyHealth) &&
                DealDamage(enemyHealth, dashAttackDamage, transform.forward * dashKillForce, hitCollider.bounds.ClosestPoint(center)))
                PlayMeleeImpact(enemyHealth, SparkPoint(hitCollider), MeleeDirection(enemyHealth.transform));
        }
    }

    private void ApplyAttackDamage()
    {
        if (playerController != null && playerController.IsStunned)
            return;

        Physics.SyncTransforms();

        GetSwingHitbox(out Vector3 center, out Vector3 halfExtents, out Quaternion rotation);

        DamageSwingColliders(Physics.OverlapBox(center, halfExtents, rotation, enemyLayers, QueryTriggerInteraction.Collide), center);

        if (attackPoint != null)
            DamageSwingColliders(Physics.OverlapSphere(attackPoint.position, attackRadius, enemyLayers, QueryTriggerInteraction.Collide), attackPoint.position);
    }

    private void DamageSwingColliders(Collider[] hitColliders, Vector3 origin)
    {
        foreach (Collider hitCollider in hitColliders)
        {
            Health enemyHealth = hitCollider.GetComponentInParent<Health>();

            if (enemyHealth == null)
                continue;

            if (!swingHitEnemies.Add(enemyHealth))
                continue;

            Vector3 direction = MeleeDirection(enemyHealth.transform);
            Vector3 hitPoint = hitCollider.bounds.ClosestPoint(origin);

            if (DealDamage(enemyHealth, attackDamage, direction * meleeKillForce, hitPoint))
                PlayMeleeImpact(enemyHealth, SparkPoint(hitCollider), direction);
        }
    }

    private void BeginSwingHitbox()
    {
        swingHitEnemies.Clear();
        swingOrigin = transform.position;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        swingForward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
    }

    private void GetSwingHitbox(out Vector3 center, out Vector3 halfExtents, out Quaternion rotation)
    {
        float travelled = Mathf.Max(0f, Vector3.Dot(transform.position - swingOrigin, swingForward));
        float length = meleeHitboxBack + travelled + meleeHitboxReach;

        Vector3 lateral = transform.position - swingOrigin;
        lateral -= swingForward * Vector3.Dot(lateral, swingForward);
        lateral.y = 0f;

        Vector3 start = swingOrigin + lateral - swingForward * meleeHitboxBack;
        start.y = transform.position.y;

        center = start + swingForward * (length * 0.5f);
        halfExtents = new Vector3(meleeHitboxWidth, meleeHitboxHeight, length) * 0.5f;
        rotation = Quaternion.LookRotation(swingForward);
    }

    private Vector3 MeleeDirection(Transform enemy)
    {
        Vector3 direction = enemy.position - transform.position;
        direction.y = 0f;

        return direction.sqrMagnitude > 0.01f
            ? direction.normalized
            : transform.forward;
    }

    private bool DealDamage(Health enemyHealth, int damage, Vector3 knockback, Vector3 hitPoint)
    {
        if (enemyHealth.IsDead)
            return false;

        SpawnHitEffect(hitPoint);

        int dealt = Mathf.Min(damage, enemyHealth.CurrentHealth);
        enemyHealth.TakeDamage(damage, knockback);

        if (supercharge != null)
            supercharge.AddCharge(dealt);

        return true;
    }

    private void PlayMeleeImpact(Health enemyHealth, Vector3 hitPoint, Vector3 direction)
    {
        SpawnSparks(hitPoint, direction);

        if (!enemyHealth.IsDead && enemyHealth.TryGetComponent(out EnemyHitFeedback feedback))
            feedback.PlayMeleeShake(direction);
    }

    private Vector3 SparkPoint(Collider hitCollider)
    {
        Bounds bounds = hitCollider.bounds;
        Vector3 point = bounds.ClosestPoint(transform.position);
        point.y = bounds.center.y;
        return point;
    }

    private void SpawnSparks(Vector3 hitPoint, Vector3 direction)
    {
        if (sparkEffect == null)
            return;

        Vector3 aim = direction + Vector3.up * sparkUpwardTilt;
        GameObject sparks = Instantiate(sparkEffect, hitPoint, Quaternion.LookRotation(aim));
        sparks.transform.localScale = Vector3.one * sparkEffectScale;

        foreach (ParticleSystem system in sparks.GetComponentsInChildren<ParticleSystem>())
        {
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = false;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = sparkConeAngle;
            shape.radius = 0.05f;
            shape.rotation = Vector3.zero;

            system.Play(true);
        }

        Destroy(sparks, sparkLifetime);
    }

    private void SpawnSlashEffect()
    {
        if (slashEffect == null)
            return;

        GameObject effect = Instantiate(slashEffect, transform);
        effect.transform.localPosition = slashEffectOffset;
        effect.transform.localRotation = Quaternion.Euler(slashEffectRotation);
        effect.transform.localScale = Vector3.one * slashEffectScale;
        Destroy(effect, effectLifetime);
    }

    private void SpawnHitEffect(Vector3 hitPoint)
    {
        if (hitEffect == null)
            return;

        GameObject effect = Instantiate(hitEffect, hitPoint, Quaternion.identity);
        effect.transform.localScale = Vector3.one * hitEffectScale;
        Destroy(effect, effectLifetime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(dashHitboxOffset, dashHitboxSize);

        float previewTravel = lungeOnAttack ? lungeDistance : 0f;
        float previewLength = meleeHitboxBack + previewTravel + meleeHitboxReach;
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireCube(new Vector3(0f, 0f, previewLength * 0.5f - meleeHitboxBack), new Vector3(meleeHitboxWidth, meleeHitboxHeight, previewLength));
        Gizmos.matrix = Matrix4x4.identity;

        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
}
