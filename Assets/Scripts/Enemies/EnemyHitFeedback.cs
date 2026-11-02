using System.Collections.Generic;
using UnityEngine;

public class EnemyHitFeedback : MonoBehaviour
{
    [Header("Flash")]
    [SerializeField] private Color flashColor = new Color(1f, 0.12f, 0.1f);
    [SerializeField] private float flashStrength = 0.85f;
    [SerializeField] private float flashDuration = 0.2f;

    [Header("Shake")]
    [SerializeField] private float shakeDistance = 0.08f;
    [SerializeField] private float shakeDuration = 0.15f;

    [Header("Melee Shake")]
    [SerializeField] private float meleeShakeDistance = 0.22f;
    [SerializeField] private float meleeShakeDuration = 0.3f;
    [SerializeField] private float meleeShakeFrequency = 22f;

    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
    private static readonly int HitFlashColorId = Shader.PropertyToID("_HitFlashColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private readonly List<Renderer> hitFlashRenderers = new List<Renderer>();
    private readonly List<TintSlot> tintSlots = new List<TintSlot>();
    private MaterialPropertyBlock propertyBlock;

    private Transform shakeTarget;
    private Vector3 shakeOffset;
    private Vector3 shakeAppliedPosition;
    private Vector3 shakeDirection;
    private float activeShakeDistance;
    private float activeShakeDuration;
    private bool isShaking;

    private float flashTimer;
    private float shakeTimer;

    private struct TintSlot
    {
        public Renderer renderer;
        public int materialIndex;
        public Color baseColor;
    }

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
        CollectRenderers();
        shakeTarget = FindShakeTarget();
    }

    public void Play(bool killingBlow)
    {
        flashTimer = flashDuration;

        if (killingBlow)
        {
            StopShake();
            return;
        }

        if (!isShaking || shakeDirection == Vector3.zero)
            StartShake(Vector3.zero, shakeDistance, shakeDuration);
    }

    public void Flash()
    {
        flashTimer = flashDuration;
    }

    public void PlayMeleeShake(Vector3 direction)
    {
        direction.y = 0f;
        StartShake(direction.normalized, meleeShakeDistance, meleeShakeDuration);
    }

    private void StartShake(Vector3 direction, float distance, float duration)
    {
        if (shakeTarget == null || duration <= 0f)
            return;

        isShaking = true;
        shakeDirection = direction;
        activeShakeDistance = distance;
        activeShakeDuration = duration;
        shakeTimer = duration;
    }

    private void LateUpdate()
    {
        if (flashTimer > 0f)
        {
            flashTimer = Mathf.Max(flashTimer - Time.deltaTime, 0f);
            SetFlash(flashStrength * flashTimer / flashDuration);
        }

        if (isShaking)
        {
            shakeTimer -= Time.deltaTime;

            if (shakeTimer <= 0f)
            {
                StopShake();
            }
            else
            {
                float falloff = shakeTimer / activeShakeDuration;
                float elapsed = activeShakeDuration - shakeTimer;
                float jitterScale = shakeDirection == Vector3.zero ? 1f : 0.35f;
                Vector2 jitter = Random.insideUnitCircle * jitterScale;
                Vector3 worldOffset = new Vector3(jitter.x, 0f, jitter.y);
                worldOffset += shakeDirection * Mathf.Cos(elapsed * meleeShakeFrequency * Mathf.PI * 2f);
                worldOffset *= activeShakeDistance * falloff;
                Transform parent = shakeTarget.parent;
                ApplyShakeOffset(parent != null ? parent.InverseTransformVector(worldOffset) : worldOffset);
            }
        }
    }

    private void OnDisable()
    {
        SetFlash(0f);
        flashTimer = 0f;
        StopShake();
    }

    private void StopShake()
    {
        if (isShaking && shakeTarget != null)
            ApplyShakeOffset(Vector3.zero);

        isShaking = false;
        shakeTimer = 0f;
        shakeDirection = Vector3.zero;
    }

    private void ApplyShakeOffset(Vector3 offset)
    {
        Vector3 basePosition = shakeTarget.localPosition;

        if (basePosition == shakeAppliedPosition)
            basePosition -= shakeOffset;

        shakeOffset = offset;
        shakeTarget.localPosition = basePosition + offset;
        shakeAppliedPosition = shakeTarget.localPosition;
    }

    private void SetFlash(float amount)
    {
        foreach (Renderer target in hitFlashRenderers)
        {
            if (target == null)
                continue;

            target.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(HitFlashId, amount);
            propertyBlock.SetColor(HitFlashColorId, flashColor);
            target.SetPropertyBlock(propertyBlock);
        }

        foreach (TintSlot slot in tintSlots)
        {
            if (slot.renderer == null)
                continue;

            slot.renderer.GetPropertyBlock(propertyBlock, slot.materialIndex);
            propertyBlock.SetColor(ColorId, Color.Lerp(slot.baseColor, flashColor, amount));
            slot.renderer.SetPropertyBlock(propertyBlock, slot.materialIndex);
        }
    }

    private void CollectRenderers()
    {
        foreach (Renderer candidate in GetComponentsInChildren<Renderer>(true))
        {
            if (!(candidate is MeshRenderer) && !(candidate is SkinnedMeshRenderer))
                continue;

            if (candidate.GetComponentInParent<EnemyAttackGlare>() != null)
                continue;

            Material[] materials = candidate.sharedMaterials;
            bool usesHitFlash = false;

            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null)
                    continue;

                if (material.HasProperty(HitFlashId))
                {
                    usesHitFlash = true;
                }
                else if (material.HasProperty(ColorId))
                {
                    tintSlots.Add(new TintSlot
                    {
                        renderer = candidate,
                        materialIndex = i,
                        baseColor = material.GetColor(ColorId)
                    });
                }
            }

            if (usesHitFlash)
                hitFlashRenderers.Add(candidate);
        }
    }

    private Transform FindShakeTarget()
    {
        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.transform != transform)
            return animator.transform;

        foreach (Renderer candidate in GetComponentsInChildren<Renderer>())
        {
            if ((candidate is MeshRenderer || candidate is SkinnedMeshRenderer) &&
                candidate.enabled &&
                candidate.transform != transform &&
                candidate.GetComponentInParent<EnemyAttackGlare>() == null)
                return candidate.transform;
        }

        return null;
    }
}
