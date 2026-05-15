using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIBuildingObjective : MonoBehaviour
{
    [Header("Behavior")]
    [SerializeField] private float hideDelayAfterDamage = 4f;
    [SerializeField] private int sortingOrder = 250;

    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text buildingNameText;
    [SerializeField] private Slider healthSlider;

    private DefendableBuilding currentBuilding;
    private readonly List<DefendableBuilding> subscribedBuildings = new List<DefendableBuilding>();
    private CanvasGroup canvasGroup;
    private Canvas rootCanvas;
    private float hideAtTime = -1f;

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

        EnsureCanvasSetup();
        SetVisible(false);
    }

    private void Update()
    {
        if (hideAtTime < 0f)
            return;

        if (Time.time >= hideAtTime)
        {
            hideAtTime = -1f;
            SetVisible(false);
        }
    }

    public void ShowBuilding(DefendableBuilding building)
    {
        UnsubscribeFromCurrentBuilding();

        currentBuilding = building;
        hideAtTime = -1f;
        RefreshUI();
        SetVisible(false);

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

        currentBuilding = buildings != null && buildings.Count > 0 ? buildings[0] : null;
        hideAtTime = -1f;
        RefreshUI();
        SetVisible(false);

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
        currentBuilding = null;
        hideAtTime = -1f;
        SetVisible(false);
    }

    private void HandleBuildingHealthChanged(DefendableBuilding building)
    {
        currentBuilding = building;
        RefreshUI();
        SetVisible(true);
        hideAtTime = Time.time + hideDelayAfterDamage;
    }

    private void RefreshUI()
    {
        if (currentBuilding == null)
        {
            if (buildingNameText != null)
            {
                buildingNameText.text = string.Empty;
            }

            if (healthSlider != null)
            {
                healthSlider.minValue = 0f;
                healthSlider.maxValue = 1f;
                healthSlider.value = 0f;
            }

            return;
        }

        if (buildingNameText != null)
        {
            buildingNameText.text = currentBuilding.DisplayName;
        }

        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = currentBuilding.MaxHealth;
            healthSlider.value = currentBuilding.CurrentHealth;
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
        rootCanvas.sortingOrder = sortingOrder;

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
