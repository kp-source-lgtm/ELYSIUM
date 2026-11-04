using System.Collections;
using UnityEngine;

// A stage's elite enemy. Added at spawn time by StageDirector: makes the enemy bigger and tougher,
// speeds up its attacks (EnemyBase.MakeSuper, plus each type's own trick), and gives it a pulsing
// amber glow so it reads as a threat from across the arena.
public class SuperEnemy : MonoBehaviour
{
    private const float ScaleMultiplier = 2.1f;
    private const float HealthMultiplier = 3f;
    private static readonly Color GlowColor = new Color(1f, 0.42f, 0.08f, 1f);
    private static readonly Color BodyTint = new Color(1.5f, 0.78f, 0.5f, 1f);

    private Health health;
    private Light glow;
    private float fade = 1f;

    public static SuperEnemy Apply(GameObject enemy)
    {
        if (enemy == null)
            return null;

        SuperEnemy existing = enemy.GetComponent<SuperEnemy>();
        if (existing != null)
            return existing;

        return enemy.AddComponent<SuperEnemy>();
    }

    private void Awake()
    {
        transform.localScale *= ScaleMultiplier;

        health = GetComponent<Health>();
        if (health != null)
            health.ScaleMaximumHealth(HealthMultiplier);

        foreach (EnemyBase brain in GetComponentsInChildren<EnemyBase>())
            brain.MakeSuper();

        TintBody();
        BuildGlow();
    }

    private void TintBody()
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();

        foreach (Renderer body in GetComponentsInChildren<Renderer>())
        {
            if (!(body is MeshRenderer) && !(body is SkinnedMeshRenderer))
                continue;

            if (body.sharedMaterial == null || !body.sharedMaterial.HasProperty("_Color"))
                continue;

            body.GetPropertyBlock(block);
            block.SetColor("_Color", BodyTint);
            body.SetPropertyBlock(block);
        }
    }

    private void BuildGlow()
    {
        GameObject lightObject = new GameObject("Super Glow");
        lightObject.transform.SetParent(transform, false);
        lightObject.transform.localPosition = Vector3.up * 1.2f;

        glow = lightObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = GlowColor;
        glow.range = 5f;
        glow.intensity = 2.5f;
        glow.shadows = LightShadows.None;
    }

    private void Update()
    {
        bool dead = health != null && health.IsDead;
        if (dead)
            fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime * 2f);

        // Stepped pulse (12 fps) to match the rest of the game's animation.
        float t = BossAttackFx.Stepped(Time.time, 12f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f);

        if (glow != null)
            glow.intensity = (1.8f + pulse * 1.6f) * fade;
    }

    // Warning on the floor before a super enemy arrives: a filling disc and a fast-spinning ring.
    public static IEnumerator Telegraph(Vector3 position, float duration)
    {
        Mesh discMesh = BossAttackFx.CreateDiscMesh(40);
        Mesh telegraphRing = BossAttackFx.CreateRingMesh(48, 0.88f);
        Material discMaterial = BossAttackFx.CreateMaterial(new Color(1f, 0.3f, 0.06f, 0.35f), 3004);
        Material edgeMaterial = BossAttackFx.CreateMaterial(new Color(1f, 0.62f, 0.22f, 0.95f), 3005);

        GameObject root = new GameObject("Super Enemy Telegraph");
        root.transform.position = position + Vector3.up * 0.04f;
        Transform disc = BossAttackFx.CreateMeshObject("Fill", root.transform, discMesh, discMaterial).transform;
        Transform edge = BossAttackFx.CreateMeshObject("Edge", root.transform, telegraphRing, edgeMaterial).transform;
        edge.localScale = Vector3.one * 1.8f;

        FixedCameraFollow cameraFollow = Object.FindFirstObjectByType<FixedCameraFollow>();
        if (cameraFollow != null)
            cameraFollow.Shake(duration, 0.05f);

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;
            float stepped = BossAttackFx.Stepped(elapsed, 12f);
            disc.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.8f, progress);
            edge.localRotation = Quaternion.Euler(0f, stepped * 360f, 0f);
            edgeMaterial.color = new Color(1f, 0.62f, 0.22f, Mathf.Floor(stepped * 8f) % 2f == 0f ? 0.95f : 0.45f);
            yield return null;
        }

        if (cameraFollow != null)
            cameraFollow.Shake(0.25f, 0.3f);

        Object.Destroy(root);
        Object.Destroy(discMesh);
        Object.Destroy(telegraphRing);
        Object.Destroy(discMaterial);
        Object.Destroy(edgeMaterial);
    }
}
