using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(HackableEnemy))]
public class RelayPylon : MonoBehaviour
{
    [SerializeField] private Renderer core;
    [SerializeField] private Light glow;
    [SerializeField] private Material disabledMaterial;
    [SerializeField] private Transform spinner;
    [SerializeField] private float spinSpeed = 45f;
    [SerializeField] private float powerDownTime = 1.2f;

    private HackableEnemy hackable;

    public bool IsDisabled { get; private set; }

    public event Action<RelayPylon> Disabled;

    private void Awake()
    {
        hackable = GetComponent<HackableEnemy>();
        hackable.Hacked += OnHacked;
    }

    private void OnDestroy()
    {
        if (hackable != null)
            hackable.Hacked -= OnHacked;
    }

    private void Update()
    {
        if (!IsDisabled && spinner != null)
            spinner.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    private void OnHacked()
    {
        if (IsDisabled)
            return;

        IsDisabled = true;
        Disabled?.Invoke(this);
        StartCoroutine(PowerDown());
    }

    private IEnumerator PowerDown()
    {
        float startIntensity = glow != null ? glow.intensity : 0f;

        for (float t = 0f; t < powerDownTime; t += Time.deltaTime)
        {
            float k = t / powerDownTime;
            if (glow != null)
                glow.intensity = startIntensity * (1f - k) * (UnityEngine.Random.value > 0.3f ? 1f : 0.2f);

            yield return null;
        }

        if (glow != null)
            glow.enabled = false;

        if (core != null && disabledMaterial != null)
            core.sharedMaterial = disabledMaterial;

        Destroy(hackable);
    }

#if UNITY_EDITOR
    public void EditorSetup(Renderer coreRenderer, Light coreLight, Material offMaterial, Transform spinning)
    {
        core = coreRenderer;
        glow = coreLight;
        disabledMaterial = offMaterial;
        spinner = spinning;
    }
#endif
}
