using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private Transform weaponHolder;

    private WeaponShooter currentWeapon;

    private void Awake()
    {
        SetupCurrentWeapon();
    }

    private void Update()
    {
        HandleCombatInput();
    }

    private void SetupCurrentWeapon()
    {
        if (weaponHolder == null)
            return;

        currentWeapon = weaponHolder.GetComponentInChildren<WeaponShooter>();
    }

    private void HandleCombatInput()
    {
        if (currentWeapon == null)
            return;

        currentWeapon.SetAiming(Input.GetMouseButton(1));

        if (Input.GetMouseButtonDown(0))
        {
            currentWeapon.TryShoot();
        }
    }
}
