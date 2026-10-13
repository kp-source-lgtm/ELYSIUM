using UnityEngine;

[DefaultExecutionOrder(-100)]
public class WakeUpIntro : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string stateName = "LayToIdle";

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
    }
}
