using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

public partial class WaveSpawner
{
    private const string DefenseSelectionClipAssetPath = "Assets/_Project/Art/Assets/sworddefend.mp3";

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

        ResolveDefenseSelectionAudioReferences();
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

        ResolveDefenseSelectionAudioReferences();
    }

    private void ResolveDefenseSelectionAudioReferences()
    {
#if UNITY_EDITOR
        if (defenseSelectionClip == null)
        {
            defenseSelectionClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(DefenseSelectionClipAssetPath);
        }
#endif

        PreloadDefenseSelectionClip();

        if (defenseSelectionClip == null || defenseSelectionAudioSource != null)
        {
            ConfigureDefenseSelectionAudioSource();
            return;
        }

        defenseSelectionAudioSource = gameObject.AddComponent<AudioSource>();
        ConfigureDefenseSelectionAudioSource();
    }

    private void ConfigureDefenseSelectionAudioSource()
    {
        if (defenseSelectionAudioSource == null)
            return;

        defenseSelectionAudioSource.enabled = true;
        defenseSelectionAudioSource.playOnAwake = false;
        defenseSelectionAudioSource.loop = false;
        defenseSelectionAudioSource.spatialBlend = 0f;
        defenseSelectionAudioSource.volume = 1f;
    }

    private void PreloadDefenseSelectionClip()
    {
        if (defenseSelectionClip == null || defenseSelectionClip.loadType == AudioClipLoadType.Streaming)
            return;

        if (defenseSelectionClip.loadState == AudioDataLoadState.Unloaded)
        {
            defenseSelectionClip.LoadAudioData();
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
