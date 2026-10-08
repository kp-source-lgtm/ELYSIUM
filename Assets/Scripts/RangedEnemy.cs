using UnityEngine;

public class RangedEnemy : EnemyBase
{
    [Header("Shooting")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Transform muzzle;

    protected override bool IsReady => base.IsReady && muzzle != null && projectilePrefab != null;
    protected override Vector3 LineOfSightOrigin => muzzle != null ? muzzle.position : transform.position;

    protected override void PerformAttack()
    {
        if (projectilePrefab == null || muzzle == null || player == null)
            return;

        Vector3 direction = player.position - muzzle.position;
        if (direction.sqrMagnitude < 0.0001f)
            direction = muzzle.forward;
        else
            direction.Normalize();

        EnemyLaser beam = projectilePrefab.GetComponent<EnemyLaser>();
        if (beam != null)
        {
            Instantiate(beam).Initialize(muzzle.position, direction, GetComponent<Health>());
            return;
        }

        GameObject projectileObject = Instantiate(
            projectilePrefab,
            muzzle.position,
            Quaternion.LookRotation(direction)
        );

        EnemyProjectile projectile = projectileObject.GetComponent<EnemyProjectile>();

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

    protected override void OnDrawGizmosSelected()
    {
        if (muzzle == null)
            return;

        base.OnDrawGizmosSelected();
    }
}
