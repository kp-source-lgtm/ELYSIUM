using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public abstract class EnemyBase : MonoBehaviour
{
    protected enum EnemyState
    {
        Chasing,
        Charging,
        Cooldown,
        Inactive
    }

    [Header("Target")]
    [SerializeField] protected Transform player;

    [Header("Vision")]
    [SerializeField] protected float attackRange = 12f;
    [Tooltip("Layers that can block attacks. Include walls and other solid obstacles.")]
    [SerializeField] protected LayerMask lineOfSightLayers = Physics.DefaultRaycastLayers;

    [Header("Attack Timing")]
    [SerializeField] protected float chargeDuration = 0.9f;
    [FormerlySerializedAs("shotCooldown")]
    [SerializeField] protected float attackCooldown = 1.25f;

    [Header("Movement")]
    [SerializeField] protected float repathInterval = 0.15f;
    [SerializeField] protected float rotationSpeed = 12f;

    [Header("Attack Glare")]
    [SerializeField] protected EnemyAttackGlare attackGlare;
    protected const float GlareDuration = 0.5f;

    [Header("Active Area")]
    [SerializeField] private int activeArea = 1;
    [SerializeField] private int activeWave = 1;
    [SerializeField] private float activeAfterSeconds = 2;
    [SerializeField] private Renderer bodyRenderer;
    private const float MinimumSpawnStun = 1f;
    private bool isStartingActive = false;
    private PlayerKillTracker playerKillTracker;
    //private Renderer bodyRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Renderer[] hackRenderers;
    private Vector3 origPosition;

    protected NavMeshAgent agent;
    protected EnemyState currentState = EnemyState.Inactive;
    protected float stateTimer;

    private float nextRepathTime;

    protected bool CanNavigate => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
    protected virtual bool IsReady => player != null;
    protected virtual Vector3 LineOfSightOrigin => transform.position;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (bodyRenderer == null)
            bodyRenderer = FindBodyRenderer();
        propertyBlock = new MaterialPropertyBlock();
        hackRenderers = EnemyHackVisuals.Collect(transform);
    }

    protected virtual void Start()
    {
        if (player == null)
        {
            PlayerController foundPlayer = FindFirstObjectByType<PlayerController>();
            if (foundPlayer != null)
                player = foundPlayer.transform;
        }

        if (player != null)
            playerKillTracker = player.GetComponentInParent<PlayerKillTracker>();

        origPosition = transform.position;

        if (agent != null)
            agent.enabled = false;

        transform.position = new Vector3(100.0f, -100.0f, 100.0f);
    }

    protected virtual void Update()
    {
        if (!IsReady)
        {
            HideAttackGlare();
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
                UpdateCharging(hasLineOfSight, distanceToPlayer);
                break;

            case EnemyState.Cooldown:
                UpdateCooldown(hasLineOfSight, distanceToPlayer);
                break;
            case EnemyState.Inactive:
                if (!isStartingActive && IsActiveAreaReached())
                    StartCoroutine(WaitRoutine());
                break;
        }
    }

    private bool ignoreAreaProgress;
    private bool skipSpawnStun;

    public void WakeUp()
    {
        ignoreAreaProgress = true;
        skipSpawnStun = true;
        enabled = true;
    }

    // Lets an enemy spawned mid-encounter wake up regardless of the kill tracker's area and wave.
    public void IgnoreAreaProgress()
    {
        ignoreAreaProgress = true;
    }

    private bool IsActiveAreaReached()
    {
        if (ignoreAreaProgress || playerKillTracker == null)
            return true;

        return playerKillTracker.getCurrArea() >= activeArea && playerKillTracker.getCurrWave() >= activeWave;
    }

    private IEnumerator WaitRoutine()
    {
        isStartingActive = true;
        transform.position = origPosition;

        if (agent != null)
            agent.enabled = true;

        FacePlayerImmediately();
        OnSpawned();

        if (skipSpawnStun)
        {
            isStartingActive = false;
            BeginChasing();
            yield break;
        }

        SetShaderValue("_HackAmount", 1f);
        yield return new WaitForSeconds(Mathf.Max(activeAfterSeconds, MinimumSpawnStun));
        SetShaderValue("_HackAmount", 0f);
        isStartingActive = false;
        BeginChasing();
    }

    private Renderer FindBodyRenderer()
    {
        foreach (Renderer candidate in GetComponentsInChildren<Renderer>())
        {
            if (candidate.enabled && candidate.sharedMaterial != null && candidate.sharedMaterial.HasProperty("_HackAmount"))
                return candidate;
        }

        return GetComponentInChildren<Renderer>();
    }

    // stole this from HackableEnemy, thanks aadi
    private void SetShaderValue(string propertyName, float value)
    {
        EnemyHackVisuals.Set(hackRenderers, propertyBlock, propertyName, value);
    }

    protected virtual void OnSpawned()
    {
    }

    protected abstract void PerformAttack();

    protected virtual bool CanAttack(bool hasLineOfSight, float distanceToPlayer)
    {
        return hasLineOfSight && distanceToPlayer <= attackRange;
    }

    protected virtual float GetChaseStoppingDistance(bool hasLineOfSight)
    {
        return hasLineOfSight ? attackRange * 0.8f : 1f;
    }

    private void UpdateChasing(bool hasLineOfSight, float distanceToPlayer)
    {
        if (CanAttack(hasLineOfSight, distanceToPlayer))
        {
            BeginCharging();
            return;
        }

        if (!CanNavigate)
            return;

        agent.isStopped = false;
        agent.stoppingDistance = GetChaseStoppingDistance(hasLineOfSight);

        if (Time.time >= nextRepathTime)
        {
            agent.SetDestination(player.position);
            nextRepathTime = Time.time + repathInterval;
        }
    }

    protected virtual void BeginCharging()
    {
        currentState = EnemyState.Charging;
        stateTimer = 0f;

        StopMoving(true);
        FacePlayerImmediately();
        UpdateAttackGlare();
    }

    private void UpdateCharging(bool hasLineOfSight, float distanceToPlayer)
    {
        if (!CanAttack(hasLineOfSight, distanceToPlayer))
        {
            BeginChasing();
            return;
        }

        StopMoving(false);
        FacePlayerSmoothly();
        stateTimer += Time.deltaTime;

        if (stateTimer >= chargeDuration)
        {
            HideAttackGlare();
            PerformAttack();
            currentState = EnemyState.Cooldown;
            stateTimer = 0f;
            return;
        }

        UpdateAttackGlare();
    }

    private void UpdateCooldown(bool hasLineOfSight, float distanceToPlayer)
    {
        if (!CanAttack(hasLineOfSight, distanceToPlayer))
        {
            BeginChasing();
            return;
        }

        StopMoving(false);
        FacePlayerSmoothly();
        stateTimer += Time.deltaTime;

        if (stateTimer >= attackCooldown)
            BeginCharging();
    }

    protected virtual void BeginChasing()
    {
        HideAttackGlare();
        currentState = EnemyState.Chasing;
        stateTimer = 0f;
        nextRepathTime = 0f;

        if (CanNavigate)
            agent.isStopped = false;
    }

    protected void StopMoving(bool resetPath)
    {
        if (!CanNavigate)
            return;

        agent.isStopped = true;

        if (resetPath)
            agent.ResetPath();
    }

    protected bool HasLineOfSight()
    {
        if (player == null)
            return false;

        Vector3 origin = LineOfSightOrigin;
        Vector3 direction = player.position - origin;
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

            PlayerController hitPlayer = hit.collider.GetComponentInParent<PlayerController>();
            PlayerController targetPlayer = player.GetComponentInParent<PlayerController>();
            if (hitPlayer != null && hitPlayer == targetPlayer)
                continue;

            return false;
        }

        return true;
    }

    protected void FacePlayerImmediately()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    protected void FacePlayerSmoothly()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        float smoothing = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, smoothing);
    }

    protected void UpdateAttackGlare()
    {
        if (attackGlare == null)
            return;

        float remainingTime = chargeDuration - stateTimer;

        if (remainingTime > 0f && remainingTime <= GlareDuration)
            attackGlare.SetProgress(1f - remainingTime / GlareDuration);
        else
            attackGlare.Hide();
    }

    protected void HideAttackGlare()
    {
        if (attackGlare != null)
            attackGlare.Hide();
    }

    // Super enemies: a stage's elite. Faster wind-up and recovery here; each enemy type adds its own trick.
    public bool IsSuper { get; private set; }

    public virtual void MakeSuper()
    {
        if (IsSuper)
            return;

        IsSuper = true;
        chargeDuration *= 0.75f;
        attackCooldown *= 0.6f;
    }

    protected virtual void OnDisable()
    {
        HideAttackGlare();
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(LineOfSightOrigin, attackRange);

        if (player != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(LineOfSightOrigin, player.position);
        }
    }
}
