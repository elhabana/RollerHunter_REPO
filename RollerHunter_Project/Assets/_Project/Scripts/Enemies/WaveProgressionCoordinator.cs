using System;

public sealed class WaveProgressionCoordinator
{
    private WaveSpawner.Wave[] waves;
    private int currentWaveIndex;

    public WaveProgressionCoordinator(WaveSpawner.Wave[] waves)
    {
        this.waves = waves;
    }

    public void SetWaves(WaveSpawner.Wave[] waves)
    {
        this.waves = waves;
        currentWaveIndex = 0;
    }

    public bool TryGetNextWave(out WaveSpawner.Wave wave, out int waveIndex, out int waveNumber)
    {
        wave = null;
        waveIndex = -1;
        waveNumber = -1;

        if (waves == null || waves.Length == 0)
            return false;

        for (int i = Math.Max(currentWaveIndex, 0); i < waves.Length; i++)
        {
            WaveSpawner.Wave candidate = waves[i];

            if (candidate == null || candidate.enemyPrefab == null)
                continue;

            wave = candidate;
            waveIndex = i;
            waveNumber = i + 1;
            currentWaveIndex = i + 1;
            return true;
        }

        return false;
    }
}
