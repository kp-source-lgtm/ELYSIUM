using UnityEngine;

// Slowly glides the camera between points of interest at the gameplay viewing angle.
public class TowerDemoCamera : MonoBehaviour
{
    [SerializeField] private Vector3[] focusPoints =
    {
        new Vector3(0f, 0f, -16f),
        new Vector3(-1.5f, 0f, 4.5f),
        new Vector3(0f, 0f, 15f),
        new Vector3(12f, 0f, -2f),
        new Vector3(-11f, 0f, -8f),
    };

    [SerializeField] private Vector3 offset = new Vector3(0f, 20f, -14f);
    [SerializeField] private float pitch = 55f;
    [SerializeField] private float travelTime = 8f;
    [SerializeField] private float holdTime = 3f;

    private int index;
    private float timer;

    private void Start()
    {
        if (focusPoints.Length > 0)
            Place(focusPoints[0]);
    }

    private void Update()
    {
        if (focusPoints.Length < 2)
            return;

        timer += Time.deltaTime;
        float segment = holdTime + travelTime;
        if (timer >= segment)
        {
            timer -= segment;
            index = (index + 1) % focusPoints.Length;
        }

        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((timer - holdTime) / travelTime));
        Place(Vector3.Lerp(focusPoints[index], focusPoints[(index + 1) % focusPoints.Length], t));
    }

    private void Place(Vector3 focus)
    {
        transform.position = focus + offset;
        transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
    }
}
