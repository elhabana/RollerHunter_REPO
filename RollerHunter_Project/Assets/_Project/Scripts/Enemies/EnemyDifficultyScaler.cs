using System.Collections.Generic;
using UnityEngine;

public class EnemyDifficultyScaler : MonoBehaviour
{
    public static EnemyDifficultyScaler Instance { get; private set; }

    [Header("Scaling Per Player Upgrade")]
    [SerializeField] private float healthIncreasePerUpgrade = 0.025f;
    [SerializeField] private float damageIncreasePerUpgrade = 0.015f;
    [SerializeField] private float speedIncreasePerUpgrade = 0.01f;
    [SerializeField] private float attackRateIncreasePerUpgrade = 0.005f;

    public float HealthMultiplier { get; private set; } = 1f;
    public float DamageMultiplier { get; private set; } = 1f;
    public float SpeedMultiplier { get; private set; } = 1f;
    public float AttackCooldownMultiplier { get; private set; } = 1f;

    private readonly List<EnemyChase> activeChases = new List<EnemyChase>(64);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ApplyUpgradeScaling()
    {
        HealthMultiplier *= 1f + Mathf.Max(0f, healthIncreasePerUpgrade);
        DamageMultiplier *= 1f + Mathf.Max(0f, damageIncreasePerUpgrade);
        SpeedMultiplier *= 1f + Mathf.Max(0f, speedIncreasePerUpgrade);
        AttackCooldownMultiplier *= 1f - Mathf.Clamp01(attackRateIncreasePerUpgrade);
        ApplyToAliveEnemies();
    }

    public void ApplyToEnemy(GameObject enemyObject)
    {
        if (enemyObject == null)
            return;

        EnemyHealth[] healthComponents = enemyObject.GetComponentsInChildren<EnemyHealth>(true);
        for (int i = 0; i < healthComponents.Length; i++)
        {
            healthComponents[i].ApplyDifficultyHealthMultiplier(HealthMultiplier);
        }

        EnemyMeleeAttack[] attackComponents = enemyObject.GetComponentsInChildren<EnemyMeleeAttack>(true);
        for (int i = 0; i < attackComponents.Length; i++)
        {
            attackComponents[i].ApplyDifficultyMultipliers(DamageMultiplier, AttackCooldownMultiplier);
        }

        EnemyChase[] chaseComponents = enemyObject.GetComponentsInChildren<EnemyChase>(true);
        for (int i = 0; i < chaseComponents.Length; i++)
        {
            chaseComponents[i].ApplySpeedMultiplier(SpeedMultiplier);
        }
    }

    private void ApplyToAliveEnemies()
    {
        EnemyChase.GetActiveChases(activeChases);

        for (int i = 0; i < activeChases.Count; i++)
        {
            EnemyChase chase = activeChases[i];

            if (chase == null)
                continue;

            GameObject enemyObject = chase.transform.root != null ? chase.transform.root.gameObject : chase.gameObject;
            ApplyToEnemy(enemyObject);
        }
    }
}
