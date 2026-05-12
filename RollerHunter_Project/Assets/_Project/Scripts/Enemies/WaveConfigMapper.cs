using System;
using System.Collections.Generic;

public static class WaveConfigMapper
{
    public static DefendableBuilding[] BuildUniqueBuildingsFromConfig(WaveSetConfig config)
    {
        if (config == null || config.waves == null)
            return Array.Empty<DefendableBuilding>();

        HashSet<DefendableBuilding> uniqueBuildings = new HashSet<DefendableBuilding>();

        for (int i = 0; i < config.waves.Length; i++)
        {
            DefendableBuilding building = config.waves[i] != null ? config.waves[i].targetBuilding : null;

            if (building != null)
            {
                uniqueBuildings.Add(building);
            }
        }

        DefendableBuilding[] result = new DefendableBuilding[uniqueBuildings.Count];
        uniqueBuildings.CopyTo(result);
        return result;
    }

    public static WaveSpawner.Wave[] BuildWavesFromConfig(WaveSetConfig config)
    {
        if (config == null || config.waves == null)
            return Array.Empty<WaveSpawner.Wave>();

        WaveSpawner.Wave[] convertedWaves = new WaveSpawner.Wave[config.waves.Length];

        for (int i = 0; i < config.waves.Length; i++)
        {
            WaveSetConfig.WaveDefinition definition = config.waves[i];

            if (definition == null)
            {
                convertedWaves[i] = null;
                continue;
            }

            convertedWaves[i] = new WaveSpawner.Wave
            {
                waveName = definition.waveName,
                enemyPrefab = definition.enemyPrefab,
                targetBuilding = definition.targetBuilding,
                enemyCount = definition.enemyCount,
                timeBetweenSpawns = definition.timeBetweenSpawns,
                musicClip = definition.musicClip
            };
        }

        return convertedWaves;
    }
}
