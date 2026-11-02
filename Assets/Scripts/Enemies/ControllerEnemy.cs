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
        if (Mathf.Abs(feet.y - aoeCenter.y) > verticalTolerance)
            return;

        Vector3 offset = feet - aoeCenter;
        offset.y = 0f;
        if (offset.sqrMagnitude > aoeRadius * aoeRadius)
            return;

        playerController.Stun(stunDuration);
    }

    private void SpawnImpactEffect()
    {
        if (impactEffect == null)
            return;

        GameObject effect = Instantiate(impactEffect, aoeCenter, Quaternion.identity);
        effect.transform.localScale = impactEffect.transform.localScale * (aoeRadius / ImpactEffectNativeRadius * impactEffectSize);

        Destroy(effect, impactEffectLifetime);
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

        activeMarker = null;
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
