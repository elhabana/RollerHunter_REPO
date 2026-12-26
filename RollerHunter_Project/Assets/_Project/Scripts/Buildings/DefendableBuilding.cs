using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public partial class DefendableBuilding : MonoBehaviour, IDamageable
{
    private static readonly List<DefendableBuilding> ActiveBuildings = new List<DefendableBuilding>();

    [Header("Identity")]
    [SerializeField] private string displayName;

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Round Marker VFX")]
    [SerializeField] private GameObject roundMarkerVfxPrefab;
    [SerializeField] private Vector3 roundMarkerOffset = new Vector3(0f, 2f, 0f);
    [SerializeField] private bool useBuildingRotationForMarker;
    [SerializeField] [Range(0f, 1f)] private float markerMinAlpha = 0.2f;
    [SerializeField] [Range(0f, 1f)] private float markerMaxAlpha = 0.85f;
    [SerializeField] private float markerPulseSpeed = 2f;
    [SerializeField] private bool markerUsesUnscaledTime;

    [Header("Destroyed VFX")]
    [SerializeField] private GameObject destroyedStateVfxObject;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip destroySound;
    [SerializeField] [Range(0f, 1f)] private float destroySoundVolume = 1f;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; private set; }
    public bool IsDestroyed { get; private set; }

    public event Action<DefendableBuilding> OnHealthChanged;
    public event Action<DefendableBuilding> OnDestroyed;

    private GameObject activeMarkerInstance;
    private readonly Collider[] singleColliderFallback = new Collider[1];
    private Collider[] cachedApproachColliders;
    private NavMeshPath approachPath;

}
