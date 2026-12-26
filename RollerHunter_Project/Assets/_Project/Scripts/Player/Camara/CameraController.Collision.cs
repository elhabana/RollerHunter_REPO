using UnityEngine;

public partial class CameraController
{
    private void HandleCameraCollision()
    {
        if (cameraTransform == null)
            return;

        float targetDistance = ResolveTargetDistance();

        if (targetDistance < currentDistance)
        {
            float retractionSpeed = isCameraOverlappingGeometry
                ? Mathf.Max(collisionRetractionSpeed, distanceSmoothSpeed)
                : distanceSmoothSpeed;

            currentDistance = Mathf.MoveTowards(
                currentDistance,
                targetDistance,
                retractionSpeed * Time.deltaTime
            );
        }
        else
        {
            currentDistance = Mathf.Lerp(
                currentDistance,
                targetDistance,
                distanceSmoothSpeed * Time.deltaTime
            );
        }

        Vector3 localPosition = cameraTransform.localPosition;
        localPosition.z = -currentDistance;
        cameraTransform.localPosition = localPosition;
    }

    private float ResolveTargetDistance()
    {
        Vector3 pivotPosition = transform.position;
        Vector3 desiredCameraPosition = GetDesiredCameraWorldPosition(defaultDistance);
        Vector3 castVector = desiredCameraPosition - pivotPosition;
        float castDistance = castVector.magnitude;

        if (castDistance <= 0.001f)
        {
            isCameraOverlappingGeometry = false;
            return Mathf.Clamp(defaultDistance, minDistance, defaultDistance);
        }

        Vector3 castDirection = castVector / castDistance;
        float targetDistance = defaultDistance;
        float resolvedMinDistance = minDistance;
        isCameraOverlappingGeometry = false;

        if (Physics.SphereCast(
            pivotPosition,
            collisionRadius,
            castDirection,
            out RaycastHit sphereHit,
            castDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore))
        {
            targetDistance = Mathf.Min(targetDistance, sphereHit.distance - collisionOffset);
        }

        if (useNearClipCollisionCheck && controlledCamera != null)
        {
            Vector3 nearClipHalfExtents = GetNearClipHalfExtents();
            Quaternion cameraRotation = transform.rotation * cameraTransform.localRotation;

            if (Physics.BoxCast(
                pivotPosition,
                nearClipHalfExtents,
                castDirection,
                out RaycastHit boxHit,
                cameraRotation,
                castDistance,
                collisionLayers,
                QueryTriggerInteraction.Ignore))
            {
                targetDistance = Mathf.Min(targetDistance, boxHit.distance - collisionOffset);
            }

            targetDistance = ResolveNearClipOverlaps(
                targetDistance,
                ref resolvedMinDistance,
                nearClipHalfExtents,
                cameraRotation
            );
        }

        return Mathf.Clamp(targetDistance, resolvedMinDistance, defaultDistance);
    }

    private float ResolveNearClipOverlaps(
        float targetDistance,
        ref float resolvedMinDistance,
        Vector3 nearClipHalfExtents,
        Quaternion cameraRotation)
    {
        float resolvedDistance = Mathf.Clamp(targetDistance, 0.01f, defaultDistance);

        for (int step = 0; step < overlapResolutionSteps; step++)
        {
            Vector3 cameraPosition = GetDesiredCameraWorldPosition(resolvedDistance);
            Vector3 nearClipCenter = cameraPosition + (cameraRotation * Vector3.forward * controlledCamera.nearClipPlane);

            int overlapCount = Physics.OverlapBoxNonAlloc(
                nearClipCenter,
                nearClipHalfExtents,
                nearClipOverlapBuffer,
                cameraRotation,
                collisionLayers,
                QueryTriggerInteraction.Ignore
            );

            if (overlapCount == 0)
                break;

            isCameraOverlappingGeometry = true;
            resolvedMinDistance = 0.01f;
            resolvedDistance = Mathf.Max(0.01f, resolvedDistance - Mathf.Max(collisionOffset, 0.05f));
        }

        return resolvedDistance;
    }

    private Vector3 GetDesiredCameraWorldPosition(float distance)
    {
        Vector3 localPosition = cameraTransform.localPosition;
        localPosition.z = -distance;
        return transform.TransformPoint(localPosition);
    }

    private Vector3 GetNearClipHalfExtents()
    {
        float nearClip = controlledCamera.nearClipPlane;
        float halfHeight = Mathf.Tan(controlledCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * nearClip;
        float halfWidth = halfHeight * controlledCamera.aspect;
        float depth = Mathf.Max(nearClipCollisionPadding, 0.01f);

        return new Vector3(
            halfWidth + nearClipCollisionPadding,
            halfHeight + nearClipCollisionPadding,
            depth
        );
    }

    private void CacheControlledCamera()
    {
        if (cameraTransform == null)
        {
            controlledCamera = null;
            return;
        }

        controlledCamera = cameraTransform.GetComponent<Camera>();
    }
}
