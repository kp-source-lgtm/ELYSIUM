using UnityEngine;

public class AreaSpawn : MonoBehaviour
{
    [SerializeField] private string spawnId;

    private void Awake()
    {
        if (!GameProgress.ShouldSpawnAt(spawnId))
            return;

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null)
            return;

        CharacterController controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = transform.position;
        controller.enabled = true;
    }
}
