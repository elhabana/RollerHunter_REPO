using UnityEngine;

public partial class WeaponShooter
{
    private void Shoot()
    {
        if (playerCamera == null || playerMovement == null)
            return;

        ShotFeedbackData shotData;

        if (isAiming && currentAimTarget != null && IsTargetStillValid(currentAimTarget))
        {
            Vector3 aimPoint = GetAimPoint(currentAimTarget);
            Vector3 aimDirection = (aimPoint - playerCamera.transform.position).normalized;
            float aimDistance = Vector3.Distance(playerCamera.transform.position, aimPoint);

            if (Physics.Raycast(
                playerCamera.transform.position,
                aimDirection,
                out RaycastHit aimedHit,
                aimDistance,
                hitLayers,
                QueryTriggerInteraction.Ignore))
            {
                Transform targetRoot = ResolveTargetRoot(aimedHit.collider);
                shotData = BuildShotFeedbackData(
                    aimedHit.point,
                    (aimedHit.point - ResolveShotOrigin()).normalized,
                    aimedHit.normal,
                    true,
                    targetRoot,
                    aimedHit.collider
                );
                NotifyShot(shotData);
                DrawDebugShot(playerCamera.transform.position, aimDirection, aimedHit.distance, Color.red);
            }
            else
            {
                Vector3 shotDirection = (aimPoint - ResolveShotOrigin()).normalized;
                shotData = BuildShotFeedbackData(
                    aimPoint,
                    shotDirection,
                    -shotDirection,
                    true,
                    currentAimTarget,
                    null
                );
                NotifyShot(shotData);
                DrawDebugShot(playerCamera.transform.position, aimDirection, aimDistance, Color.yellow);
            }

            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 lookDirection = playerCamera.transform.forward;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.01f)
        {
            lookDirection.Normalize();
            playerMovement.OverrideRotationFromAim(lookDirection, aimPriorityDuration);
        }

        if (Physics.Raycast(ray, out RaycastHit hit, shootDistance, hitLayers, QueryTriggerInteraction.Ignore))
        {
            shotData = BuildShotFeedbackData(
                hit.point,
                (hit.point - ResolveShotOrigin()).normalized,
                hit.normal,
                true,
                ResolveTargetRoot(hit.collider),
                hit.collider
            );
            NotifyShot(shotData);
            DrawDebugShot(ray.origin, ray.direction, hit.distance, Color.red);
        }
        else
        {
            Vector3 missPoint = ray.origin + ray.direction * shootDistance;
            Vector3 shotDirection = (missPoint - ResolveShotOrigin()).normalized;
            shotData = BuildShotFeedbackData(
                missPoint,
                shotDirection,
                -shotDirection,
                false,
                null,
                null
            );
            NotifyShot(shotData);
            DrawDebugShot(ray.origin, ray.direction, shootDistance, Color.green);
        }
    }

    private Transform ResolveTargetRoot(Collider sourceCollider)
    {
        IDamageable damageable = ResolveDamageable(sourceCollider);

        if (damageable is MonoBehaviour behaviour)
        {
            return behaviour.transform;
        }

        return sourceCollider.transform.root;
    }

    private ShotFeedbackData BuildShotFeedbackData(
        Vector3 endPoint,
        Vector3 shotDirection,
        Vector3 surfaceNormal,
        bool hasHit,
        Transform targetRoot,
        Collider hitCollider)
    {
        Vector3 origin = ResolveShotOrigin();
        Vector3 finalDirection = shotDirection.sqrMagnitude > 0.001f
            ? shotDirection.normalized
            : (endPoint - origin).normalized;

        return new ShotFeedbackData
        {
            Origin = origin,
            EndPoint = endPoint,
            Direction = finalDirection,
            SurfaceNormal = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : -finalDirection,
            TargetRoot = targetRoot,
            HitCollider = hitCollider,
            ImpactFollowTarget = hitCollider != null ? hitCollider.transform : targetRoot,
            ImpactFollowLocalPoint = hitCollider != null
                ? hitCollider.transform.InverseTransformPoint(endPoint)
                : (targetRoot != null ? targetRoot.InverseTransformPoint(endPoint) : Vector3.zero),
            HasHit = hasHit
        };
    }

    private void NotifyShot(ShotFeedbackData shotData)
    {
        OnShotFired?.Invoke(shotData);

        if (shotData.HasHit)
        {
            OnShotHit?.Invoke(shotData);
        }
        else
        {
            OnShotMiss?.Invoke(shotData);
        }

        ApplyRecoil(shotData.Direction);
    }

    private Vector3 ResolveShotOrigin()
    {
        return firePoint != null ? firePoint.position : transform.position;
    }

    private void ApplyRecoil(Vector3 shotDirection)
    {
        if (playerMovement == null || recoilImpulse <= 0f)
            return;

        Vector3 recoilDirection = -shotDirection;
        recoilDirection.y = 0f;

        if (recoilDirection.sqrMagnitude < 0.001f)
            return;

        playerMovement.ApplyPlanarImpulse(recoilDirection.normalized * recoilImpulse);
    }

    private void DrawDebugShot(Vector3 origin, Vector3 direction, float distance, Color color)
    {
        if (!showDebugShots)
            return;

        Debug.DrawRay(origin, direction * distance, color, 1f);
    }
}
