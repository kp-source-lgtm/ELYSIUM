using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ProximityGate : MonoBehaviour
{
    [SerializeField] private StageGate gate;

    private bool opened;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (opened || gate == null || other.GetComponent<PlayerController>() == null)
            return;

        opened = true;
        StartCoroutine(gate.Open());
    }

#if UNITY_EDITOR
    public void EditorSetup(StageGate target)
    {
        gate = target;
    }
#endif
}
