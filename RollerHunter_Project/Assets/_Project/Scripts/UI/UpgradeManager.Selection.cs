using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UpgradeManager
{
    private void ConfigureOptions()
    {
        List<UpgradeOption> pool = BuildUpgradePool();

        int targetCount = Mathf.Min(optionButtons.Count, Mathf.Max(1, optionSlotsToShow));

        for (int i = 0; i < targetCount; i++)
        {
            Button button = optionButtons[i];
            TextMeshProUGUI titleLabel = i < optionTitleLabels.Count ? optionTitleLabels[i] : null;
            TextMeshProUGUI valueLabel = i < optionValueLabels.Count ? optionValueLabels[i] : null;
            TextMeshProUGUI buttonLabel = i < optionButtonLabels.Count ? optionButtonLabels[i] : null;

            if (button == null)
                continue;

            UpgradeCategory category = ResolveSlotCategory(i);
            UpgradeOption option = TakeRandomOption(pool, category, out UpgradeOption categoryOption)
                ? categoryOption
                : BuildFallbackOption(category);

            if (titleLabel != null)
            {
                titleLabel.text = option.Title;
            }

            if (valueLabel != null)
            {
                valueLabel.text = option.Description;
            }
            else if (titleLabel != null)
            {
                titleLabel.text = option.Title + "\n" + option.Description;
            }

            button.onClick.RemoveAllListeners();
            UpgradeOption selectedOption = option;
            button.onClick.AddListener(() => SelectUpgrade(selectedOption));
            button.interactable = true;

            if (buttonLabel != null)
            {
                buttonLabel.text = upgradeButtonText;
                buttonLabel.raycastTarget = false;
            }

            if (i < optionRoots.Count && optionRoots[i] != null)
            {
                optionRoots[i].SetActive(true);
            }
            else
            {
                button.gameObject.SetActive(true);
            }
        }

        for (int i = targetCount; i < optionButtons.Count; i++)
        {
            if (i < optionRoots.Count && optionRoots[i] != null)
            {
                optionRoots[i].SetActive(false);
            }
            else if (optionButtons[i] != null)
            {
                optionButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private List<UpgradeOption> BuildUpgradePool()
    {
        List<UpgradeOption> pool = new List<UpgradeOption>(3);

        if (weaponShooter != null)
        {
            pool.Add(new UpgradeOption
            {
                Category = UpgradeCategory.Damage,
                Title = "Damage",
                Description = "+12% damage",
                Apply = () => weaponShooter.ApplyDamageMultiplier(1.12f)
            });
        }

        if (playerHealth != null)
        {
            pool.Add(new UpgradeOption
            {
                Category = UpgradeCategory.Health,
                Title = "Armor",
                Description = "+15 max health and heal",
                Apply = () => playerHealth.ApplyMaxHealthBonus(15f, true)
            });
        }

        if (playerMovement != null)
        {
            pool.Add(new UpgradeOption
            {
                Category = UpgradeCategory.Speed,
                Title = "Speed",
                Description = "+8% speed",
                Apply = () => playerMovement.ApplyMoveSpeedMultiplier(1.08f)
            });
        }

        return pool;
    }

    private UpgradeCategory ResolveSlotCategory(int slotIndex)
    {
        switch (slotIndex % 3)
        {
            case 0:
                return UpgradeCategory.Damage;
            case 1:
                return UpgradeCategory.Health;
            default:
                return UpgradeCategory.Speed;
        }
    }

    private bool TakeRandomOption(List<UpgradeOption> pool, UpgradeCategory category, out UpgradeOption option)
    {
        int matches = 0;

        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i].Category == category)
            {
                matches++;
            }
        }

        if (matches == 0)
        {
            option = default;
            return false;
        }

        int selectedMatch = UnityEngine.Random.Range(0, matches);

        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i].Category != category)
                continue;

            if (selectedMatch == 0)
            {
                option = pool[i];
                pool.RemoveAt(i);
                return true;
            }

            selectedMatch--;
        }

        option = default;
        return false;
    }

    private UpgradeOption BuildFallbackOption(UpgradeCategory category)
    {
        return new UpgradeOption
        {
            Category = category,
            Title = "Upgrade Unavailable",
            Description = ResolveFallbackDescription(category),
            Apply = () => { }
        };
    }

    private string ResolveFallbackDescription(UpgradeCategory category)
    {
        switch (category)
        {
            case UpgradeCategory.Damage:
                return "No damage upgrade available";
            case UpgradeCategory.Health:
                return "No health upgrade available";
            default:
                return "No speed upgrade available";
        }
    }

    private void SelectUpgrade(UpgradeOption option)
    {
        if (selectionMade)
            return;

        option.Apply?.Invoke();
        ApplyEnemyScaling();
        selectionMade = true;
    }

    private void ApplyEnemyScaling()
    {
        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = EnemyDifficultyScaler.Instance;
        }

        if (enemyDifficultyScaler == null)
        {
            enemyDifficultyScaler = gameObject.AddComponent<EnemyDifficultyScaler>();
        }

        enemyDifficultyScaler.ApplyUpgradeScaling();
    }
}
