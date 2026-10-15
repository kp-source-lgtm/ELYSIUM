using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class WakeUpIntro : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string stateName = "LayToIdle";

    [Header("Buried")]
    [SerializeField] private float buriedDepth = 0.18f;
    [SerializeField, Range(0f, 1f)] private float riseStart = 0.1f;
    [SerializeField, Range(0f, 1f)] private float riseEnd = 0.55f;

    private bool enteredFromAnotherArea;

    private void Awake()
    {
        enteredFromAnotherArea = !string.IsNullOrEmpty(AreaSpawn.NextSpawnId);
    }

    private void Start()
    {
        if (enteredFromAnotherArea)
            return;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        animator.Play(stateName, 0, 0f);
        animator.Update(0f);

        float duration = animator.GetCurrentAnimatorStateInfo(0).length;

        PlayerController player = GetComponent<PlayerController>();
        if (player != null)
            player.HoldStill(duration);

        if (buriedDepth > 0f)
            StartCoroutine(RiseFromGround(animator.transform, duration));
    }

    private IEnumerator RiseFromGround(Transform model, float duration)
    {
        Vector3 restingPosition = model.localPosition;
        float start = duration * Mathf.Min(riseStart, riseEnd);
        float end = duration * Mathf.Max(riseStart, riseEnd);
        float elapsed = 0f;

        while (elapsed < end)
        {
            float t = end > start ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, elapsed)) : 1f;
            model.localPosition = restingPosition + Vector3.down * (buriedDepth * (1f - t));
            elapsed += Time.deltaTime;
            yield return null;
        }

        model.localPosition = restingPosition;
    }
}