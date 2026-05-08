using System;
using UnityEngine;

public class ProjectileTracerVFX : MonoBehaviour
{
    [SerializeField] private float defaultSpeed = 60f;
    [SerializeField] private float settleLifetime = 0.15f;

    private Action onArrived;
    private Vector3 targetPosition;
    private float moveSpeed;
    private float destroyTime = -1f;
    private bool isTravelling;
    private PooledInstance pooledInstance;

    private void Awake()
    {
        pooledInstance = GetComponent<PooledInstance>();
    }

    public void Play(Vector3 startPosition, Vector3 endPosition, float speed, Action arrivalCallback = null)
    {
        if (pooledInstance == null)
        {
            pooledInstance = GetComponent<PooledInstance>();
        }

        pooledInstance?.CancelScheduledRelease();
        transform.position = startPosition;
        targetPosition = endPosition;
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

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        if ((transform.position - targetPosition).sqrMagnitude <= 0.0001f)
        {
            isTravelling = false;
            destroyTime = Time.time + settleLifetime;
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
