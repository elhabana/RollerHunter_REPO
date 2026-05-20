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

            UpgradeOption option = pool.Count > 0
                ? TakeRandomOption(pool)
                : BuildFallbackOption();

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
        List<UpgradeOption> pool = new List<UpgradeOption>(6);

        if (weaponShooter != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Municion pesada",
                Description = "+12% dano",
                Apply = () => weaponShooter.ApplyDamageMultiplier(1.12f)
            });
            pool.Add(new UpgradeOption
            {
                Title = "Gatillo rapido",
                Description = "+10% cadencia",
                Apply = () => weaponShooter.ApplyFireRateMultiplier(0.9f)
            });
            pool.Add(new UpgradeOption
            {
                Title = "Enfoque",
                Description = "+8% autoapuntado y +4% dano",
                Apply = () =>
                {
                    weaponShooter.ApplyAutoAimRangeMultiplier(1.08f);
                    weaponShooter.ApplyDamageMultiplier(1.04f);
                }
            });
        }

        if (playerMovement != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Patines ligeros",
                Description = "+8% velocidad",
                Apply = () => playerMovement.ApplyMoveSpeedMultiplier(1.08f)
            });
        }

        if (playerDash != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Dash explosivo",
                Description = "+12% impulso, -10% recarga",
                Apply = () => playerDash.ApplyDashUpgrade(1.12f, 0.9f, 1.05f)
            });
        }

        if (playerHealth != null)
        {
            pool.Add(new UpgradeOption
            {
                Title = "Blindaje",
                Description = "+15 vida maxima y cura",
                Apply = () => playerHealth.ApplyMaxHealthBonus(15f, true)
            });
        }

        return pool;
    }

    private UpgradeOption TakeRandomOption(List<UpgradeOption> pool)
    {
        int index = UnityEngine.Random.Range(0, pool.Count);
        UpgradeOption option = pool[index];
        pool.RemoveAt(index);
        return option;
    }

    private UpgradeOption BuildFallbackOption()
    {
        return new UpgradeOption
        {
            Title = "Ajuste tactico",
            Description = "Los enemigos escalan suavemente",
            Apply = () => { }
        };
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
