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

        if (weaponHolder.childCount == 0)
            return;

        currentWeapon = weaponHolder.GetChild(0).GetComponent<WeaponShooter>();
    }

    private void HandleCombatInput()
    {
        if (Input.GetMouseButtonDown(0) && currentWeapon != null)
        {
            currentWeapon.TryShoot();
        }
    }
}
