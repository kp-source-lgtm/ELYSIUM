using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private CharacterController characterController;
    private PlayerController playerController;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
    }

    private void Update()
    {
        Vector3 velocity = characterController.velocity;
        velocity.y = 0f;

        bool isMoving = velocity.sqrMagnitude > 0.01f;

        animator.SetBool("IsMoving", isMoving);
        animator.SetBool("InCombat", playerController == null || playerController.InCombat);
    }
}
