using UnityEngine;

public class FixedCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Position")]
    [SerializeField]
    private Vector3 offset = new Vector3(0f, 14f, -10f);

    [SerializeField]
    private float followSmoothTime = 0.08f;

    [Header("Rotation")]
    [SerializeField]
    private Vector3 fixedRotation = new Vector3(55f, 0f, 0f);

    [Header("Starting Behaviour")]
    [SerializeField]
    private bool snapToTargetOnStart = true;

    [Header("Fixed Position Mode")]
    [SerializeField]
    private bool stayInPlace = false;

    [SerializeField]
    private float turnSpeed = 1.5f;

    [SerializeField]
    private Vector3 lookOffset = new Vector3(0f, 1f, 0f);

    private Vector3 movementVelocity;
    private Vector3 followPosition;
    private Quaternion lookRotation;
    private float shakeDuration;
    private float shakeTimeLeft;
    private float shakeStrength;
    private Camera cam;
    private float baseFieldOfView;
    private float zoom;
    private float punchZoom;
    private float punchDuration;
    private float punchTimeLeft;

    public void SetZoom(float amount)
    {
        zoom = amount;
    }

    public void PunchZoom(float amount, float duration)
    {
        punchZoom = amount;
        punchDuration = duration;
        punchTimeLeft = duration;
    }

    public void Shake(float duration, float strength)
    {
        shakeDuration = duration;
        shakeTimeLeft = duration;
        shakeStrength = strength;
    }

    private void Start()
    {
        cam = GetComponent<Camera>();
        if (cam != null)
            baseFieldOfView = cam.fieldOfView;

        followPosition = transform.position;
        lookRotation = transform.rotation;

        if (stayInPlace)
        {
            if (target != null && snapToTargetOnStart)
                lookRotation = Quaternion.LookRotation(target.position + lookOffset - followPosition);

            transform.rotation = lookRotation;
            return;
        }

        transform.rotation = Quaternion.Euler(fixedRotation);

        if (target != null && snapToTargetOnStart)
            transform.position = target.position + offset;

        followPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        if (stayInPlace)
        {
            UpdateFixedPosition();
            return;
        }

        Vector3 desiredPosition = target.position + offset;

        followPosition = Vector3.SmoothDamp(followPosition, desiredPosition, ref movementVelocity, followSmoothTime
        );

        transform.rotation = Quaternion.Euler(fixedRotation);
        transform.position = followPosition + ShakeOffset();

        if (cam != null)
            cam.fieldOfView = baseFieldOfView * (1f - zoom - PunchZoomAmount());
    }

    private void UpdateFixedPosition()
    {
        Vector3 toTarget = target.position + lookOffset - followPosition;
        if (toTarget.sqrMagnitude > 0.01f)
        {
            float smoothing = 1f - Mathf.Exp(-turnSpeed * Time.deltaTime);
            lookRotation = Quaternion.Slerp(lookRotation, Quaternion.LookRotation(toTarget), smoothing);
        }

        transform.rotation = lookRotation;
        transform.position = followPosition + ShakeOffset();

        if (cam != null)
            cam.fieldOfView = baseFieldOfView * (1f - zoom - PunchZoomAmount());
    }

    private float PunchZoomAmount()
    {
        if (punchTimeLeft <= 0f)
            return 0f;

        punchTimeLeft -= Time.deltaTime;
        float progress = 1f - Mathf.Clamp01(punchTimeLeft / punchDuration);
        return punchZoom * Mathf.Cos(progress * Mathf.PI * 0.5f);
    }

    private Vector3 ShakeOffset()
    {
        if (shakeTimeLeft <= 0f)
            return Vector3.zero;

        shakeTimeLeft -= Time.deltaTime;
        float strength = shakeStrength * Mathf.Clamp01(shakeTimeLeft / shakeDuration);
        Vector2 offset = Random.insideUnitCircle * strength;
        return transform.right * offset.x + transform.up * offset.y;
    }
}