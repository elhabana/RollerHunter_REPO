using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIBuildingObjective : MonoBehaviour
{
    private const int MaxGameplaySortingOrder = 100;

    [System.Serializable]
    private class BuildingHealthSlot
    {
        public GameObject root;
        public TMP_Text buildingNameText;
        public Slider healthSlider;

        [System.NonSerialized] public DefendableBuilding building;
        [System.NonSerialized] public CanvasGroup canvasGroup;
        [System.NonSerialized] public bool hasBeenRevealed;
    }

    [Header("Behavior")]
    [SerializeField] private int sortingOrder = MaxGameplaySortingOrder;

    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text buildingNameText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private BuildingHealthSlot[] healthSlots;

    private DefendableBuilding currentBuilding;
    private readonly List<DefendableBuilding> subscribedBuildings = new List<DefendableBuilding>();
    private readonly List<DefendableBuilding> displayedBuildings = new List<DefendableBuilding>();
    private CanvasGroup canvasGroup;
    private Canvas rootCanvas;

    public GameObject RootObject => root != null ? root : gameObject;

    private void Awake()
    {
        if (root == null)
        {
            root = gameObject;
        }

        if (buildingNameText == null)
        {
            buildingNameText = GetComponentInChildren<TMP_Text>(true);
        }

        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>(true);
        }

        ResolveHealthSlots();
        EnsureCanvasSetup();
        SetVisible(false);
    }

    public void ShowBuilding(DefendableBuilding building)
    {
        UnsubscribeFromCurrentBuilding();
        displayedBuildings.Clear();

        currentBuilding = building;
        if (building != null)
        {
            displayedBuildings.Add(building);
        }

        AssignBuildingsToSlots(displayedBuildings);
        RefreshAllSlots();
        RevealAssignedSlots();

        if (currentBuilding != null)
        {
            currentBuilding.OnHealthChanged += HandleBuildingHealthChanged;
            currentBuilding.OnDestroyed += HandleBuildingHealthChanged;
            subscribedBuildings.Add(currentBuilding);
        }
    }

    public void ShowBuildings(IReadOnlyList<DefendableBuilding> buildings)
    {
        UnsubscribeFromCurrentBuilding();
        displayedBuildings.Clear();

        currentBuilding = buildings != null && buildings.Count > 0 ? buildings[0] : null;
        if (buildings != null)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null)
                {
                    displayedBuildings.Add(buildings[i]);
                }
            }
        }

        AssignBuildingsToSlots(displayedBuildings);
        RefreshAllSlots();
        RevealAssignedSlots();

        if (buildings == null)
            return;

        for (int i = 0; i < buildings.Count; i++)
        {
            DefendableBuilding building = buildings[i];

            if (building == null)
                continue;

            building.OnHealthChanged -= HandleBuildingHealthChanged;
            building.OnHealthChanged += HandleBuildingHealthChanged;
            building.OnDestroyed -= HandleBuildingHealthChanged;
            building.OnDestroyed += HandleBuildingHealthChanged;
            subscribedBuildings.Add(building);
        }
    }

    public void Hide()
    {
        UnsubscribeFromCurrentBuilding();
        displayedBuildings.Clear();
        currentBuilding = null;
        AssignBuildingsToSlots(displayedBuildings);
        RefreshAllSlots();
        SetVisible(false);
    }

    private void HandleBuildingHealthChanged(DefendableBuilding building)
    {
        currentBuilding = building;
        BuildingHealthSlot slot = GetSlotForBuilding(building);

        if (slot == null)
            return;

        RefreshSlot(slot);
        slot.hasBeenRevealed = true;
        SetSlotVisible(slot, true);
        SetVisible(true);
    }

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
                buildingNameText = FindSlotText(slotRoot, i)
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

            if (slot.root != null)
            {
                slot.canvasGroup = slot.root.GetComponent<CanvasGroup>();

                if (slot.canvasGroup == null)
                {
                    slot.canvasGroup = slot.root.AddComponent<CanvasGroup>();
                }
            }

            SetSlotVisible(slot, false);
        }
    }

    private void AssignBuildingsToSlots(IReadOnlyList<DefendableBuilding> buildings)
    {
        for (int i = 0; i < healthSlots.Length; i++)
        {
            BuildingHealthSlot slot = healthSlots[i];

            if (slot == null)
                continue;

            slot.building = buildings != null && i < buildings.Count ? buildings[i] : null;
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
            slot.buildingNameText.text = slot.building != null ? slot.building.DisplayName : string.Empty;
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

        if (slot.canvasGroup != null)
        {
            slot.canvasGroup.alpha = visible ? 1f : 0f;
            slot.canvasGroup.interactable = visible;
            slot.canvasGroup.blocksRaycasts = visible;
            return;
        }

        if (slot.root != null)
        {
            slot.root.SetActive(visible);
        }
    }

    private void EnsureCanvasSetup()
    {
        if (root == null)
            return;

        if (!root.activeSelf)
        {
            root.SetActive(true);
        }

        canvasGroup = root.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup = root.AddComponent<CanvasGroup>();
        }

        rootCanvas = root.GetComponent<Canvas>();

        if (rootCanvas == null)
        {
            rootCanvas = root.AddComponent<Canvas>();
        }

        Canvas parentCanvas = root.transform.parent != null
            ? root.transform.parent.GetComponentInParent<Canvas>()
            : null;

        if (parentCanvas != null)
        {
            rootCanvas.renderMode = parentCanvas.renderMode;
            rootCanvas.worldCamera = parentCanvas.worldCamera;
            rootCanvas.planeDistance = parentCanvas.planeDistance;
            rootCanvas.sortingLayerID = parentCanvas.sortingLayerID;
        }

        rootCanvas.overrideSorting = true;
        rootCanvas.sortingOrder = Mathf.Min(sortingOrder, MaxGameplaySortingOrder);

        if (root.GetComponent<GraphicRaycaster>() == null)
        {
            root.AddComponent<GraphicRaycaster>();
        }
    }

    private void SetVisible(bool visible)
    {
        if (root == null)
            return;

        if (!root.activeSelf)
        {
            root.SetActive(true);
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
            return;
        }

        root.SetActive(visible);
    }

    private void UnsubscribeFromCurrentBuilding()
    {
        for (int i = 0; i < subscribedBuildings.Count; i++)
        {
            if (subscribedBuildings[i] == null)
                continue;

            subscribedBuildings[i].OnHealthChanged -= HandleBuildingHealthChanged;
            subscribedBuildings[i].OnDestroyed -= HandleBuildingHealthChanged;
        }

        subscribedBuildings.Clear();
    }

    private void OnDestroy()
    {
        UnsubscribeFromCurrentBuilding();
    }
}
