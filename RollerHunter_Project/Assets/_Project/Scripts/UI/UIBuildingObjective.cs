using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class UIBuildingObjective : MonoBehaviour
{
    private const int MaxGameplaySortingOrder = 100;

    [System.Serializable]
    private class BuildingHealthSlot
    {
        public GameObject root;
        public TMP_Text buildingNameText;
        public Slider healthSlider;
        public GameObject defendIcon;

        [System.NonSerialized] public DefendableBuilding building;
        [System.NonSerialized] public CanvasGroup canvasGroup;
        [System.NonSerialized] public bool hasBeenRevealed;
        [System.NonSerialized] public string buildingNameKey;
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

}
