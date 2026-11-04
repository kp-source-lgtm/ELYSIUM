using UnityEngine;

public class MeleeEnemy : EnemyBase
{
    [Header("Lunge")]
    [SerializeField] private int damage = 35;
    [SerializeField] private float lungeDistance = 2.5f;
    [SerializeField] private float lungeDuration = 0.18f;
    [SerializeField] private float hitRadius = 0.6f;
    [SerializeField] private LayerMask hitLayers;
    [SerializeField] private LayerMask blockerLayers;
    [SerializeField] private float chargeLeash = 1.5f;

    [Header("Sound")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private float attackSoundVolume = 1f;

    [Header("Animation")]
    [SerializeField] private MeleeEnemyAnimation meleeAnimation;

    private const float BlockerSkin = 0.05f;

    private Health ownHealth;
    private bool isLunging;
    private bool isRecovering;
    private bool hasHit;
    private float lungeTimer;
    private float recoveryTimer;
    private Vector3 lungeDirection;

    // Super melee: a heavier hit and a second lunge straight after the first.
    private const float SuperDamageMultiplier = 1.4f;
    private const float SuperFollowUpDelay = 0.3f;
    private bool followUpPending;
    private bool isFollowUp;

    public override void MakeSuper()
    {
        if (IsSuper)
            return;

        base.MakeSuper();
        damage = Mathf.RoundToInt(damage * SuperDamageMultiplier);
    }

    protected override void Awake()
    {
        base.Awake();

        ownHealth = GetComponent<Health>();

        if (meleeAnimation == null)
            meleeAnimation = GetComponent<MeleeEnemyAnimation>();
    }

    protected override void Start()
    {
        base.Start();
        IgnorePlayerCollisions();
    }

    protected override void OnSpawned()
    {
        if (meleeAnimation != null)
            meleeAnimation.PlaySpawn();
    }

    private void IgnorePlayerCollisions()
    {
        if (player == null)
            return;

        Collider[] ownColliders = GetComponentsInChildren<Collider>();
        Collider[] playerColliders = player.GetComponentsInChildren<Collider>();

        foreach (Collider ownCollider in ownColliders)
        {
            foreach (Collider playerCollider in playerColliders)
                Physics.IgnoreCollision(ownCollider, playerCollider, true);
        }
    }

    protected override void Update()
    {
        if (ownHealth != null && ownHealth.IsDead)
        {
            isLunging = false;
            HideAttackGlare();
            return;
        }

        if (isLunging)
        {
            UpdateLunge();
            return;
        }

        if (isRecovering)
        {
            UpdateRecovery();
            return;
        }

        base.Update();
    }

    protected override bool CanAttack(bool hasLineOfSight, float distanceToPlayer)
    {
        float range = currentState == EnemyState.Charging
            ? attackRange * chargeLeash
            : attackRange;

        return hasLineOfSight && distanceToPlayer <= range;
    }

    protected override void PerformAttack()
    {
        if (meleeAnimation != null)
            meleeAnimation.PlayDash();

        PlayAttackSound();

        lungeDirection = transform.forward;
        lungeDirection.y = 0f;

        if (lungeDirection.sqrMagnitude < 0.0001f)
            lungeDirection = Vector3.forward;

        lungeDirection.Normalize();

        lungeTimer = 0f;
        hasHit = false;
        isLunging = true;

        followUpPending = IsSuper && !isFollowUp;
        isFollowUp = false;
    }

    private void PlayAttackSound()
    {
        if (attackSound == null)
            return;

        GameObject soundObject = new GameObject("MeleeAttackSound");
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.clip = attackSound;
        audioSource.volume = attackSoundVolume;
        audioSource.Play();
        Destroy(soundObject, attackSound.length);
    }

    private void UpdateLunge()
    {
        if (!CanNavigate || player == null || lungeDuration <= 0f)
        {
            EndLunge();
            return;
        }

        float step = Mathf.Min(Time.deltaTime, lungeDuration - lungeTimer);
        lungeTimer += step;

        float travel = lungeDistance / lungeDuration * step;
        float blockerDistance = BlockerDistance(travel);
        bool blocked = blockerDistance < travel;

        float allowed = Mathf.Max(0f, Mathf.Min(travel, blockerDistance));

        Vector3 start = transform.position;

        agent.Move(lungeDirection * allowed);

        Vector3 moved = transform.position - start;
        moved.y = 0f;

        bool shortened = moved.magnitude < allowed - BlockerSkin;

        if (!hasHit)
            TryHit(start, transform.position);

        if (blocked || shortened || lungeTimer >= lungeDuration)
            EndLunge();
    }

    private void GetBodyCapsule(
        Vector3 center,
        out Vector3 top,
        out Vector3 bottom,
        out float radius)
    {
        radius = agent.radius * 0.9f;

        float halfSegment =
            Mathf.Max(0f, agent.height * 0.5f - radius - 0.15f);

        top = center + Vector3.up * halfSegment;
        bottom = center - Vector3.up * halfSegment;
    }

    private float BlockerDistance(float travel)
    {
        GetBodyCapsule(
            transform.position,
            out Vector3 top,
            out Vector3 bottom,
            out float radius
        );

        RaycastHit[] hits = Physics.CapsuleCastAll(
            top,
            bottom,
            radius,
            lungeDirection,
            travel,
            blockerLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearest = float.PositiveInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (IsSelf(hit.collider) || hit.distance <= 0f)
                continue;

            nearest = Mathf.Min(
                nearest,
                Mathf.Max(0f, hit.distance - BlockerSkin)
            );
        }

        return nearest;
    }

    private void TryHit(Vector3 from, Vector3 to)
    {
        Collider[] overlaps = Physics.OverlapCapsule(
            from,
            to,
            hitRadius,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider overlap in overlaps)
        {
            if (
                IsSelf(overlap) ||
                overlap.GetComponentInParent<PlayerController>() == null
            )
                continue;

            Health health = overlap.GetComponentInParent<Health>();

            if (
                health == null ||
                health.IsDead ||
                !HasLineOfSight()
            )
                return;

            hasHit = true;

            PlayerParry parry =
                overlap.GetComponentInParent<PlayerParry>();

            if (parry != null && parry.IsParrying)
            {
                Vector3 toEnemy =
                    transform.position - parry.transform.position;

                toEnemy.y = 0f;

                parry.CheckSuccessfulParry(
                    parry.transform.position +
                    toEnemy.normalized * 0.5f
                );

                return;
            }

            health.TakeDamage(damage);
            return;
        }
    }

    private bool IsSelf(Collider other)
    {
        return other.transform == transform ||
               other.transform.IsChildOf(transform);
    }

    private void EndLunge()
    {
        isLunging = false;
        isRecovering = true;
        recoveryTimer = 0f;

        StopMoving(false);
    }

    private void UpdateRecovery()
    {
        StopMoving(false);

        recoveryTimer += Time.deltaTime;

        if (followUpPending && recoveryTimer >= SuperFollowUpDelay && player != null && CanNavigate)
        {
            followUpPending = false;
            isRecovering = false;
            isFollowUp = true;
            FacePlayerImmediately();
            PerformAttack();
            return;
        }

        if (recoveryTimer < attackCooldown)
            return;

        isRecovering = false;
        BeginChasing();
    }

    protected override void OnDisable()
    {
        if (isLunging)
            EndLunge();

        base.OnDisable();
    }
}
