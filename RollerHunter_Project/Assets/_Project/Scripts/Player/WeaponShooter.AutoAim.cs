using UnityEngine;

public partial class WeaponShooter
{
    private void UpdateAimTarget()
    {
        if (!isAiming || playerCamera == null || playerMovement == null)
        {
            currentAimTarget = null;
            nextAutoAimRefreshTime = 0f;
            ClearCameraAutoAim();
            return;
        }

        bool refreshedThisFrame = false;

        if (Time.time >= nextAutoAimRefreshTime)
        {
            nextAutoAimRefreshTime = Time.time + autoAimRefreshInterval;
            currentAimTarget = FindBestAimTarget();
            refreshedThisFrame = true;
        }

        if (currentAimTarget == null)
        {
            ClearCameraAutoAim();
            return;
        }

        if (refreshedThisFrame && !IsTargetStillValid(currentAimTarget))
        {
            currentAimTarget = null;
            ClearCameraAutoAim();
            return;
        }

        UpdateCurrentAimGuidance();
    }

    private void UpdateCurrentAimGuidance()
    {
        if (currentAimTarget == null || playerCamera == null || playerMovement == null)
            return;

        Vector3 aimPoint = GetAimPoint(currentAimTarget);
        float distanceToAimPoint = Vector3.Distance(playerCamera.transform.position, aimPoint);

        if (distanceToAimPoint < autoAimMinDistance)
        {
            currentAimTarget = null;
            ClearCameraAutoAim();
            return;
        }

        Vector3 lookDirection = aimPoint - playerMovement.transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.01f)
        {
            playerMovement.OverrideRotationFromAim(lookDirection.normalized, aimPriorityDuration);
        }

