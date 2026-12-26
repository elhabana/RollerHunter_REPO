using System.Collections.Generic;
using UnityEngine;

public partial class UpgradeManager
{
    private void ResolveReferences()
    {
        if (playerMovement == null)
        {
            playerMovement = GameplayReferenceCache.FindFirst<PlayerMovement>();
        }

        if (playerDash == null)
        {
            playerDash = GameplayReferenceCache.FindFirst<PlayerDash>();
        }

        if (weaponShooter == null)
        {
            weaponShooter = GameplayReferenceCache.FindFirst<WeaponShooter>();
        }

        if (playerHealth == null)
        {
            playerHealth = GameplayReferenceCache.GetPlayerHealth();
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = EnemyDifficultyScaler.Instance ?? GameplayReferenceCache.FindFirst<EnemyDifficultyScaler>();
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = gameObject.AddComponent<EnemyDifficultyScaler>();
        }

        if (upgradesCameraObject == null)
        {
            upgradesCameraObject = GameplayReferenceCache.FindSceneObjectByName("UpgradesCam");
        }

        if (upgradesMenuRoot == null)
        {
            upgradesMenuRoot = GameplayReferenceCache.FindChildObjectByName(upgradesCameraObject, "UpgradesMenu") ??
                GameplayReferenceCache.FindChildObjectByName(upgradesCameraObject, "Upgrades") ??
                GameplayReferenceCache.FindSceneObjectByName("UpgradesMenu") ??
                GameplayReferenceCache.FindSceneObjectByName("Upgrades") ??
                GameplayReferenceCache.FindSceneObjectByName("UpgradesCanvas");
        }
    }

    private void HideGameplayUiForUpgrades()
    {
        List<GameObject> rootsToHide = CollectGameplayUiRootsToHide();

        hiddenGameplayUiRoots = rootsToHide.ToArray();
        hiddenGameplayUiPreviousActiveStates = new bool[hiddenGameplayUiRoots.Length];

        for (int i = 0; i < hiddenGameplayUiRoots.Length; i++)
        {
            GameObject rootToHide = hiddenGameplayUiRoots[i];

            if (rootToHide == null)
                continue;

            hiddenGameplayUiPreviousActiveStates[i] = rootToHide.activeSelf;
            rootToHide.SetActive(false);
        }
    }

    private void RestoreGameplayUiAfterUpgrades()
    {
        if (hiddenGameplayUiRoots == null || hiddenGameplayUiPreviousActiveStates == null)
            return;

        int count = Mathf.Min(hiddenGameplayUiRoots.Length, hiddenGameplayUiPreviousActiveStates.Length);

        for (int i = 0; i < count; i++)
        {
            GameObject rootToRestore = hiddenGameplayUiRoots[i];

            if (rootToRestore != null)
            {
                rootToRestore.SetActive(hiddenGameplayUiPreviousActiveStates[i]);
            }
        }

        hiddenGameplayUiRoots = null;
        hiddenGameplayUiPreviousActiveStates = null;
    }

    private List<GameObject> CollectGameplayUiRootsToHide()
    {
        List<GameObject> rootsToHide = new List<GameObject>();

        if (gameplayUiRootsToHideDuringUpgrades != null)
        {
            for (int i = 0; i < gameplayUiRootsToHideDuringUpgrades.Length; i++)
            {
                AddGameplayUiRootToHide(rootsToHide, gameplayUiRootsToHideDuringUpgrades[i]);
            }
        }

        UIBuildingObjective buildingObjective = GameplayReferenceCache.FindFirst<UIBuildingObjective>();

        if (buildingObjective != null)
        {
            AddGameplayUiRootToHide(rootsToHide, buildingObjective.RootObject);
        }

        return rootsToHide;
    }

    private void AddGameplayUiRootToHide(List<GameObject> rootsToHide, GameObject candidate)
    {
        if (rootsToHide == null || candidate == null || rootsToHide.Contains(candidate))
            return;

        if (candidate == upgradesCameraObject || candidate == upgradesMenuRoot)
            return;

        Transform candidateTransform = candidate.transform;

        if (transform.IsChildOf(candidateTransform))
            return;

        if (upgradesCameraObject != null && candidateTransform.IsChildOf(upgradesCameraObject.transform))
            return;

        if (upgradesMenuRoot != null && candidateTransform.IsChildOf(upgradesMenuRoot.transform))
            return;

        if (upgradesCameraObject != null && upgradesCameraObject.transform.IsChildOf(candidateTransform))
            return;

        if (upgradesMenuRoot != null && upgradesMenuRoot.transform.IsChildOf(candidateTransform))
            return;

        rootsToHide.Add(candidate);
    }
}
