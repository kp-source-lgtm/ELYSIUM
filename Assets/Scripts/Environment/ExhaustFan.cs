using UnityEngine;

public class ExhaustFan : MonoBehaviour
{
    [SerializeField] private Transform blades;
    [SerializeField] private float rpm = 90f;
    [SerializeField] private float speedJitter = 0.08f;
    [SerializeField] private float jitterFrequency = 2.0f;
    [SerializeField] private Vector3 rotationAxis = Vector3.forward;

    private float noiseOffset;

    public float Rpm
    {
        get => rpm;
        set => rpm = value;
    }

    public Transform Blades
    {
        get => blades;
        set => blades = value;
    }

    private void Awake()
    {
        if (blades == null)
        {
            blades = transform.Find("Blades");
            if (blades == null)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "Blades")
                    {
                        blades = child;
                        break;
                    }
                }
            }
            if (blades == null)
            {
                blades = transform;
            }
        }

        Vector3 pos = transform.position;
        int seed = (int)(pos.x * 73f + pos.y * 179f + pos.z * 283f) ^ gameObject.GetInstanceID();
        noiseOffset = Mathf.Abs(seed % 1000) * 0.1f;

        float startAngle = Mathf.Repeat(Mathf.Abs(seed) % 360, 360f);
        if (blades != null)
        {
            blades.localRotation = Quaternion.AngleAxis(startAngle, rotationAxis);
        }
    }

    private void Update()
    {
        if (blades == null) return;

        float noise = Mathf.PerlinNoise(Time.time * jitterFrequency + noiseOffset, 0.5f);
        float jitter = 1f + (noise - 0.5f) * 2f * speedJitter;
        float degrees = rpm * 6f * jitter * Time.deltaTime;

        blades.Rotate(rotationAxis, degrees, Space.Self);
    }
}
