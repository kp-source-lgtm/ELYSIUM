using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class DashElectricEffect : MonoBehaviour
{
    [Header("Attached While Dashing")]
    [SerializeField] private GameObject auraEffect;
    [SerializeField] private float auraScale = 1f;
    [SerializeField] private GameObject vortexEffect;
    [SerializeField] private float vortexScale = 0.35f;
    [SerializeField] private Color vortexTint = new Color(0.35f, 0.85f, 1f, 0.8f);
    [SerializeField] private float vortexSpinSpeed = 1440f;
    [SerializeField] private GameObject trailEffect;
    [SerializeField] private float trailScale = 1f;
    [SerializeField] private Vector3 attachedOffset = new Vector3(0f, -1f, 0f);
    [SerializeField] private float attachedLinger = 0.35f;

    [Header("Bursts")]
    [SerializeField] private GameObject startBurstEffect;
    [SerializeField] private float startBurstScale = 1f;
    [SerializeField] private GameObject endBurstEffect;
    [SerializeField] private float endBurstScale = 0.8f;
    [SerializeField] private GameObject spinSlashEffect;
    [SerializeField] private float spinSlashScale = 0.6f;
    [SerializeField] private int spinSlashCount = 3;
    [SerializeField] private Vector3 burstOffset = Vector3.zero;
    [SerializeField] private float burstLifetime = 1.2f;

    [Header("Light")]
    [SerializeField] private Color lightColor = new Color(0.4f, 0.8f, 1f);
    [SerializeField] private float lightIntensity = 6f;
    [SerializeField] private float lightRange = 5f;
    [SerializeField] private float lightFlickerSpeed = 40f;
    [SerializeField] private float lightFadeTime = 0.2f;

    private PlayerController playerController;
    private readonly List<ParticleSystem> attachedSystems = new List<ParticleSystem>();
    private Transform vortexInstance;
    private Light dashLight;

    private bool wasDashing;
    private float stopTime = float.NegativeInfinity;
    private float lightFadeStart = float.NegativeInfinity;
    private float spinAngle;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();

        CreateAttached(auraEffect, auraScale);
        vortexInstance = CreateAttached(vortexEffect, vortexScale);
        CreateAttached(trailEffect, trailScale);

        if (vortexInstance != null)
            TintVortex(vortexInstance);

        GameObject lightObject = new GameObject("DashLight");
        lightObject.transform.SetParent(transform, false);
        dashLight = lightObject.AddComponent<Light>();
        dashLight.type = LightType.Point;
        dashLight.color = lightColor;
        dashLight.range = lightRange;
        dashLight.intensity = 0f;
        dashLight.shadows = LightShadows.None;
        dashLight.enabled = false;
    }

    private void Start()
    {
        foreach (ParticleSystem system in attachedSystems)
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDisable()
    {
        StopAttached();

        if (dashLight != null)
            dashLight.enabled = false;
    }

    private void Update()
    {
        bool isDashing = playerController.IsDashing;

        if (isDashing && !wasDashing)
            BeginDash();
        else if (!isDashing && wasDashing)
            EndDash();

        wasDashing = isDashing;

        if (vortexInstance != null && (isDashing || Time.time < stopTime + attachedLinger))
        {
            spinAngle = Mathf.Repeat(spinAngle + vortexSpinSpeed * Time.deltaTime, 360f);
            vortexInstance.rotation = Quaternion.Euler(0f, spinAngle, 0f);
        }

        UpdateLight(isDashing);
    }

    private void BeginDash()
    {
        foreach (ParticleSystem system in attachedSystems)
        {
            system.Clear(true);
            system.Play(true);
        }

        SpawnBurst(startBurstEffect, startBurstScale, Quaternion.identity);

        if (spinSlashEffect != null && spinSlashCount > 0)
        {
            float step = 360f / spinSlashCount;
            float offset = Random.Range(0f, step);

            for (int i = 0; i < spinSlashCount; i++)
                SpawnBurst(spinSlashEffect, spinSlashScale, Quaternion.Euler(0f, offset + step * i, 0f), true);
        }

        dashLight.enabled = true;
    }

    private void EndDash()
    {
        StopAttached();
        SpawnBurst(endBurstEffect, endBurstScale, Quaternion.identity);
        lightFadeStart = Time.time;
    }

    private void StopAttached()
    {
        stopTime = Time.time;

        foreach (ParticleSystem system in attachedSystems)
        {
            if (system != null)
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void UpdateLight(bool isDashing)
    {
        if (dashLight == null || !dashLight.enabled)
            return;

        float flicker = Mathf.Lerp(0.45f, 1f, Mathf.PerlinNoise(Time.time * lightFlickerSpeed, 0.37f));

        if (isDashing)
        {
            dashLight.intensity = lightIntensity * flicker;
            return;
        }

        float fade = lightFadeTime > 0f ? 1f - (Time.time - lightFadeStart) / lightFadeTime : 0f;

        if (fade <= 0f)
        {
            dashLight.intensity = 0f;
            dashLight.enabled = false;
            return;
        }

        dashLight.intensity = lightIntensity * flicker * fade;
    }

    private Transform CreateAttached(GameObject prefab, float scale)
    {
        if (prefab == null)
            return null;

        GameObject instance = Instantiate(prefab, transform);
        instance.transform.localPosition = attachedOffset;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one * scale;

        foreach (ParticleSystem system in instance.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        ParticleSystem root = instance.GetComponent<ParticleSystem>();

        if (root != null)
            attachedSystems.Add(root);
        else
            attachedSystems.AddRange(instance.GetComponentsInChildren<ParticleSystem>(true));

        return instance.transform;
    }

    private void TintVortex(Transform vortex)
    {
        foreach (ParticleSystem system in vortex.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = system.main;
            Color original = main.startColor.color;
            Color tinted = vortexTint;
            tinted.a = Mathf.Clamp01(Mathf.Max(original.a, vortexTint.a));
            main.startColor = tinted;
        }
    }

    private void SpawnBurst(GameObject prefab, float scale, Quaternion localRotation, bool followPlayer = false)
    {
        if (prefab == null)
            return;

        Vector3 position = transform.position + transform.rotation * burstOffset;
        Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * localRotation;

        GameObject instance = followPlayer
            ? Instantiate(prefab, position, rotation, transform)
            : Instantiate(prefab, position, rotation);

        instance.transform.localScale = Vector3.one * scale;

        foreach (ParticleSystem system in instance.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        Destroy(instance, burstLifetime);
    }
}
