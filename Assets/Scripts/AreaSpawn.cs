using UnityEngine;

public class AreaSpawn : MonoBehaviour
{
    public static string NextSpawnId;

    [SerializeField] private string spawnId;

    private void Awake()
    {
        if (string.IsNullOrEmpty(NextSpawnId) || NextSpawnId != spawnId)
            return;

        NextSpawnId = null;

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null)
            return;

        CharacterController controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = transform.position;
        controller.enabled = true;
    }
}
