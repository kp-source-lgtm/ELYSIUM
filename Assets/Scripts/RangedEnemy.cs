using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class RangedEnemy : MonoBehaviour
{
    private enum EnemyState
    {
        Chasing,
        Charging,
        Cooldown
    }

    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Vision")]
    [SerializeField] private float attackRange = 12f;
    [Tooltip("Layers that can block shots. Include walls and other solid obstacles.")]
    [SerializeField] private LayerMask lineOfSightLayers = Physics.DefaultRaycastLayers;

    [Header("Shooting")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private float chargeDuration = 0.9f;
    [SerializeField] private float shotCooldown = 1.25f;

    [Header("Movement")]
    [SerializeField] private float repathInterval = 0.15f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Attack Glare")]
    [SerializeField] private EnemyAttackGlare attackGlare;
    private const float GlareDuration = 0.5f;       

    private NavMeshAgent agent;
    private EnemyState currentState = EnemyState.Chasing;

    private float stateTimer;
    private float nextRepathTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (player == null)
        {
            PlayerController foundPlayer =
                FindFirstObjectByType<PlayerController>();

            if (foundPlayer != null)
                player = foundPlayer.transform;
        }
    }

    private bool CanNavigate => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;

    private void Update()
    {
        if (player == null || muzzle == null || projectilePrefab == null)
        {
            if (attackGlare != null)
                attackGlare.Hide();
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        bool hasLineOfSight = HasLineOfSight();

        switch (currentState)
        {
            case EnemyState.Chasing:
                UpdateChasing(hasLineOfSight, distanceToPlayer);
                break;

            case EnemyState.Charging:
                UpdateCharging(hasLineOfSight, distanceToPlayer
                );
                break;

            case EnemyState.Cooldown:
                UpdateCooldown(hasLineOfSight,distanceToPlayer);
                break;
        }
    }

    private void UpdateChasing(
        bool hasLineOfSight,
        float distanceToPlayer)
    {
        bool canShoot =
            hasLineOfSight &&
            distanceToPlayer <= attackRange;

        if (canShoot)
        {
            BeginCharging();
            return;
        }

        if (!CanNavigate)
            return;

        agent.isStopped = false;

        agent.stoppingDistance =
            hasLineOfSight ? attackRange * 0.8f : 1f;

        if (Time.time >= nextRepathTime)
        {
            agent.SetDestination(player.position);
            nextRepathTime =
                Time.time + repathInterval;
        }
    }

    private void BeginCharging()
    {
        currentState = EnemyState.Charging;
        stateTimer = 0f;

        if (CanNavigate)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        FacePlayerImmediately();
        UpdateAttackGlare();
    }

    private void UpdateCharging(bool hasLineOfSight, float distanceToPlayer)
    {
        if (!hasLineOfSight || distanceToPlayer > attackRange)
        {
            BeginChasing();
            return;
        }

        if (CanNavigate)
            agent.isStopped = true;

        FacePlayerSmoothly();
        stateTimer += Time.deltaTime;

        if (stateTimer >= chargeDuration)
        {
            FireProjectile();
            currentState = EnemyState.Cooldown;
            stateTimer = 0f;
            return;
        }

        UpdateAttackGlare();
    }

    private void UpdateCooldown(
        bool hasLineOfSight,
        float distanceToPlayer)
    {
        if (!hasLineOfSight ||
            distanceToPlayer > attackRange)
        {
            BeginChasing();
            return;
        }

        if (CanNavigate)
            agent.isStopped = true;
        FacePlayerSmoothly();

        stateTimer += Time.deltaTime;

        if (stateTimer >= shotCooldown)
            BeginCharging();
    }

    private void BeginChasing()
    {
        if (attackGlare != null)
            attackGlare.Hide();
        currentState = EnemyState.Chasing;
        stateTimer = 0f;
        nextRepathTime = 0f;

        if (CanNavigate)
            agent.isStopped = false;
    }

    private bool HasLineOfSight()
    {
        if (muzzle == null || player == null)
            return false;

        Vector3 origin = muzzle.position;
        Vector3 targetPosition = player.position;

        Vector3 direction =
            targetPosition - origin;

        float distance = direction.magnitude;

        if (distance <= 0.01f)
            return true;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction.normalized,
            distance,
            lineOfSightLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider.transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;

            if (hitTransform == player || hitTransform.IsChildOf(player))
                continue;

            PlayerController hitPlayer =
                hit.collider.GetComponentInParent<PlayerController>();
            PlayerController targetPlayer =
                player.GetComponentInParent<PlayerController>();
            if (hitPlayer != null && hitPlayer == targetPlayer)
                continue;

            return false;
        }

        return true;
    }

    private void FireProjectile()
    {
        if (attackGlare != null)
            attackGlare.Hide();

        if (projectilePrefab == null || muzzle == null)
            return;

        Vector3 direction = player.position - muzzle.position;
        if (direction.sqrMagnitude < 0.0001f)
            direction = muzzle.forward;
        else
            direction.Normalize();

        GameObject projectileObject = Instantiate(
            projectilePrefab,
            muzzle.position,
            Quaternion.LookRotation(direction)
        );

        EnemyProjectile projectile =
            projectileObject.GetComponent<EnemyProjectile>();

        if (projectile != null)
        {
            projectile.Initialize(direction);
        }
        else
        {
            Debug.LogError(
                "The projectile prefab is missing EnemyProjectile.",
                projectileObject
            );
        }
    }

    private void FacePlayerImmediately()
    {
        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            transform.rotation =
                Quaternion.LookRotation(direction);
        }
    }

    private void FacePlayerSmoothly()
    {
        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.01f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        float smoothing =
            1f - Mathf.Exp(
                -rotationSpeed * Time.deltaTime
            );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            smoothing
        );
    }

    private void UpdateAttackGlare()
    {
        if (attackGlare == null)
            return;

        float remainingTime = chargeDuration - stateTimer;

        if (remainingTime > 0f && remainingTime <= GlareDuration)
            attackGlare.SetProgress(1f - remainingTime / GlareDuration);
        else
            attackGlare.Hide();
    }


    private void OnDisable()
    {
        if (attackGlare != null)
            attackGlare.Hide();
    }

    private void OnDrawGizmosSelected()
    {
        if (muzzle == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            muzzle.position,
            attackRange
        );

        if (player != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(
                muzzle.position,
                player.position
            );
        }
    }
}