using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(PlayerInput))]
public class PlayerParry : MonoBehaviour
{
    [SerializeField] private float parryDuration = 0.5f;
    [SerializeField] private Renderer[] bodyRenderers;

    private InputAction parryAction;
    private PlayerController playerController;
    private MaterialPropertyBlock[] originalBlocks;
    private float parryEndTime;

    public bool IsParrying { get; private set; }
    public bool ParryUnlocked { get; set; } = true;
    public float CooldownDuration { get; private set; } = 1f;
    public float CooldownRemaining => Mathf.Max(0f, nextParryTime - Time.time);

    public event System.Action ParrySucceeded;
    public event System.Action ParryStarted;
    [SerializeField] private float missedParryCooldown = 3f;
    [SerializeField] private float successfulParryCooldown = 0.5f;
    [SerializeField] private Animator animator;

    [Header("Parry Effect")]
    [SerializeField] private GameObject parryEffectPrefab;
    [SerializeField] private float parryEffectScale = 0.6f;
    [FormerlySerializedAs("parryHitEffectPrefab")]
    [SerializeField] private GameObject parryEffectPrefab2;
    [FormerlySerializedAs("parryHitEffectScale")]
    [SerializeField] private float parryEffectScale2 = 1f;
    [SerializeField] private float parryEffectLifetime = 1.2f;

    [Header("Parry Shield")]
    [SerializeField] private GameObject parryShieldPrefab;
    [SerializeField] private float parryShieldScale = 1f;
    [SerializeField] private float parryShieldWarmup = 0.5f;

    [Header("Parry Sound")]
    [SerializeField] private AudioClip parrySound;
    [SerializeField] private float parrySoundVolume = 1f;
    [SerializeField] private AudioClip parryHitSound;
    [SerializeField] private float parryHitSoundVolume = 1f;

    [Header("Parry Camera")]
    [SerializeField] private float parryZoomAmount = 0.12f;
    [SerializeField] private float parryZoomDuration = 0.125f;
    [SerializeField] private Color parryVignetteColor = Color.white;
    [SerializeField] private float parryVignetteAlpha = 0.5f;
    [SerializeField] private float parryVignetteDuration = 0.3f;

    private float nextParryTime;
    private FixedCameraFollow cameraFollow;
    private AudioSource audioSource;
    private bool parrySucceeded;
    private GameObject activeShield;

    private void Awake()
    {
        PlayerInput playerInput = GetComponent<PlayerInput>();

        parryAction = playerInput.actions.FindAction("Parry", throwIfNotFound: true);
        playerController = GetComponent<PlayerController>();
        cameraFollow = FindFirstObjectByType<FixedCameraFollow>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (bodyRenderers == null)
            bodyRenderers = new Renderer[0];

        originalBlocks = new MaterialPropertyBlock[bodyRenderers.Length];

        for (int i = 0; i < bodyRenderers.Length; i++)
            originalBlocks[i] = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (playerController != null)
            playerController.Stunned += EndParry;
    }

    private void Update()
    {
        if (IsParrying && Time.time >= parryEndTime)
            EndParry();

        if (playerController != null && playerController.IsStunned)
            return;

        if (playerController != null && !playerController.InCombat)
            return;

        if (ParryUnlocked && !IsParrying && Time.time >= nextParryTime && parryAction.WasPressedThisFrame())
            BeginParry();
    }

    private void BeginParry()
    {
        parrySucceeded = false;
        IsParrying = true;
        parryEndTime = Time.time + parryDuration;
        animator.SetTrigger("Parry");
        PlaySound(parrySound, parrySoundVolume);
        ShowShield();
        ParryStarted?.Invoke();

        Color orange = new Color(1f, 0.45f, 0f, 1f);

        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            Renderer bodyRenderer = bodyRenderers[i];

            if (bodyRenderer == null)
                continue;

            bodyRenderer.GetPropertyBlock(originalBlocks[i]);

            MaterialPropertyBlock orangeBlock = new MaterialPropertyBlock();

            bodyRenderer.GetPropertyBlock(orangeBlock);
            orangeBlock.SetColor("_BaseColor", orange);
            orangeBlock.SetColor("_Color", orange);

            bodyRenderer.SetPropertyBlock(orangeBlock);
        }
    }

    private void EndParry()
    {
        if (!IsParrying)
            return;

        IsParrying = false;
        CooldownDuration = Mathf.Max(0.01f, parrySucceeded ? successfulParryCooldown : missedParryCooldown);
        nextParryTime = Time.time + CooldownDuration;
        HideShield();

        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            if (bodyRenderers[i] != null)
                bodyRenderers[i].SetPropertyBlock(originalBlocks[i]);
        }
    }

    public void CheckSuccessfulParry(Vector3 hitPoint)
    {
        if (!IsParrying)
            return;

        parrySucceeded = true;
        ParrySucceeded?.Invoke();
        PlaySound(parryHitSound, parryHitSoundVolume);
        SpawnParryEffect(parryEffectPrefab, parryEffectScale, hitPoint);
        SpawnParryEffect(parryEffectPrefab2, parryEffectScale2, hitPoint);

        if (cameraFollow != null)
            cameraFollow.PunchZoom(parryZoomAmount, parryZoomDuration);

        FlashParryVignette();
    }

    public void FlashParryVignette()
    {
        DamageFeedback.FlashVignette(parryVignetteColor, parryVignetteAlpha, parryVignetteDuration);
    }

    private void ShowShield()
    {
        HideShield();

        if (parryShieldPrefab == null)
            return;

        activeShield = Instantiate(parryShieldPrefab, transform);
        activeShield.transform.localPosition = Vector3.zero;
        activeShield.transform.localRotation = Quaternion.identity;
        activeShield.transform.localScale = Vector3.one * parryShieldScale;

        if (parryShieldWarmup <= 0f)
            return;

        foreach (ParticleSystem particles in activeShield.GetComponentsInChildren<ParticleSystem>())
        {
            particles.Simulate(parryShieldWarmup, false, true);
            particles.Play(false);
        }
    }

    private void HideShield()
    {
        if (activeShield == null)
            return;

        Destroy(activeShield);
        activeShield = null;
    }

    private void PlaySound(AudioClip clip, float volume)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    private void SpawnParryEffect(GameObject prefab, float scale, Vector3 hitPoint)
    {
        if (prefab == null)
            return;

        GameObject effect = Instantiate(prefab, hitPoint, Quaternion.identity);
        effect.transform.localScale = Vector3.one * scale;

        foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
        }

        Destroy(effect, parryEffectLifetime);
    }

    private void OnDisable()
    {
        if (playerController != null)
            playerController.Stunned -= EndParry;

        EndParry();
    }

}