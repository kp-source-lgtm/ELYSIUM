using UnityEngine;
using UnityEngine.AI;

public class MeleeEnemyAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        if (agent == null || animator == null)
            return;

        Vector3 velocity = agent.velocity;
        velocity.y = 0f;

        bool isMoving = velocity.sqrMagnitude > 0.01f;

        animator.SetBool("IsMoving", isMoving);
    }

    public void PlaySpawn()
    {
        if (animator != null && animator.HasState(0, Animator.StringToHash("Scream")))
            animator.Play("Scream", 0, 0f);
    }

    public void PlayDash()
    {
        if (animator != null)
            animator.SetTrigger("Dash");
    }
}