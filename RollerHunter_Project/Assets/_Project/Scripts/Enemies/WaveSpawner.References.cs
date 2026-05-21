using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

public partial class WaveSpawner
{
    private void ResolveSceneReferences()
    {
        if (buildingObjectiveUI == null)
        {
            buildingObjectiveUI = GetComponentInChildren<UIBuildingObjective>(true) ??
                GetComponentInParent<UIBuildingObjective>() ??
                GameplayReferenceCache.FindFirst<UIBuildingObjective>();
        }

        if (gameOverMenuController == null)
        {
            gameOverMenuController = GetComponentInChildren<GameOverMenuController>(true) ??
                GetComponentInParent<GameOverMenuController>() ??
                GameplayReferenceCache.FindFirst<GameOverMenuController>();
        }

        if (playerHealth == null)
        {
            playerHealth = GetComponentInChildren<PlayerHealth>(true) ??
                GetComponentInParent<PlayerHealth>() ??
                GameplayReferenceCache.GetPlayerHealth();
        }

        if (defendableBuildings == null || defendableBuildings.Length == 0)
        {
            defendableBuildings = GetComponentsInChildren<DefendableBuilding>(true);

            if (defendableBuildings == null || defendableBuildings.Length == 0)
            {
                DefendableBuilding.GetAliveBuildings(aliveBuildingsBuffer);
                defendableBuildings = aliveBuildingsBuffer.ToArray();
            }
        }
    }

    private void ResolveRuntimeReferences()
    {
        if (spawnFeedback == null)
        {
            spawnFeedback = GetComponent<EnemySpawnFeedback>();
        }

        if (musicPlayer == null)
        {
            musicPlayer = GetComponentInChildren<MainMenuMusicPlayer>(true) ??
                GetComponentInParent<MainMenuMusicPlayer>() ??
                GameplayReferenceCache.GetMusicPlayer();
        }

        if (upgradeManager == null)
        {
            upgradeManager = GetComponentInChildren<UpgradeManager>(true) ??
                GetComponentInParent<UpgradeManager>() ??
                GameplayReferenceCache.FindFirst<UpgradeManager>();
        }

        if (upgradeManager == null)
        {
            upgradeManager = gameObject.AddComponent<UpgradeManager>();
        }

        EnsureGameplayHudVisibility();

        if (playerShootFeedbacks == null || playerShootFeedbacks.Length == 0)
        {
            playerShootFeedbacks = FindObjectsByType<PlayerShootFeedback>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        if (playerDamageFeedbacks == null || playerDamageFeedbacks.Length == 0)
        {
            playerDamageFeedbacks = FindObjectsByType<PlayerDamageVFXFeedback>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        UILoading activeLoadingPanel = GameplayReferenceCache.GetLoadingPanel();

        if (loadingPanel == null || loadingPanel.IsPersistentTransitionInstance)
        {
            loadingPanel = ResolveSceneLoadingPanel() ?? activeLoadingPanel ?? loadingPanel;
        }
    }

    private void EnsureGameplayHudVisibility()
    {
        if (gameplayHudVisibility == null)
        {
            gameplayHudVisibility = GetComponent<GameplayHudVisibility>();
        }

        if (gameplayHudVisibility == null)
        {
            gameplayHudVisibility = gameObject.AddComponent<GameplayHudVisibility>();
        }

        gameplayHudVisibility.RefreshTargets();
    }

    private UILoading ResolveSceneLoadingPanel()
    {
        UILoading localLoadingPanel = GetComponentInChildren<UILoading>(true) ??
            GetComponentInParent<UILoading>();

        if (localLoadingPanel != null && !localLoadingPanel.IsPersistentTransitionInstance)
        {
            return localLoadingPanel;
        }

        UILoading[] loadingPanels = FindObjectsByType<UILoading>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        UILoading fallback = null;

        for (int i = 0; i < loadingPanels.Length; i++)
        {
            UILoading candidate = loadingPanels[i];

            if (candidate == null || candidate.IsPersistentTransitionInstance)
                continue;

            if (candidate.HasComicClip)
            {
                return candidate;
            }

            fallback ??= candidate;
        }

        return fallback;
    }

    private void EnsureDefendableBuildingsFromConfig()
    {
        if ((defendableBuildings == null || defendableBuildings.Length == 0) && waveSetConfig != null)
        {
            defendableBuildings = WaveConfigMapper.BuildUniqueBuildingsFromConfig(waveSetConfig);
        }
    }

    private void SubscribeToPlayerDeath()
    {
        if (playerHealth == null)
            return;

        playerHealth.OnDied -= HandlePlayerDied;
        playerHealth.OnDied += HandlePlayerDied;
    }

    private void UnsubscribeFromPlayerDeath()
    {
        if (playerHealth == null)
            return;

        playerHealth.OnDied -= HandlePlayerDied;
    }
}
