using UnityEngine;

public class ElevatorRide : MonoBehaviour
{
    [SerializeField] private float speed = 3f;
    [SerializeField] private float bottomY = -7f;
    [SerializeField] private float topY = 9f;
    [SerializeField] private Transform shakeTarget;
    [SerializeField] private float shakeAmount = 0.006f;
    [SerializeField] private float shakeFrequency = 7f;

    private Transform[] items;
    private Vector3 shakeBase;

    public float Speed
    {
        get => speed;
        set => speed = value;
    }

    private void Awake()
    {
        items = new Transform[transform.childCount];
        for (int i = 0; i < items.Length; i++)
            items[i] = transform.GetChild(i);

        if (shakeTarget != null)
            shakeBase = shakeTarget.localPosition;
    }

    private void Update()
    {
        float span = Mathf.Max(0.01f, topY - bottomY);
        float step = speed * Time.deltaTime;

        foreach (Transform item in items)
        {
            Vector3 p = item.localPosition;
            p.y -= step;
            if (p.y < bottomY)
                p.y += span;
            item.localPosition = p;
        }

        if (shakeTarget != null)
        {
            float t = Time.time * shakeFrequency;
            Vector3 offset = new Vector3(Mathf.PerlinNoise(t, 0.37f) - 0.5f, Mathf.PerlinNoise(2.1f, t) - 0.5f, 0f);
            shakeTarget.localPosition = shakeBase + offset * (shakeAmount * 2f);
        }
    }
}
