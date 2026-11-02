using UnityEngine;

[System.Serializable]
public class AreaControl : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerKillTracker playerKillTracker;

    [Header("Variables")]
    [SerializeField] private int unlockAfterArea = 1;
    [SerializeField] private float scaleRate = 0.9f;
    [SerializeField] private float rotationRate = 2.0f;
    [SerializeField] private int targetRotation = 90;

    private int openedArea = 1;

    // Update is called once per frame
    void Update()
    {
        if (playerKillTracker.getCurrArea() > unlockAfterArea)
        {
            transform.localScale = transform.localScale * scaleRate;
            Quaternion target = Quaternion.Euler(0, targetRotation, 0);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * rotationRate);
        }
        
        if (transform.localScale.x <= 0.1) {
            Destroy(gameObject);
            openedArea++;
        }
    }
}
