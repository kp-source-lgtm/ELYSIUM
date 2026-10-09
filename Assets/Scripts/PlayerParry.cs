using UnityEngine;
using UnityEngine.InputSystem;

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
    [SerializeField] private float missedParryCooldown = 3f;
    [SerializeField] private float successfulParryCooldown = 0.5f;
    [SerializeField] private Animator animator;

    private float nextParryTime;
    private bool parrySucceeded;

    private void Awake()
    {
        PlayerInput playerInput = GetComponent<PlayerInput>();

        parryAction = playerInput.actions.FindAction("Parry", throwIfNotFound: true);
        playerController = GetComponent<PlayerController>();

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

        if (!IsParrying && Time.time >= nextParryTime && parryAction.WasPressedThisFrame())
            BeginParry();
    }

    private void BeginParry()
    {
        parrySucceeded = false;
        IsParrying = true;
        parryEndTime = Time.time + parryDuration;
        animator.SetTrigger("Parry");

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
        nextParryTime = Time.time + (parrySucceeded ? successfulParryCooldown : missedParryCooldown);

        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            if (bodyRenderers[i] != null)
                bodyRenderers[i].SetPropertyBlock(originalBlocks[i]);
        }
    }

    public void CheckSuccessfulParry()
    {
        if (IsParrying)
            parrySucceeded = true;
    }

    private void OnDisable()
    {
        if (playerController != null)
            playerController.Stunned -= EndParry;

        EndParry();
    }

}