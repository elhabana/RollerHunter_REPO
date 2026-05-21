using UnityEngine;

public partial class WeaponShooter
{
    public bool ApplyDamageFromShot(ShotFeedbackData shotData)
    {
        if (!shotData.HasHit)
            return false;

        if (TryApplyDamage(shotData.HitCollider, shotData))
            return true;

        return ApplyDamageToTargetRoot(shotData.TargetRoot, shotData);
    }

    private bool TryApplyDamage(Collider sourceCollider, ShotFeedbackData shotData)
    {
        IDamageable damageable = ResolveDamageable(sourceCollider);

        if (!CanDamageTarget(damageable))
            return false;

        ApplyDamage(damageable, shotData);
        AlertNearbyEnemiesAfterHit(damageable);

        return true;
    }

    private bool ApplyDamageToTargetRoot(Transform targetRoot, ShotFeedbackData shotData)
    {
        IDamageable damageable = ResolveDamageable(targetRoot);

        if (!CanDamageTarget(damageable))
            return false;

        ApplyDamage(damageable, shotData);
        AlertNearbyEnemiesAfterHit(damageable);
        return true;
    }

    private void ApplyDamage(IDamageable damageable, ShotFeedbackData shotData)
    {
        EnemyHealth enemyHealth = damageable as EnemyHealth;

        if (enemyHealth == null)
        {
            damageable.TakeDamage(damage);
            return;
        }

        Vector3 hitDirection = shotData.Direction.sqrMagnitude > 0.001f
            ? shotData.Direction.normalized
            : (shotData.EndPoint - shotData.Origin).normalized;

        if (hitDirection.sqrMagnitude < 0.001f)
        {
            hitDirection = enemyHealth.transform.forward;
        }

        enemyHealth.TakeDamage(damage, shotData.ResolveImpactPoint(), hitDirection, shotData.Origin);
    }

    private void AlertNearbyEnemiesAfterHit(IDamageable damageable)
    {
        if (playerHealth == null)
            return;

        EnemyChase hitEnemyChase = ResolveEnemyChaseFromDamageable(damageable);

        if (hitEnemyChase == null)
            return;

        EnemyChase.GetActiveChases(nearbyEnemyChasesBuffer);

        for (int i = nearbyEnemyChasesBuffer.Count - 1; i >= 0; i--)
        {
            EnemyChase enemyChase = nearbyEnemyChasesBuffer[i];

            if (enemyChase == null)
            {
                nearbyEnemyChasesBuffer.RemoveAt(i);
                continue;
            }

            Vector3 planarOffset = enemyChase.transform.position - hitEnemyChase.transform.position;
            planarOffset.y = 0f;

            if (planarOffset.sqrMagnitude > nearbyEnemyAlertRadius * nearbyEnemyAlertRadius)
            {
                nearbyEnemyChasesBuffer.RemoveAt(i);
            }
        }

        if (nearbyEnemyChasesBuffer.Count == 0)
            return;

        nearbyEnemyChasesBuffer.Sort((a, b) =>
        {
            float aDistance = (a.transform.position - hitEnemyChase.transform.position).sqrMagnitude;
            float bDistance = (b.transform.position - hitEnemyChase.transform.position).sqrMagnitude;
            return aDistance.CompareTo(bDistance);
        });

        int minAlertCount = Mathf.Max(1, alertedEnemyCountRange.x);
        int maxAlertCount = Mathf.Max(minAlertCount, alertedEnemyCountRange.y);
        int alertCount = Mathf.Clamp(UnityEngine.Random.Range(minAlertCount, maxAlertCount + 1), 1, nearbyEnemyChasesBuffer.Count);

        for (int i = 0; i < alertCount; i++)
        {
            nearbyEnemyChasesBuffer[i].ForceAggroOnPlayer(playerHealth, alertedEnemyChaseDuration);
        }
    }

    private EnemyChase ResolveEnemyChaseFromDamageable(IDamageable damageable)
    {
        Component component = damageable as Component;

        if (component == null)
            return null;

        EnemyChase enemyChase = component.GetComponent<EnemyChase>();

        if (enemyChase != null)
            return enemyChase;

        enemyChase = component.GetComponentInParent<EnemyChase>();

        if (enemyChase != null)
            return enemyChase;

        return component.GetComponentInChildren<EnemyChase>(true);
    }

    private IDamageable ResolveDamageable(Component source)
    {
        if (source == null)
            return null;

        if (source.TryGetComponent<IDamageable>(out var damageable))
        {
            return damageable;
        }

        return source.GetComponentInParent<IDamageable>();
    }

    private bool CanDamageTarget(IDamageable damageable)
    {
        if (damageable == null)
            return false;

        return !(damageable is DefendableBuilding);
    }
}
