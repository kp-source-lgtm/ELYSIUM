using System.Collections;
using UnityEngine;

public class RangedEnemy : EnemyBase
{
    [Header("Shooting")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform muzzle;

    [Header("Animation")]
    [SerializeField] private RangedEnemyAnimation rangedAnimation;

    protected override bool IsReady =>
        base.IsReady && muzzle != null && projectilePrefab != null;

    protected override Vector3 LineOfSightOrigin =>
        muzzle != null ? muzzle.position : transform.position;

    protected override void Awake()
    {
        base.Awake();

        if (rangedAnimation == null)
            rangedAnimation = GetComponent<RangedEnemyAnimation>();
    }

    public void ShowReady(Transform target)
    {
        FaceTarget(target);

        if (attackGlare != null)
            attackGlare.SetProgress(1f);
    }

    public void FireAt(Transform target, float delay)
    {
        if (projectilePrefab == null || muzzle == null || target == null)
            return;

        FaceTarget(target);
        HideAttackGlare();

        if (rangedAnimation != null)
            rangedAnimation.PlayAttack();

        Vector3 direction = target.position - muzzle.position;
        direction = direction.sqrMagnitude < 0.0001f ? muzzle.forward : direction.normalized;

        EnemyLaser beam = projectilePrefab.GetComponent<EnemyLaser>();

        if (beam != null)
        {
            Instantiate(beam).Initialize(muzzle.position, direction, GetComponent<Health>(), delay);
            return;
        }

        GameObject projectileObject = Instantiate(projectilePrefab, muzzle.position, Quaternion.LookRotation(direction));
        EnemyProjectile projectile = projectileObject.GetComponent<EnemyProjectile>();

        if (projectile != null)
            projectile.Initialize(direction);
    }

    private void FaceTarget(Transform target)
    {
        if (target == null)
            return;

        Vector3 facing = target.position - transform.position;
        facing.y = 0f;

        if (facing.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(facing);
    }

    protected override void PerformAttack()
    {
        if (projectilePrefab == null || muzzle == null || player == null)
            return;

        if (rangedAnimation != null)
            rangedAnimation.PlayAttack();

        Vector3 direction = player.position - muzzle.position;

        if (direction.sqrMagnitude < 0.0001f)
            direction = muzzle.forward;
        else
            direction.Normalize();

        EnemyLaser beam = projectilePrefab.GetComponent<EnemyLaser>();

        if (beam != null)
        {
            EnemyLaser laser = Instantiate(beam);

            laser.Initialize(
                muzzle.position,
                direction,
                GetComponent<Health>()
            );

            StartCoroutine(HoldGlare(laser.FireDelay));
            return;
        }

        GameObject projectileObject = Instantiate(
            projectilePrefab,
            muzzle.position,
            Quaternion.LookRotation(direction)
        );

        EnemyProjectile projectile =
            projectileObject.GetComponent<EnemyProjectile>();

        if (projectile != null)
        {
            projectile.Initialize(direction);
        }
        else
        {
            Debug.LogError(
                "The projectile prefab is missing EnemyProjectile.",
                projectileObject
            );
        }
    }

    private IEnumerator HoldGlare(float duration)
    {
        if (attackGlare == null)
            yield break;

        attackGlare.SetProgress(1f);

        yield return new WaitForSeconds(duration);

        HideAttackGlare();
    }

    protected override void OnDrawGizmosSelected()
    {
        if (muzzle == null)
            return;

        base.OnDrawGizmosSelected();
    }
}