using UnityEngine;

public class BossGate : MonoBehaviour
{
    [SerializeField] private StageGate gate;
    [SerializeField] private GameObject litExit;
    [SerializeField] private bool waitForBoss;

    public bool IsOpen { get; private set; }

    private void Start()
    {
        if (waitForBoss)
        {
            if (litExit != null)
                litExit.SetActive(false);
            return;
        }

        if (litExit != null)
            litExit.SetActive(true);
        if (gate != null)
            gate.OpenImmediately();
        IsOpen = true;
    }

    public void Open()
    {
        if (IsOpen)
            return;

        IsOpen = true;
        if (litExit != null)
            litExit.SetActive(true);
        if (gate != null)
            StartCoroutine(gate.Open());
    }

#if UNITY_EDITOR
    public void EditorSetup(StageGate target, GameObject exit, bool waitsForBoss)
    {
        gate = target;
        litExit = exit;
        waitForBoss = waitsForBoss;
    }
#endif
}
