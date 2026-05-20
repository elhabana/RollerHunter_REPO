using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class DefendableBuilding : MonoBehaviour, IDamageable
{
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

    private void Awake()
    {
        CurrentHealth = maxHealth;
        SetDestroyedStateVfxActive(false);
    }

    public void TakeDamage(float amount)
    {
        if (IsDestroyed || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0f);
        OnHealthChanged?.Invoke(this);

        if (CurrentHealth <= 0f)
        {
            IsDestroyed = true;
            StopRoundMarkerVfx();
            SetDestroyedStateVfxActive(true);
            OnDestroyed?.Invoke(this);
        }
    }

    public void RestoreFullHealth()
    {
        CurrentHealth = maxHealth;
        IsDestroyed = false;
        SetDestroyedStateVfxActive(false);
        OnHealthChanged?.Invoke(this);
    }

    public IEnumerator WarmupAsync(int markerCount = 1, int budgetPerFrame = 1)
    {
        yield return RuntimeAudioPreloader.LoadAsync(destroySound);

        if (roundMarkerVfxPrefab != null)
        {
            yield return RuntimeVfxUtility.WarmupAsync(roundMarkerVfxPrefab, markerCount, budgetPerFrame);
        }
    }

    public bool TryGetApproachPoint(Vector3 enemyPosition, float desiredDistance, int areaMask, out Vector3 point)
    {
        point = transform.position;

        if (IsDestroyed)
            return false;

        desiredDistance = Mathf.Max(0.25f, desiredDistance);
        Collider[] colliders = GetApproachColliders();

        if (approachPath == null)
        {
            approachPath = new NavMeshPath();
        }

        Vector3 pathStart = enemyPosition;
        float startSampleRadius = Mathf.Max(desiredDistance, 2f);

        if (NavMesh.SamplePosition(enemyPosition, out NavMeshHit startHit, startSampleRadius, areaMask))
        {
            pathStart = startHit.position;
        }

        bool hasBestComplete = false;
        bool hasBestPartial = false;
        float bestCompleteScore = float.MinValue;
        float bestPartialScore = float.MinValue;
        Vector3 bestCompletePoint = Vector3.zero;
        Vector3 bestPartialPoint = Vector3.zero;

        for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
        {
            Collider buildingCollider = colliders[colliderIndex];

            if (!CanUseApproachCollider(buildingCollider))
                continue;

            Vector3 closestPoint = GetSafeClosestPoint(buildingCollider, enemyPosition);
            Vector3 planarClosestPoint = FlattenPosition(closestPoint);
            Vector3 planarEnemyPosition = FlattenPosition(enemyPosition);
            Vector3 awayFromBuilding = planarEnemyPosition - planarClosestPoint;

            if (awayFromBuilding.sqrMagnitude < 0.01f)
            {
                awayFromBuilding = planarEnemyPosition - FlattenPosition(transform.position);
            }

            if (awayFromBuilding.sqrMagnitude < 0.01f)
            {
                awayFromBuilding = transform.forward;
            }

            awayFromBuilding.y = 0f;
            awayFromBuilding.Normalize();

            EvaluateApproachCandidates(
                pathStart,
                closestPoint,
                awayFromBuilding,
                desiredDistance,
                areaMask,
                ref hasBestComplete,
                ref bestCompleteScore,
                ref bestCompletePoint,
                ref hasBestPartial,
                ref bestPartialScore,
                ref bestPartialPoint);
        }

        if (hasBestComplete)
        {
            point = bestCompletePoint;
            return true;
        }

        if (hasBestPartial)
        {
            point = bestPartialPoint;
            return true;
        }

        return TryGetFallbackApproachPoint(enemyPosition, desiredDistance, areaMask, out point);
    }

    public void PlayRoundMarkerVfx()
    {
        if (roundMarkerVfxPrefab == null)
            return;

        StopRoundMarkerVfx();

        Vector3 spawnPosition = transform.position + roundMarkerOffset;
        Quaternion spawnRotation = useBuildingRotationForMarker ? transform.rotation : Quaternion.identity;

        activeMarkerInstance = RuntimePrefabPool.Spawn(roundMarkerVfxPrefab, spawnPosition, spawnRotation);

        if (activeMarkerInstance == null)
            return;

        BuildingMarkerPulse pulse = activeMarkerInstance.GetComponent<BuildingMarkerPulse>();

        if (pulse == null)
        {
            pulse = activeMarkerInstance.AddComponent<BuildingMarkerPulse>();
        }

        pulse.Configure(markerMinAlpha, markerMaxAlpha, markerPulseSpeed, markerUsesUnscaledTime);
        pulse.RestartParticles();
    }

    public void StopRoundMarkerVfx()
    {
        if (activeMarkerInstance == null)
            return;

        RuntimeVfxUtility.ReleaseOrDestroy(activeMarkerInstance, 0f);
        activeMarkerInstance = null;
    }

    private void EvaluateApproachCandidates(
        Vector3 pathStart,
        Vector3 closestPoint,
        Vector3 awayFromBuilding,
        float desiredDistance,
        int areaMask,
        ref bool hasBestComplete,
        ref float bestCompleteScore,
        ref Vector3 bestCompletePoint,
        ref bool hasBestPartial,
        ref float bestPartialScore,
        ref Vector3 bestPartialPoint)
    {
        const int angleSamples = 12;
        float sampleRadius = Mathf.Max(1f, desiredDistance);
        Vector3 planarClosestPoint = FlattenPosition(closestPoint);

        for (int ring = 0; ring < 3; ring++)
        {
            float radius = desiredDistance + ring * Mathf.Max(0.75f, desiredDistance * 0.5f);

            for (int i = 0; i < angleSamples; i++)
            {
                float angle = i == 0 ? 0f : ((i % 2 == 0 ? 1f : -1f) * Mathf.Ceil(i * 0.5f) * 30f);
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * awayFromBuilding;
                Vector3 candidate = closestPoint + direction * radius;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleRadius, areaMask))
                    continue;

                if (!NavMesh.CalculatePath(pathStart, hit.position, areaMask, approachPath))
                    continue;

                Vector3 planarHitPosition = FlattenPosition(hit.position);
                float distanceToCollider = Vector3.Distance(planarHitPosition, planarClosestPoint);
                float desiredDistanceError = Mathf.Abs(distanceToCollider - desiredDistance);
                float distanceFromEnemy = Vector3.Distance(planarHitPosition, FlattenPosition(pathStart));
                float score = 100f - desiredDistanceError * 8f - distanceFromEnemy * 0.15f;

                if (approachPath.status == NavMeshPathStatus.PathComplete)
                {
                    if (hasBestComplete && score <= bestCompleteScore)
                        continue;

                    hasBestComplete = true;
                    bestCompleteScore = score;
                    bestCompletePoint = hit.position;
                    continue;
                }

                if (approachPath.status != NavMeshPathStatus.PathPartial)
                    continue;

                if (hasBestPartial && score <= bestPartialScore)
                    continue;

                hasBestPartial = true;
                bestPartialScore = score;
                bestPartialPoint = hit.position;
            }
        }
    }

    private bool TryGetFallbackApproachPoint(Vector3 enemyPosition, float desiredDistance, int areaMask, out Vector3 point)
    {
        Vector3 direction = FlattenPosition(enemyPosition) - FlattenPosition(transform.position);

        if (direction.sqrMagnitude < 0.01f)
        {
            direction = transform.forward;
        }

        direction.y = 0f;
        direction.Normalize();

        Vector3 candidate = transform.position + direction * desiredDistance;

        if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, Mathf.Max(2f, desiredDistance), areaMask))
        {
            point = transform.position;
            return false;
        }

        point = hit.position;
        return true;
    }

    private Collider[] GetApproachColliders()
    {
        cachedApproachColliders = GetComponentsInChildren<Collider>();

        if (cachedApproachColliders != null && cachedApproachColliders.Length > 0)
            return cachedApproachColliders;

        Collider ownCollider = GetComponent<Collider>();

        if (ownCollider == null)
            return Array.Empty<Collider>();

        singleColliderFallback[0] = ownCollider;
        return singleColliderFallback;
    }

    private bool CanUseApproachCollider(Collider buildingCollider)
    {
        return buildingCollider != null &&
            buildingCollider.enabled &&
            buildingCollider.gameObject.activeInHierarchy;
    }

    private Vector3 GetSafeClosestPoint(Collider targetCollider, Vector3 origin)
    {
        if (targetCollider is BoxCollider ||
            targetCollider is SphereCollider ||
            targetCollider is CapsuleCollider)
        {
            return targetCollider.ClosestPoint(origin);
        }

        MeshCollider meshCollider = targetCollider as MeshCollider;

        if (meshCollider != null && meshCollider.convex)
        {
            return meshCollider.ClosestPoint(origin);
        }

        return targetCollider.bounds.ClosestPoint(origin);
    }

    private Vector3 FlattenPosition(Vector3 position)
    {
        position.y = 0f;
        return position;
    }

    private void RestartDestroyedVfxParticles(GameObject vfxInstance)
    {
        if (vfxInstance == null)
            return;

        RuntimeVfxUtility.RestartParticles(vfxInstance);
    }

    private void SetDestroyedStateVfxActive(bool isActive)
    {
        if (destroyedStateVfxObject == null)
            return;

        if (isActive)
        {
            if (!destroyedStateVfxObject.activeSelf)
            {
                destroyedStateVfxObject.SetActive(true);
                PlayDestroyedLoop();
            }

            RestartDestroyedVfxParticles(destroyedStateVfxObject);
            return;
        }

        if (destroyedStateVfxObject.activeSelf)
        {
            destroyedStateVfxObject.SetActive(false);
        }

        StopDestroyedLoop();
    }

    private void PlayDestroyedLoop()
    {
        if (audioSource == null || destroySound == null)
            return;

        audioSource.loop = true;
        audioSource.volume = destroySoundVolume;

        if (audioSource.clip != destroySound)
        {
            audioSource.clip = destroySound;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void StopDestroyedLoop()
    {
        if (audioSource == null)
            return;

        if (audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        if (audioSource.clip == destroySound)
        {
            audioSource.clip = null;
        }
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        markerPulseSpeed = Mathf.Max(0.01f, markerPulseSpeed);
        destroySoundVolume = Mathf.Clamp01(destroySoundVolume);

        if (!Application.isPlaying)
        {
            CurrentHealth = maxHealth;
            IsDestroyed = false;
        }
    }

    private void OnDisable()
    {
        StopRoundMarkerVfx();
        SetDestroyedStateVfxActive(false);
    }

    private void OnDestroy()
    {
        StopRoundMarkerVfx();
        SetDestroyedStateVfxActive(false);
    }
}
