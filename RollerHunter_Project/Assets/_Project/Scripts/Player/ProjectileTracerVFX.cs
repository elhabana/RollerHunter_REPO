using System;
using UnityEngine;

public class ProjectileTracerVFX : MonoBehaviour
{
    [SerializeField] private float defaultSpeed = 60f;
    [SerializeField] private float settleLifetime = 0.15f;

    private Action onArrived;
    private Vector3 targetPosition;
    private Transform followTarget;
    private Vector3 followTargetLocalPoint;
    private float moveSpeed;
    private float destroyTime = -1f;
    private bool isTravelling;
    private PooledInstance pooledInstance;

    private void Awake()
    {
        pooledInstance = GetComponent<PooledInstance>();
    }

    public void Play(
        Vector3 startPosition,
        Vector3 endPosition,
        float speed,
        Action arrivalCallback = null,
        Transform targetFollowTransform = null,
        Vector3 targetFollowLocalPoint = default)
    {
        if (pooledInstance == null)
        {
            pooledInstance = GetComponent<PooledInstance>();
        }

        pooledInstance?.CancelScheduledRelease();
        transform.position = startPosition;
        targetPosition = endPosition;
        followTarget = targetFollowTransform;
        followTargetLocalPoint = targetFollowLocalPoint;
        moveSpeed = speed > 0f ? speed : defaultSpeed;
        destroyTime = -1f;
        isTravelling = true;
        onArrived = arrivalCallback;

        Vector3 direction = endPosition - startPosition;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }
    }

    private void Update()
    {
        if (!isTravelling)
        {
            if (destroyTime > 0f && Time.time >= destroyTime)
            {
                ReleaseOrDestroy();
            }

            return;
        }

        if (followTarget != null)
        {
            targetPosition = followTarget.TransformPoint(followTargetLocalPoint);
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        Vector3 direction = targetPosition - transform.position;
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        if ((transform.position - targetPosition).sqrMagnitude <= 0.0001f)
        {
            isTravelling = false;
            destroyTime = Time.time + settleLifetime;
            followTarget = null;
            onArrived?.Invoke();
            onArrived = null;
        }
    }

    private void ReleaseOrDestroy()
    {
        destroyTime = -1f;

        if (pooledInstance != null)
        {
            pooledInstance.ReleaseNow();
            return;
        }

        Destroy(gameObject);
    }
}
