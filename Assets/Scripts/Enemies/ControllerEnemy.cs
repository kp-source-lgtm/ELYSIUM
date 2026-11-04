using UnityEngine;

public class ControllerEnemy : EnemyBase
{
    private const float ImpactEffectNativeRadius = 3.5f;

    [Header("Channel")]
    [SerializeField] private float aoeRadius = 2.5f;
    [SerializeField] private float stunDuration = 3f;
    [SerializeField] private LayerMask groundLayers = 256;
    [SerializeField] private float groundProbeHeight = 0.1f;
    [SerializeField] private float groundProbeDistance = 1f;
    [SerializeField] private float verticalTolerance = 0.5f;
    [SerializeField] private ControllerEnemyAnimation controllerAnimation;

    [Header("Marker")]
    [SerializeField] private Material markerMaterial;
    [SerializeField] private Color markerColor = new Color(1f, 0.85f, 0.1f, 0.3f);

    [Header("Impact Effect")]
    [SerializeField] private GameObject impactEffect;
    [SerializeField] private float impactEffectSize = 1f;
    [SerializeField] private float impactEffectLifetime = 2f;

    [Header("Sound")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private float attackSoundVolume = 1f;

    private Health ownHealth;
    private PlayerController playerController;
    private CharacterController playerBody;
    private AoeMarker activeMarker;
    private Vector3 aoeCenter;

    // Super controller: a second circle lands where the player is heading (or beside them if standing still).
    private const float SuperLeadMax = 5f;
    private const float SuperSideOffset = 3.5f;
    private AoeMarker secondMarker;
    private Vector3 secondCenter;
    private bool hasSecond;
    private bool isChanneling;
    private bool isRecovering;
    private float channelTimer;
    private float recoveryTimer;

    protected override bool IsReady => base.IsReady && markerMaterial != null;

    protected override void Awake()
    {
        if (controllerAnimation == null)
            controllerAnimation = GetComponent<ControllerEnemyAnimation>();
        base.Awake();
        ownHealth = GetComponent<Health>();

        
    }

    protected override void Start()
    {
        base.Start();
        ResolvePlayerController();
    }

    protected override void Update()
    {
        if ((ownHealth != null && ownHealth.IsDead) || player == null)
        {
            CancelChannel();
            return;
        }

        if (isChanneling)
        {
            UpdateChannel();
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
        return base.CanAttack(hasLineOfSight, distanceToPlayer) && TryGetTargetGround(out _);
    }

    protected override void BeginCharging()
    {
        if (!TryGetTargetGround(out aoeCenter))
            return;

        if (controllerAnimation != null)
            controllerAnimation.PlayAttack();
            
        currentState = EnemyState.Charging;
        stateTimer = 0f;

        StopMoving(true);
        FacePlayerImmediately();

        ClearMarker();
        activeMarker = AoeMarker.Create(aoeCenter, aoeRadius, markerColor, markerMaterial);

        if (IsSuper && TryGetSecondCenter(out secondCenter))
        {
            hasSecond = true;
            secondMarker = AoeMarker.Create(secondCenter, aoeRadius, markerColor, markerMaterial);
        }

        channelTimer = 0f;
        isChanneling = true;
    }

    private void UpdateChannel()
    {
        StopMoving(false);
        FacePlayerSmoothly();

        channelTimer += Time.deltaTime;
        stateTimer = channelTimer;

        if (activeMarker != null)
            activeMarker.SetProgress(chargeDuration > 0f ? channelTimer / chargeDuration : 1f);

        if (secondMarker != null)
            secondMarker.SetProgress(chargeDuration > 0f ? channelTimer / chargeDuration : 1f);

        if (channelTimer < chargeDuration)
            return;

        isChanneling = false;
        SpawnImpactEffect();
        PlayAttackSound();
        PerformAttack();
        ClearMarker();
        BeginRecovery();
    }

    protected override void PerformAttack()
    {
        ResolvePlayerController();

        if (playerController == null || playerController.IsDashing)
            return;

        Health playerHealth = playerController.GetComponent<Health>();
        if (playerHealth != null && playerHealth.IsDead)
            return;

        Vector3 feet = GetPlayerFeet();
        bool caught = IsInZone(feet, aoeCenter) || (hasSecond && IsInZone(feet, secondCenter));
        if (!caught)
            return;

        playerController.Stun(stunDuration);
    }

    private bool IsInZone(Vector3 feet, Vector3 center)
    {
        if (Mathf.Abs(feet.y - center.y) > verticalTolerance)
            return false;

        Vector3 offset = feet - center;
        offset.y = 0f;
        return offset.sqrMagnitude <= aoeRadius * aoeRadius;
    }

    private bool TryGetSecondCenter(out Vector3 center)
    {
        Vector3 velocity = playerBody != null ? playerBody.velocity : Vector3.zero;
        velocity.y = 0f;

        Vector3 lead = Vector3.ClampMagnitude(velocity * chargeDuration, SuperLeadMax);
        if (lead.magnitude < aoeRadius * 1.2f)
        {
            // Standing still: cover one side so the obvious escape is cut off.
            Vector2 side = Random.insideUnitCircle.normalized;
            lead = new Vector3(side.x, 0f, side.y) * SuperSideOffset;
        }

        Vector3 probe = aoeCenter + lead + Vector3.up * 2f;
        if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 4f, groundLayers, QueryTriggerInteraction.Ignore))
        {
            center = hit.point;
            return true;
        }

        center = aoeCenter;
        return false;
    }

