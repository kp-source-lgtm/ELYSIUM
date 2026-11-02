using UnityEngine;
public class MainMenuSitAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string stateName = "Lay";

    private void Awake()
    {
    }

    private void Start()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        animator.Play(stateName, 0, 0f);
        animator.Update(0f);

        float duration = animator.GetCurrentAnimatorStateInfo(0).length;
    }
}
