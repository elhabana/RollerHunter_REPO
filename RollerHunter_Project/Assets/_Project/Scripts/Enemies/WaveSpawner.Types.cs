using UnityEngine;

public partial class WaveSpawner
{
    public struct EnemySpawnData
    {
        public GameObject EnemyInstance;
        public SpawnPoint SpawnPoint;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    [System.Serializable]
    public class Wave
    {
        public string waveName;
        [Min(1)] public int waveNumber = 1;
        public GameObject enemyPrefab;
        public EnemyVariantSpawnConfig[] enemyVariants;
        [Range(0f, 1f)] public float commonVariantMinimumShare = 0.45f;
        public int enemyCount = 5;
        public float timeBetweenSpawns = 0.5f;
        public AudioClip musicClip;

        public GameObject SelectEnemyPrefabForSpawn()
        {
            if (enemyVariants == null || enemyVariants.Length == 0)
                return enemyPrefab;

            int resolvedWaveNumber = Mathf.Max(1, waveNumber);
            float totalWeight = 0f;
            int commonVariantIndex = -1;
            float commonWeight = 0f;

            for (int i = 0; i < enemyVariants.Length; i++)
            {
                EnemyVariantSpawnConfig variant = enemyVariants[i];
                float weight = variant != null ? variant.GetWeightForWave(resolvedWaveNumber) : 0f;

                if (weight <= 0f)
                    continue;

                if (commonVariantIndex < 0)
                {
                    commonVariantIndex = i;
                    commonWeight = weight;
                }

                totalWeight += weight;
            }

            if (totalWeight <= 0f)
                return enemyPrefab;

            float minimumCommonShare = Mathf.Clamp01(commonVariantMinimumShare);
            if (commonVariantIndex >= 0 && minimumCommonShare > 0f && commonWeight / totalWeight < minimumCommonShare)
            {
                if (Random.value <= minimumCommonShare)
                    return enemyVariants[commonVariantIndex].prefab;

                return SelectWeightedEnemyPrefab(resolvedWaveNumber, commonVariantIndex);
            }

            return SelectWeightedEnemyPrefab(resolvedWaveNumber, -1);
        }

        private GameObject SelectWeightedEnemyPrefab(int waveNumber, int excludedVariantIndex)
        {
            float totalWeight = 0f;

            for (int i = 0; i < enemyVariants.Length; i++)
            {
                if (i == excludedVariantIndex)
                    continue;

                totalWeight += enemyVariants[i] != null ? enemyVariants[i].GetWeightForWave(waveNumber) : 0f;
            }

            if (totalWeight <= 0f)
                return enemyPrefab;

            float roll = Random.Range(0f, totalWeight);

            for (int i = 0; i < enemyVariants.Length; i++)
            {
                if (i == excludedVariantIndex)
                    continue;

                EnemyVariantSpawnConfig variant = enemyVariants[i];
                float weight = variant != null ? variant.GetWeightForWave(waveNumber) : 0f;

                if (weight <= 0f)
                    continue;

                roll -= weight;

                if (roll <= 0f)
                    return variant.prefab;
            }

            return enemyPrefab;
        }
    }
}
