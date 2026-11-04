using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

public class HackableEnemy : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer bodyRenderer;
    [FormerlySerializedAs("rangedEnemy")]
    [SerializeField] private EnemyBase enemy;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Animator animator;

    [Header("Hack Settings")]
    [SerializeField] private float hackDuration = 3f;

    [Header("Animation")]
    [SerializeField] private string hackedStateName = "Hacked";
    [SerializeField] private float hackedAnimationTime = 0.8f;
    [SerializeField] private float hackedBlendTime = 0.1f;
    [SerializeField] private float recoverBlendTime = 0.25f;

    [Header("Sound")]
    [SerializeField] private AudioClip blastSound;
    [SerializeField] [Range(0f, 1f)] private float blastSoundVolume = 0.7f;
    [SerializeField] private AudioClip glitchSound;
    [SerializeField] [Range(0f, 1f)] private float glitchSoundVolume = 1f;
    [SerializeField] private float soundMinDistance = 18f;
    [SerializeField] private float soundMaxDistance = 50f;
    [SerializeField] private float glitchFadeDuration = 0.25f;

    private MaterialPropertyBlock propertyBlock;
    private bool isHacked;
    private AudioSource glitchSource;
    private Coroutine freezeRoutine;
    private int resumeStateHash;

    public event System.Action Hacked;

    public bool StayHacked { get; set; }

    private void Awake()
    {
        // find references if they were not assigned in the Inspector
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<Renderer>();

        if (enemy == null)
            enemy = GetComponent<EnemyBase>();

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        propertyBlock = new MaterialPropertyBlock();

        // start with all effects turned off
        SetShaderValue("_SelectionAmount", 0f);
        SetShaderValue("_HoverAmount", 0f);
        SetShaderValue("_HackAmount", 0f);
    }

    private void OnDisable()
    {
        if (glitchSource != null)
            glitchSource.Stop();

        if (isHacked)
        {
            isHacked = false;
            freezeRoutine = null;
            if (animator != null)
                animator.speed = 1f;
        }
    }

    public void SetSelectable(bool selectable)
    {
        SetShaderValue("_SelectionAmount", selectable ? 1f : 0f);
    }

    public void SetHovered(bool hovered)
    {
        SetShaderValue("_HoverAmount", hovered ? 1f : 0f);
    }

    public void Hack()
    {
        if (isHacked)
            return;

        PlayBlastSound();
        StartCoroutine(HackRoutine());
        Hacked?.Invoke();
    }

    private IEnumerator HackRoutine()
    {
        isHacked = true;

        // turn off selection effects
        SetSelectable(false);
        SetHovered(false);

        // turn on distortion
        SetShaderValue("_HackAmount", 1f);
        StartGlitchSound();

        // stop enemy behaviour while hacked
        if (enemy != null)
            enemy.enabled = false;

        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = true;

        PlayHackedAnimation();

        yield return new WaitForSeconds(Mathf.Max(0f, hackDuration - glitchFadeDuration));
        yield return FadeOutGlitchSound();

        while (StayHacked)
            yield return null;

        // turn distortion off again
        SetShaderValue("_HackAmount", 0f);

        StopHackedAnimation();

        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = false;

        if (enemy != null)
            enemy.enabled = true;

        isHacked = false;
    }

    private void PlayHackedAnimation()
    {
        if (!HasHackedState())
            return;

        resumeStateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(hackedStateName, hackedBlendTime, 0, 0f);
        freezeRoutine = StartCoroutine(FreezeHackedAnimation());
    }

    private IEnumerator FreezeHackedAnimation()
    {
        yield return new WaitForSeconds(Mathf.Min(hackedAnimationTime, hackDuration));
        animator.speed = 0f;
        freezeRoutine = null;
    }

    private void StopHackedAnimation()
    {
        if (!HasHackedState())
            return;

        if (freezeRoutine != null)
        {
            StopCoroutine(freezeRoutine);
            freezeRoutine = null;
        }

        animator.speed = 1f;
        animator.CrossFadeInFixedTime(resumeStateHash, recoverBlendTime, 0);
    }

    private bool HasHackedState()
    {
        return animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null
            && animator.HasState(0, Animator.StringToHash(hackedStateName));
    }

    private void PlayBlastSound()
    {
        if (blastSound == null)
            return;

        GameObject soundObject = new GameObject("HackBlastSound");
        soundObject.transform.position = transform.position;
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        ConfigureSpatial(audioSource);
        audioSource.clip = blastSound;
        audioSource.volume = blastSoundVolume;
        audioSource.Play();
        Destroy(soundObject, blastSound.length);
    }

    private void StartGlitchSound()
    {
        if (glitchSound == null)
            return;

        if (glitchSource == null)
        {
            glitchSource = gameObject.AddComponent<AudioSource>();
            glitchSource.playOnAwake = false;
            glitchSource.loop = true;
            ConfigureSpatial(glitchSource);
        }

        glitchSource.clip = glitchSound;
        glitchSource.volume = glitchSoundVolume;
        glitchSource.Play();
    }

    private IEnumerator FadeOutGlitchSound()
    {
        if (glitchSource == null || !glitchSource.isPlaying)
            yield break;

        float start = glitchSource.volume;

        for (float elapsed = 0f; elapsed < glitchFadeDuration; elapsed += Time.deltaTime)
        {
            glitchSource.volume = Mathf.Lerp(start, 0f, elapsed / glitchFadeDuration);
            yield return null;
        }

        glitchSource.Stop();
    }

    private void ConfigureSpatial(AudioSource audioSource)
    {
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = soundMinDistance;
        audioSource.maxDistance = soundMaxDistance;
        audioSource.dopplerLevel = 0f;
    }

    private void SetShaderValue(string propertyName, float value)
    {
        if (bodyRenderer == null)
            return;

        bodyRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetFloat(propertyName, value);

        bodyRenderer.SetPropertyBlock(propertyBlock);
    }
}