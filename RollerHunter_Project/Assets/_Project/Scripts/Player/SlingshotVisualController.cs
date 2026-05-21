using UnityEngine;

public class SlingshotVisualController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponShooter weaponShooter;
    [SerializeField] private Transform aimPivot;

    [Header("Aim Rotation")]
    [SerializeField] private float rotationSpeed = 18f;
    [SerializeField] private Vector3 localAimAxis = Vector3.forward;
    [SerializeField] private Vector3 localUpAxis = Vector3.up;
    [SerializeField] private Vector3 rotationOffsetEuler;
    [SerializeField] private bool returnToRestRotation = true;

    private Quaternion restLocalRotation;

    private void Awake()
    {
        if (weaponShooter == null)
        {
            weaponShooter = GetComponent<WeaponShooter>() ?? GetComponentInParent<WeaponShooter>();
        }

        if (aimPivot == null)
        {
            aimPivot = transform;
        }

        restLocalRotation = aimPivot.localRotation;
    }

    private void LateUpdate()
    {
        UpdateAimRotation();
    }

    private void UpdateAimRotation()
    {
        if (aimPivot == null)
            return;

        if (weaponShooter == null || !weaponShooter.IsAiming || !weaponShooter.TryGetCurrentAimPoint(out Vector3 aimPoint))
        {
            if (returnToRestRotation)
            {
                aimPivot.localRotation = Quaternion.Slerp(
                    aimPivot.localRotation,
                    restLocalRotation,
                    rotationSpeed * Time.deltaTime
                );
            }

            return;
        }

        Vector3 direction = aimPoint - aimPivot.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion desiredRotation = Quaternion.LookRotation(direction.normalized, Vector3.up) *
            ResolveAxisCorrection() *
            Quaternion.Euler(rotationOffsetEuler);

        aimPivot.rotation = Quaternion.Slerp(
            aimPivot.rotation,
            desiredRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private Quaternion ResolveAxisCorrection()
    {
        Vector3 aimAxis = localAimAxis.sqrMagnitude > 0.001f ? localAimAxis.normalized : Vector3.forward;
        Vector3 upAxis = localUpAxis.sqrMagnitude > 0.001f ? localUpAxis.normalized : Vector3.up;

        if (Vector3.Cross(aimAxis, upAxis).sqrMagnitude < 0.001f)
        {
            upAxis = Mathf.Abs(Vector3.Dot(aimAxis, Vector3.up)) < 0.95f ? Vector3.up : Vector3.right;
        }

        return Quaternion.Inverse(Quaternion.LookRotation(aimAxis, upAxis));
    }
}
