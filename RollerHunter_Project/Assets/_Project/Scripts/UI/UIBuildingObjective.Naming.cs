using UnityEngine;
using UnityEngine.UI;

public partial class UIBuildingObjective
{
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
