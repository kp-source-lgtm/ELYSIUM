using UnityEngine;

public class AreaState : MonoBehaviour
{
    public enum Mode
    {
        Combat,
        NonCombat
    }

    [SerializeField] private Mode mode = Mode.Combat;

    private void Awake()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
            player.InCombat = mode == Mode.Combat;
    }
}
