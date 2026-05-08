using UnityEngine;

[CreateAssetMenu(fileName = "WeaponConfig", menuName = "Roller Hunter/Configs/Weapon Config")]
public class WeaponConfig : ScriptableObject
{
    [Header("Shooting")]
    public float damage = 10f;
    public float fireRate = 0.3f;
    public float shootDistance = 100f;
    public float aimPriorityDuration = 0.2f;
    public float recoilImpulse = 1.5f;

    [Header("Auto Aim")]
    public float autoAimRadius = 20f;
    public float autoAimMaxDistance = 40f;
    public float autoAimMinDistance = 2.5f;
    public float autoAimDistanceWeight = 1f;
    public float autoAimLowHealthWeight = 0.45f;
    public float autoAimScreenCenterWeight = 0.15f;
}
