using System.Collections;
using UnityEngine;

public class AmbientLoop : MonoBehaviour
{
    [SerializeField] private AudioClip clip;
    [SerializeField] [Range(0f, 1f)] private float volume = 0.5f;
    [SerializeField] private float fadeInDuration = 2f;

    [Header("3D")]
    [SerializeField] [Range(0f, 1f)] private float spatialBlend = 0f;
    [SerializeField] private float minDistance = 4f;
    [SerializeField] private float maxDistance = 30f;

    [Header("Combat")]
    [SerializeField] private bool stopWhenCombatStarts;
    [SerializeField] private float fadeOutDuration = 3f;

    private AudioSource audioSource;
    private PlayerController player;
    private bool stopping;

    private void Start()
    {
        if (clip == null)
            return;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = clip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = spatialBlend;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = maxDistance;
        audioSource.dopplerLevel = 0f;
        audioSource.volume = 0f;
        audioSource.time = Random.Range(0f, clip.length);
        audioSource.Play();

        player = FindAnyObjectByType<PlayerController>();

        StartCoroutine(Fade(volume, fadeInDuration));
    }

    private void Update()
    {
        if (!stopWhenCombatStarts || stopping || audioSource == null || player == null)
            return;

        if (player.InCombat)
            Stop();
    }

    public void Stop()
    {
        if (stopping || audioSource == null)
            return;

        stopping = true;
        StopAllCoroutines();
        StartCoroutine(FadeOutAndStop());
    }

    private IEnumerator FadeOutAndStop()
    {
        yield return Fade(0f, fadeOutDuration);
        audioSource.Stop();
    }

    private IEnumerator Fade(float target, float duration)
    {
        float start = audioSource.volume;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }

        audioSource.volume = target;
    }
}
