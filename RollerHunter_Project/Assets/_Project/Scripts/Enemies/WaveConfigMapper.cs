using System;
using System.Collections.Generic;

public static class WaveConfigMapper
{
    public static DefendableBuilding[] BuildUniqueBuildingsFromConfig(WaveSetConfig config)
    {
        if (config == null || config.defendableBuildings == null)
            return Array.Empty<DefendableBuilding>();

        HashSet<DefendableBuilding> uniqueBuildings = new HashSet<DefendableBuilding>();

        for (int i = 0; i < config.defendableBuildings.Length; i++)
        {
            DefendableBuilding building = config.defendableBuildings[i];

            if (building != null)
            {
                uniqueBuildings.Add(building);
            }
        }

        DefendableBuilding[] result = new DefendableBuilding[uniqueBuildings.Count];
        uniqueBuildings.CopyTo(result);
        return result;
    }
}
