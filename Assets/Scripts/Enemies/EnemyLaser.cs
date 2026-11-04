using System.Collections;
using UnityEngine;

public class EnemyLaser : MonoBehaviour
{
    [Header("Beam")]
    [SerializeField] private float fireDelay = 0.35f;
    [SerializeField] private float maxRange = 28f;
    [SerializeField] private float beamDuration = 0.1f;
    [SerializeField] private float fadeDuration = 0.15f;
    [SerializeField] private float beamWidth = 0.4f;
    [SerializeField] private Material beamMaterial;

    [Header("Sound")]
    [SerializeField] private AudioClip laserSound;
    [SerializeField] private float laserSoundVolume = 1f;

    [Header("Damage")]
    [SerializeField] private int damage = 35;
    [SerializeField] private float hitRadius = 0.35f;
    [SerializeField] private LayerMask hitLayers;

    private LineRenderer lineRenderer;
    private Material material;

    public float FireDelay => fireDelay;

    public void Initialize(Vector3 origin, Vector3 direction, Health ignoredHealth)
    {
        Initialize(origin, direction, ignoredHealth, fireDelay);
    }

    public void Initialize(Vector3 origin, Vector3 direction, Health ignoredHealth, float delay)
    {
        StartCoroutine(FireAfterDelay(origin, direction.normalized, ignoredHealth, delay));
    }

    private IEnumerator FireAfterDelay(Vector3 origin, Vector3 direction, Health ignoredHealth, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        PlayLaserSound();

        Vector3 hitPoint = Fire(origin, direction, ignoredHealth, out PlayerParry parry);

        if (parry == null)
        {
            DrawBeam(origin, hitPoint);
        }
        else
        {
            hitLayers = hitLayers.value | LayerMask.GetMask("Enemy");
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 newDirection = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            Vector3 endPoint = Fire(hitPoint, newDirection, parry.GetComponent<Health>(), out _);
            DrawBeam(origin, hitPoint, endPoint);
        }

        yield return FadeAndDestroy();
    }

    private void PlayLaserSound()
    {
        if (laserSound == null)
            return;

        GameObject soundObject = new GameObject("EnemyLaserSound");
        AudioSource audioSource = soundObject.AddComponent<AudioSource>();
        audioSource.clip = laserSound;
        audioSource.volume = laserSoundVolume;
        audioSource.Play();
        Destroy(soundObject, laserSound.length);
    }

    private Vector3 Fire(Vector3 origin, Vector3 direction, Health ignoredHealth, out PlayerParry parry)
    {
        parry = null;

        RaycastHit[] hits = Physics.SphereCastAll(origin, hitRadius, direction, maxRange, hitLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Health health = hit.collider.GetComponentInParent<Health>();
            if (health != null && health == ignoredHealth)
                continue;

            Vector3 hitPoint = origin + direction * hit.distance;

            PlayerParry hitParry = hit.collider.GetComponentInParent<PlayerParry>();
            if (hitParry != null && hitParry.IsParrying)
            {
                hitParry.CheckSuccessfulParry(hitPoint);
                parry = hitParry;
            }
            else if (health != null)
            {
                health.TakeDamage(damage);
            }

            return hitPoint;
        }

        return origin + direction * maxRange;
    }

    private void DrawBeam(params Vector3[] points)
    {
        lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = points.Length;
        lineRenderer.SetPositions(points);
        lineRenderer.startWidth = beamWidth;
        lineRenderer.endWidth = beamWidth;
        lineRenderer.textureMode = LineTextureMode.Stretch;
        lineRenderer.alignment = LineAlignment.View;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 2;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        if (beamMaterial != null)
        {
            material = new Material(beamMaterial);
            material.SetFloat("_Charge", 0f);
            material.SetFloat("_BeamReveal", 1f);
            lineRenderer.material = material;
        }
    }

    private IEnumerator FadeAndDestroy()
    {
        yield return new WaitForSeconds(beamDuration);

        for (float elapsed = 0f; elapsed < fadeDuration; elapsed += Time.deltaTime)
        {
            float fade = 1f - elapsed / fadeDuration;
            lineRenderer.startWidth = beamWidth * fade;
            lineRenderer.endWidth = beamWidth * fade;

            if (material != null)
                material.SetFloat("_BeamReveal", fade);

            yield return null;
        }

        if (material != null)
            Destroy(material);

        Destroy(gameObject);
    }
}
