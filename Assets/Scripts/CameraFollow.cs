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

    private Vector3 movementVelocity;

    private void Start()
    {
        transform.rotation = Quaternion.Euler(fixedRotation);

        if (target != null && snapToTargetOnStart)
            transform.position = target.position + offset;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = target.position + offset;

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref movementVelocity, followSmoothTime
        );

        transform.rotation = Quaternion.Euler(fixedRotation);
    }
}