    private void SpawnImpactEffect()
    {
        if (impactEffect == null)
            return;

        GameObject effect = Instantiate(impactEffect, aoeCenter, Quaternion.identity);
        effect.transform.localScale = impactEffect.transform.localScale * (aoeRadius / ImpactEffectNativeRadius * impactEffectSize);

        Destroy(effect, impactEffectLifetime);

        if (hasSecond)
        {
            GameObject second = Instantiate(impactEffect, secondCenter, Quaternion.identity);
            second.transform.localScale = effect.transform.localScale;
            Destroy(second, impactEffectLifetime);
        }
    }

    private void PlayAttackSound()
    {
        if (attackSound == null)
            return;

        GameObject soundObject = new GameObject("ControllerAttackSound");
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.clip = attackSound;
        audioSource.volume = attackSoundVolume;
        audioSource.Play();
        Destroy(soundObject, attackSound.length);
    }

    private void BeginRecovery()
    {
        currentState = EnemyState.Cooldown;
        stateTimer = 0f;
        isRecovering = true;
        recoveryTimer = 0f;
        StopMoving(false);
    }

    private void UpdateRecovery()
    {
        StopMoving(false);
        recoveryTimer += Time.deltaTime;

        if (recoveryTimer < attackCooldown)
            return;

        isRecovering = false;
        BeginChasing();
    }

    private void CancelChannel()
    {
        ClearMarker();

        if (!isChanneling)
            return;

        isChanneling = false;
        BeginRecovery();
    }

    private void ClearMarker()
    {
        if (activeMarker != null)
            Destroy(activeMarker.gameObject);

        if (secondMarker != null)
            Destroy(secondMarker.gameObject);

        activeMarker = null;
        secondMarker = null;
        hasSecond = false;
    }

    private void ResolvePlayerController()
    {
        if (playerController == null && player != null)
            playerController = player.GetComponentInParent<PlayerController>();

        if (playerBody == null && playerController != null)
            playerBody = playerController.GetComponent<CharacterController>();
    }

    private Vector3 GetPlayerFeet()
    {
        ResolvePlayerController();

        if (playerBody != null)
        {
            Bounds bounds = playerBody.bounds;
            return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        return player.position;
    }

    private bool TryGetTargetGround(out Vector3 groundPoint)
    {
        Vector3 origin = GetPlayerFeet() + Vector3.up * groundProbeHeight;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundProbeDistance, groundLayers, QueryTriggerInteraction.Ignore))
        {
            groundPoint = hit.point;
            return true;
        }

        groundPoint = origin;
        return false;
    }

    protected override void OnDisable()
    {
        CancelChannel();
        base.OnDisable();
    }

    private void OnDestroy()
    {
        ClearMarker();
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        if (!isChanneling)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(aoeCenter, aoeRadius);
    }
}
