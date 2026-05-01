using UnityEngine;

public class WeaponShooter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Shooting")]
    [SerializeField] private float damage = 10f;
    [SerializeField] private float fireRate = 0.3f;
    [SerializeField] private float shootDistance = 100f;
    [SerializeField] private float aimPriorityDuration = 0.2f;
    [SerializeField] private LayerMask hitLayers;

    private float nextFireTime;

    public void TryShoot()
    {
        if (Time.time < nextFireTime)
            return;

        nextFireTime = Time.time + fireRate;
        Shoot();
    }

    private void Shoot()
    {
        Vector3 lookDirection = playerCamera.transform.forward;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.01f)
        {
            lookDirection.Normalize();
            playerMovement.OverrideRotationFromAim(lookDirection, aimPriorityDuration);
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, shootDistance, hitLayers))
        {
            if (hit.collider.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(damage);
            }

            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.red, 1f);
            Debug.Log("He golpeado: " + hit.collider.name);
        }
        else
        {
            Debug.DrawRay(ray.origin, ray.direction * shootDistance, Color.green, 1f);
            Debug.Log("No he golpeado nada");
        }
    }
}