        if (cameraController != null)
        {
            cameraController.SetAutoAimTarget(aimPoint);
        }
    }

    private Transform FindBestAimTarget()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(
            playerMovement.transform.position,
            autoAimRadius,
            autoAimHitsBuffer,
            enemyLayers,
            QueryTriggerInteraction.Ignore
        );

        evaluatedTargets.Clear();
        Transform bestTarget = null;
        float bestScore = float.MaxValue;
        Vector2 viewportCenter = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = autoAimHitsBuffer[i];

            if (hit == null)
                continue;

            Transform rootTarget = ResolveTargetRoot(hit);

            if (rootTarget == null || !evaluatedTargets.Add(rootTarget))
                continue;

            Vector3 aimPoint = GetAimPoint(rootTarget);
            Vector3 viewportPoint = playerCamera.WorldToViewportPoint(aimPoint);

            if (viewportPoint.z <= 0f)
                continue;

            if (viewportPoint.x < 0f || viewportPoint.x > 1f || viewportPoint.y < 0f || viewportPoint.y > 1f)
                continue;

            float distanceToPlayer = Vector3.Distance(playerMovement.transform.position, rootTarget.position);
            if (distanceToPlayer > autoAimRadius)
                continue;

            float distanceToCamera = Vector3.Distance(playerCamera.transform.position, aimPoint);

            if (distanceToCamera > autoAimMaxDistance || distanceToCamera < autoAimMinDistance)
                continue;

            if (!HasLineOfSightToTarget(rootTarget, aimPoint, distanceToCamera))
                continue;

            float centerOffset = Vector2.Distance(
                viewportCenter,
                new Vector2(viewportPoint.x, viewportPoint.y)
            );

            float healthRatio = GetTargetHealthRatio(rootTarget);
            float distanceScore = autoAimRadius > 0.01f
                ? distanceToPlayer / autoAimRadius
                : distanceToPlayer;
            float healthScore = Mathf.Clamp01(healthRatio);
            float score =
                (distanceScore * autoAimDistanceWeight) +
                (healthScore * autoAimLowHealthWeight) +
                (centerOffset * autoAimScreenCenterWeight);

            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = rootTarget;
            }
        }

        return bestTarget;
    }

    private bool IsTargetStillValid(Transform target)
    {
        if (target == null)
            return false;

        EnemyHealth enemyHealth = target.GetComponent<EnemyHealth>();

        if (enemyHealth != null && enemyHealth.IsDead)
            return false;

        float distanceToPlayer = Vector3.Distance(playerMovement.transform.position, target.position);
        if (distanceToPlayer > autoAimRadius)
            return false;

        if (playerCamera == null)
            return true;

        Vector3 aimPoint = GetAimPoint(target);
        float distanceToCamera = Vector3.Distance(playerCamera.transform.position, aimPoint);
        return distanceToCamera >= autoAimMinDistance && HasLineOfSightToTarget(target, aimPoint, distanceToCamera);
    }

    private bool HasLineOfSightToTarget(Transform target, Vector3 aimPoint, float distanceToAimPoint)
    {
        if (!requireAutoAimLineOfSight || target == null || playerCamera == null)
            return true;

        Vector3 origin = playerCamera.transform.position;
        Vector3 direction = aimPoint - origin;

        if (direction.sqrMagnitude < 0.001f)
            return true;

        direction.Normalize();
        int lineOfSightMask = autoAimLineOfSightLayers.value != 0 ? autoAimLineOfSightLayers.value : hitLayers.value;

        if (lineOfSightMask == 0)
        {
            lineOfSightMask = Physics.DefaultRaycastLayers;
        }

        if (!Physics.Raycast(origin, direction, out RaycastHit hit, distanceToAimPoint, lineOfSightMask, QueryTriggerInteraction.Ignore))
            return true;

        return IsColliderPartOfTarget(hit.collider, target);
    }

    private bool IsColliderPartOfTarget(Collider sourceCollider, Transform target)
    {
        if (sourceCollider == null || target == null)
            return false;

        Transform hitTransform = sourceCollider.transform;

        if (hitTransform == target || hitTransform.IsChildOf(target))
            return true;

        Transform resolvedRoot = ResolveTargetRoot(sourceCollider);
        return resolvedRoot == target || (resolvedRoot != null && resolvedRoot.IsChildOf(target));
    }

    private float GetTargetHealthRatio(Transform target)
    {
        if (target == null)
            return 1f;

        EnemyHealth enemyHealth = target.GetComponent<EnemyHealth>();

        if (enemyHealth == null || enemyHealth.MaxHealth <= 0f)
            return 1f;

        return enemyHealth.CurrentHealth / enemyHealth.MaxHealth;
    }

    private Vector3 GetAimPoint(Transform target)
    {
        if (target == null)
            return Vector3.zero;

        if (aimPointCache.TryGetValue(target, out Transform cachedAimPoint))
        {
            if (cachedAimPoint != null)
            {
                return cachedAimPoint.position;
            }

            aimPointCache.Remove(target);
        }

        foreach (Transform child in target.GetComponentsInChildren<Transform>(true))
        {
            if (!child.name.Equals("aimpoint", System.StringComparison.OrdinalIgnoreCase))
                continue;

            aimPointCache[target] = child;
            return child.position;
        }

        if (TryGetVisualAimPoint(target, out Vector3 visualAimPoint))
        {
            return visualAimPoint;
        }

        return target.position;
    }

    private bool TryGetVisualAimPoint(Transform target, out Vector3 aimPoint)
    {
        aimPoint = Vector3.zero;

        if (target == null)
            return false;

        Renderer[] renderers = GetVisualRenderers(target);
        Bounds combinedBounds = default;
        bool hasBounds = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer candidate = renderers[i];

            if (candidate == null || !candidate.enabled)
                continue;

            if (!hasBounds)
            {
                combinedBounds = candidate.bounds;
                hasBounds = true;
                continue;
            }

            combinedBounds.Encapsulate(candidate.bounds);
        }

        if (!hasBounds)
            return false;

        aimPoint = combinedBounds.center + Vector3.up * 0.25f;
        return true;
    }

    private Renderer[] GetVisualRenderers(Transform target)
    {
        if (visualRenderersCache.TryGetValue(target, out Renderer[] cachedRenderers))
        {
            return cachedRenderers;
        }

        Transform visualRoot = FindVisualRoot(target);
        Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(false);
        visualRenderersCache[target] = renderers;
        return renderers;
    }

    private Transform FindVisualRoot(Transform target)
    {
        if (visualRootCache.TryGetValue(target, out Transform cachedVisualRoot) && cachedVisualRoot != null)
        {
            return cachedVisualRoot;
        }

        foreach (Transform child in target.GetComponentsInChildren<Transform>(true))
        {
            if (child.name.Equals("Model", System.StringComparison.OrdinalIgnoreCase))
            {
                visualRootCache[target] = child;
                return child;
            }
        }

        visualRootCache[target] = target;
        return target;
    }

    private void ClearCameraAutoAim()
    {
        if (cameraController != null)
        {
            cameraController.ClearAutoAimTarget();
        }
    }
}
