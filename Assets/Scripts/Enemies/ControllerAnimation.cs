using UnityEngine;
using UnityEngine.AI;

public class ControllerEnemyAnimation : MonoBehaviour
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

    public void PlayAttack()
    {
        if (animator != null)
            animator.SetTrigger("Attack");
    }
}