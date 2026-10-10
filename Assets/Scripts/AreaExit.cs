using UnityEngine;

[RequireComponent(typeof(Collider))]
public class AreaExit : MonoBehaviour
{
    [SerializeField] private string sceneName;
    [SerializeField] private string spawnId;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerController>() == null)
            return;

        AreaSpawn.NextSpawnId = spawnId;
        SceneFader.FadeToScene(sceneName);
    }
}
