using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 16f;
    [SerializeField] private float lifetime = 4f;

    [Header("Damage")]
    [SerializeField] private int damage = 15;
    [SerializeField] private LayerMask hitLayers;

    private Vector3 direction;
    private float remainingLifetime;
    private bool initialized;

    private PlayerParry ignoredParryingPlayer;
    private Collider[] ignoredPlayerColliders;

    private void Awake()
    {
        remainingLifetime = lifetime;
    }

    public void Initialize(Vector3 newDirection)
    {
        direction = newDirection.normalized;
        transform.forward = direction;
        initialized = true;
    }

    private void Update()
    {   
        remainingLifetime -= Time.deltaTime;

        if (!initialized)
            return;
        
        if (remainingLifetime <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        UpdatePlayerIgnore();

        float travelDistance = speed * Time.deltaTime;

        RaycastHit[] hits = Physics.RaycastAll(transform.position, direction, travelDistance, hitLayers, QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            PlayerParry hitPlayer = hit.collider.GetComponentInParent<PlayerParry>();

            if (ignoredParryingPlayer != null && hitPlayer == ignoredParryingPlayer)
            {
            continue;
            }

        ProcessHit(hit);
        return;
        }

        transform.position += direction * travelDistance;
    }

    private void ProcessHit(RaycastHit hit)
    {

        PlayerParry parry = hit.collider.GetComponentInParent<PlayerParry>();

        if (parry != null && parry.IsParrying)
        {
            parry.CheckSuccessfulParry(hit.point);
            Reflect(hit, parry);
            return;
        }

        Health health = hit.collider.GetComponentInParent<Health>();

        if (health != null)
            health.TakeDamage(damage);

        Destroy(gameObject);
    }

    private void UpdatePlayerIgnore()
    {
        if (ignoredParryingPlayer == null)
            return;

        foreach (Collider playerCollider in ignoredPlayerColliders)
        {
            if (playerCollider == null || !playerCollider.enabled || !playerCollider.gameObject.activeInHierarchy)
            {
                continue;
            }

            Bounds bounds = playerCollider.bounds;
            bounds.Expand(0.1f);

            if (bounds.Contains(transform.position))
                return;
        }

        ignoredParryingPlayer = null;
        ignoredPlayerColliders = null;
    }

    private void Reflect(RaycastHit hit, PlayerParry parry)
    {
        hitLayers = hitLayers.value | LayerMask.GetMask("Enemy");
        float angle = Random.Range(0f, Mathf.PI * 2f);

        direction = new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle));

        transform.position = hit.point;
        transform.forward = direction;

        ignoredParryingPlayer = parry;
        ignoredPlayerColliders = parry.GetComponentsInChildren<Collider>();
    }
}