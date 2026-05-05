using UnityEngine;

public class ProjectileTracerVFX : MonoBehaviour
{
    [SerializeField] private float defaultSpeed = 60f;
    [SerializeField] private float settleLifetime = 0.15f;

    private Vector3 targetPosition;
    private float moveSpeed;
    private float destroyTime = -1f;
    private bool isTravelling;

    public void Play(Vector3 startPosition, Vector3 endPosition, float speed)
    {
        transform.position = startPosition;
        targetPosition = endPosition;
        moveSpeed = speed > 0f ? speed : defaultSpeed;
        destroyTime = -1f;
        isTravelling = true;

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
                Destroy(gameObject);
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
        }
    }
}
