using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class UIBuildingObjective
{
    private void ResolveHealthSlots()
    {
        if (healthSlots != null && healthSlots.Length > 0)
        {
            InitializeHealthSlots();
            return;
        }

        Transform searchRoot = root != null ? root.transform : transform;
        Slider[] sliders = searchRoot.GetComponentsInChildren<Slider>(true);

        if (sliders.Length == 0 && healthSlider != null)
        {
            sliders = new[] { healthSlider };
        }

        int slotCount = Mathf.Max(1, sliders.Length);
        healthSlots = new BuildingHealthSlot[slotCount];

        for (int i = 0; i < healthSlots.Length; i++)
        {
            Slider slider = i < sliders.Length ? sliders[i] : healthSlider;
            GameObject slotRoot = slider != null && slider.transform.parent != null
                ? slider.transform.parent.gameObject
                : gameObject;

            healthSlots[i] = new BuildingHealthSlot
            {
                root = slotRoot,
                healthSlider = slider,
                buildingNameText = FindSlotText(slotRoot, i),
                buildingNameKey = ResolveSlotBuildingNameKey(slotRoot)
            };
        }

        InitializeHealthSlots();
    }

    private TMP_Text FindSlotText(GameObject slotRoot, int slotIndex)
    {
        TMP_Text slotText = slotRoot != null ? slotRoot.GetComponentInChildren<TMP_Text>(true) : null;

        if (slotText != null)
            return slotText;

        if (slotIndex == 0)
            return buildingNameText;

        return null;
    }

    private void InitializeHealthSlots()
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            if (slot.root == null && slot.healthSlider != null)
            {
                slot.root = slot.healthSlider.transform.parent != null
                    ? slot.healthSlider.transform.parent.gameObject
                    : slot.healthSlider.gameObject;
            }

            if (slot.buildingNameText == null && slot.root != null)
            {
                slot.buildingNameText = slot.root.GetComponentInChildren<TMP_Text>(true);
            }

            if (slot.healthSlider == null && slot.root != null)
            {
                slot.healthSlider = slot.root.GetComponentInChildren<Slider>(true);
            }

            if (string.IsNullOrEmpty(slot.buildingNameKey))
            {
                slot.buildingNameKey = ResolveSlotBuildingNameKey(slot.root);
            }

            if (slot.root != null)
            {
                slot.canvasGroup = slot.root.GetComponent<CanvasGroup>();

                if (slot.canvasGroup == null)
                {
                    slot.canvasGroup = slot.root.AddComponent<CanvasGroup>();
                }
            }

            SetSlotVisible(slot, slot.building != null);
        }
    }

    private void AssignBuildingsToSlots(IReadOnlyList<DefendableBuilding> buildings)
    {
        List<DefendableBuilding> assignedBuildings = new List<DefendableBuilding>(healthSlots.Length);

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            DefendableBuilding matchedBuilding = FindBuildingForSlot(slot, buildings, assignedBuildings);

            if (matchedBuilding == null && buildings != null && i < buildings.Count && !assignedBuildings.Contains(buildings[i]))
            {
                matchedBuilding = buildings[i];
            }

            slot.building = matchedBuilding;

            if (slot.building != null && !assignedBuildings.Contains(slot.building))
            {
                assignedBuildings.Add(slot.building);
            }

            slot.hasBeenRevealed = slot.building != null;
            SetSlotVisible(slot, slot.hasBeenRevealed);
        }
    }

    private void RevealAssignedSlots()
    {
        bool hasVisibleSlot = false;

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            bool visible = slot.building != null;
            slot.hasBeenRevealed = visible;
            SetSlotVisible(slot, visible);
            hasVisibleSlot |= visible;
        }

        SetVisible(hasVisibleSlot);
    }

    private BuildingHealthSlot GetSlotForBuilding(DefendableBuilding building)
    {
        if (building == null)
            return null;

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot != null && slot.building == building)
            {
                return slot;
            }
        }

        string buildingKey = GetBuildingNameKey(building);

        if (!string.IsNullOrEmpty(buildingKey))
        {
            for (int i = 0; i < healthSlots.Length; i++)
            {
                BuildingHealthSlot slot = healthSlots[i];

                if (slot != null && slot.buildingNameKey == buildingKey)
                {
                    slot.building = building;
                    return slot;
                }
            }
        }

        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot != null && slot.building == null)
            {
                slot.building = building;
                return slot;
            }
        }

        return healthSlots.Length > 0 ? healthSlots[0] : null;
    }

    private void RefreshAllSlots()
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            RefreshSlot(healthSlots[i]);
        }
    }

    private void RefreshSlot(BuildingHealthSlot slot)
    {
        if (slot == null)
            return;

        if (slot.buildingNameText != null)
        {
            slot.buildingNameText.text = slot.building != null ? ResolveDisplayBuildingName(slot.building) : string.Empty;
        }

        if (slot.healthSlider == null)
            return;

        slot.healthSlider.minValue = 0f;
        slot.healthSlider.maxValue = slot.building != null ? slot.building.MaxHealth : 1f;
        slot.healthSlider.value = slot.building != null ? slot.building.CurrentHealth : 0f;
    }

    private void SetSlotVisible(BuildingHealthSlot slot, bool visible)
    {
        if (slot == null)
            return;

        if (slot.root != null && !slot.root.activeSelf)
        {
            slot.root.SetActive(true);
        }

        bool shouldShow = visible || slot.building != null || slot.hasBeenRevealed;

        if (slot.canvasGroup != null)
        {
            slot.canvasGroup.alpha = shouldShow ? 1f : 0f;
            slot.canvasGroup.interactable = shouldShow;
            slot.canvasGroup.blocksRaycasts = shouldShow;
            return;
        }

        if (slot.root != null)
        {
            slot.root.SetActive(shouldShow);
        }
    }

    private DefendableBuilding FindBuildingForSlot(
        BuildingHealthSlot slot,
        IReadOnlyList<DefendableBuilding> preferredBuildings,
        List<DefendableBuilding> assignedBuildings)
    {
        if (slot == null || string.IsNullOrEmpty(slot.buildingNameKey))
            return null;

        DefendableBuilding building = FindBuildingByKey(slot.buildingNameKey, preferredBuildings, assignedBuildings);

        if (building != null)
            return building;

        DefendableBuilding[] sceneBuildings = Object.FindObjectsByType<DefendableBuilding>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        return FindBuildingByKey(slot.buildingNameKey, sceneBuildings, assignedBuildings);
    }

    private DefendableBuilding FindBuildingByKey(
        string buildingKey,
        IReadOnlyList<DefendableBuilding> buildings,
        List<DefendableBuilding> assignedBuildings)
    {
        if (string.IsNullOrEmpty(buildingKey) || buildings == null)
            return null;

        for (int i = 0; i < buildings.Count; i++)
        {
            DefendableBuilding building = buildings[i];

            if (building == null || assignedBuildings.Contains(building))
                continue;

            if (GetBuildingNameKey(building) == buildingKey)
            {
                return building;
            }
        }

        return null;
    }

    private string ResolveSlotBuildingNameKey(GameObject slotRoot)
    {
        string rootKey = ResolveSlotBuildingNameKeyFromRoot(slotRoot);

        if (!string.IsNullOrEmpty(rootKey))
        {
            return rootKey;
        }

        Image image = FindSlotIdentifierImage(slotRoot);

        if (image == null)
            return string.Empty;

        return NormalizeBuildingName(RemoveImagePrefix(image.name));
    }

    private string ResolveSlotBuildingNameKeyFromRoot(GameObject slotRoot)
    {
        if (slotRoot == null)
            return string.Empty;

        string normalizedRootName = NormalizeBuildingName(slotRoot.name);
        const string vidaPrefix = "vida";

        if (normalizedRootName.StartsWith(vidaPrefix) && normalizedRootName.Length > vidaPrefix.Length)
        {
            return normalizedRootName.Substring(vidaPrefix.Length);
        }

        return string.Empty;
    }

    private Image FindSlotIdentifierImage(GameObject slotRoot)
    {
        Transform searchRoot = root != null ? root.transform : transform;
        Transform slotTransform = slotRoot != null ? slotRoot.transform : searchRoot;
        Image[] images = searchRoot.GetComponentsInChildren<Image>(true);
        Image bestImage = null;
        int bestDistance = int.MaxValue;

        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];

            if (image == null)
                continue;

            string normalizedName = NormalizeBuildingName(image.name);

            if (!normalizedName.StartsWith("imagen") || normalizedName.Length <= "imagen".Length)
                continue;

            int distance = GetHierarchyDistance(slotTransform, image.transform);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestImage = image;
            }
        }

        return bestImage;
    }

    private string RemoveImagePrefix(string imageName)
    {
        string trimmedName = imageName != null ? imageName.Trim() : string.Empty;

        if (trimmedName.StartsWith("imagen ", System.StringComparison.OrdinalIgnoreCase))
        {
            return trimmedName.Substring("imagen ".Length);
        }

        if (trimmedName.StartsWith("imagen_", System.StringComparison.OrdinalIgnoreCase) ||
            trimmedName.StartsWith("imagen-", System.StringComparison.OrdinalIgnoreCase))
        {
            return trimmedName.Substring("imagen_".Length);
        }

        string normalizedName = NormalizeBuildingName(trimmedName);

        if (normalizedName.StartsWith("imagen") && normalizedName.Length > "imagen".Length)
        {
            return normalizedName.Substring("imagen".Length);
        }

        return trimmedName;
    }

    private string GetBuildingNameKey(DefendableBuilding building)
    {
        if (building == null)
            return string.Empty;

        string displayNameKey = NormalizeBuildingName(building.DisplayName);

        if (!string.IsNullOrEmpty(displayNameKey))
            return displayNameKey;

        return NormalizeBuildingName(building.gameObject.name);
    }

    private string ResolveDisplayBuildingName(DefendableBuilding building)
    {
        if (building == null)
            return string.Empty;

        string displayName = building.DisplayName;
        string normalizedName = NormalizeBuildingName(displayName);

        switch (normalizedName)
        {
            case "casaniko":
                return "Niko House";
            case "fabela":
                return "Favela";
            case "estatua":
                return "Statue";
            case "fuerza":
                return "Power";
            case "tienda":
                return "Shop";
            case "toro":
                return "Bull";
            case "velocidad":
                return "Speed";
        }

        if (normalizedName.StartsWith("edificio"))
        {
            string buildingNumber = ExtractFirstNumberAfterWord(displayName, "edificio");

            if (!string.IsNullOrEmpty(buildingNumber))
            {
                return "Building " + buildingNumber;
            }

            return "Building";
        }

        if (normalizedName.StartsWith("estatua"))
        {
            return "Statue";
        }

        return displayName;
    }

    private string ExtractFirstNumberAfterWord(string value, string word)
    {
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(word))
            return string.Empty;

        int wordIndex = value.IndexOf(word, System.StringComparison.OrdinalIgnoreCase);

        if (wordIndex < 0)
            return string.Empty;

        int startIndex = wordIndex + word.Length;

        while (startIndex < value.Length && !char.IsDigit(value[startIndex]))
        {
            startIndex++;
        }

        if (startIndex >= value.Length)
            return string.Empty;

        int endIndex = startIndex;

        while (endIndex < value.Length && char.IsDigit(value[endIndex]))
        {
            endIndex++;
        }

        return value.Substring(startIndex, endIndex - startIndex);
    }

    private string NormalizeBuildingName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        System.Text.StringBuilder builder = new System.Text.StringBuilder(value.Length);

        for (int i = 0; i < value.Length; i++)
        {
            char character = char.ToLowerInvariant(value[i]);

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private int GetHierarchyDistance(Transform left, Transform right)
    {
        if (left == null || right == null)
            return int.MaxValue;

        Transform commonAncestor = FindCommonAncestor(left, right);

        if (commonAncestor == null)
            return int.MaxValue;

        return GetDistanceToAncestor(left, commonAncestor) + GetDistanceToAncestor(right, commonAncestor);
    }

    private Transform FindCommonAncestor(Transform left, Transform right)
    {
        for (Transform leftCursor = left; leftCursor != null; leftCursor = leftCursor.parent)
        {
            for (Transform rightCursor = right; rightCursor != null; rightCursor = rightCursor.parent)
            {
                if (leftCursor == rightCursor)
                {
                    return leftCursor;
                }
            }
        }

        return null;
    }

    private int GetDistanceToAncestor(Transform transform, Transform ancestor)
    {
        int distance = 0;

        for (Transform cursor = transform; cursor != null; cursor = cursor.parent)
        {
            if (cursor == ancestor)
            {
                return distance;
            }

            distance++;
        }

        return int.MaxValue;
    }
}
