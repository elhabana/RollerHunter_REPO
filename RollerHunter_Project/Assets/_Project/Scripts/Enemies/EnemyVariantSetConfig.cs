using UnityEngine;

[CreateAssetMenu(fileName = "EnemyVariantSetConfig", menuName = "Roller Hunter/Configs/Enemy Variant Set Config")]
public class EnemyVariantSetConfig : ScriptableObject
{
    public EnemyVariantSpawnConfig[] enemyVariants;
    [Range(0f, 1f)] public float commonVariantMinimumShare = 0.45f;

    private void OnValidate()
    {
        commonVariantMinimumShare = Mathf.Clamp01(commonVariantMinimumShare);

        if (enemyVariants == null)
            return;

        for (int i = 0; i < enemyVariants.Length; i++)
        {
            enemyVariants[i]?.Normalize();
        }
    }
}
