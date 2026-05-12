using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.AI;

public class WaveSpawner : MonoBehaviour
{
    private const float TransitionSceneLoadShare = 0.65f;
    private const float WarmupCompletionTarget = 0.95f;

    public struct EnemySpawnData
    {
        public GameObject EnemyInstance;
        public SpawnPoint SpawnPoint;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    [System.Serializable]
    public class Wave
    {
        public string waveName;
        public GameObject enemyPrefab;
        public DefendableBuilding targetBuilding;
        public int enemyCount = 5;
        public float timeBetweenSpawns = 0.5f;
        public AudioClip musicClip;
    }

    [Header("Waves")]
    [SerializeField] private Wave[] waves;
    [SerializeField] private WaveSetConfig waveSetConfig;

    [Header("Spawn Points")]
    [SerializeField] private SpawnPoint[] spawnPoints;

    [Header("Wave Timing")]
    [SerializeField] private float timeBetweenWaves = 3f;
    [SerializeField] private bool startFirstWaveOnStart = true;

    [Header("UI")]
    [SerializeField] private UIWave uiWave;
    [SerializeField] private UILoading loadingPanel;
    [SerializeField] private UIBuildingObjective buildingObjectiveUI;
    [SerializeField] private GameOverMenuController gameOverMenuController;

    [Header("Buildings")]
    [SerializeField] private DefendableBuilding[] defendableBuildings;

    [Header("Presentation")]
    [SerializeField] private EnemySpawnFeedback spawnFeedback;

    [Header("Audio")]
    [SerializeField] private MainMenuMusicPlayer musicPlayer;
    [SerializeField] [Range(0f, 1f)] private float roundMusicVolume = 0.1f;
    [SerializeField] private bool preloadWaveMusicOnStart = true;
    [SerializeField] private bool warmupWaveAssetsInBackground = true;

    public event Action<EnemySpawnData> OnEnemySpawned;

    private readonly List<EnemyHealth> aliveEnemies = new List<EnemyHealth>();
    private readonly List<EnemyChase> aliveEnemyChases = new List<EnemyChase>();
    private DefendableBuilding activeWaveTargetBuilding;
    private Coroutine activeWaveCoroutine;
    private int currentWaveIndex;
    private bool isWaveRunning;

    private void Awake()
    {
        ApplyConfigIfAssigned();

        if (buildingObjectiveUI == null)
        {
            buildingObjectiveUI = FindFirstObjectByType<UIBuildingObjective>(FindObjectsInactive.Include);
        }

        if (gameOverMenuController == null)
        {
            gameOverMenuController = FindFirstObjectByType<GameOverMenuController>(FindObjectsInactive.Include);
        }

        if (defendableBuildings == null || defendableBuildings.Length == 0)
        {
            defendableBuildings = FindObjectsByType<DefendableBuilding>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        }
    }

    private IEnumerator Start()
    {
        if (spawnFeedback == null)
        {
            spawnFeedback = GetComponent<EnemySpawnFeedback>();
        }

        if (musicPlayer == null)
        {
            musicPlayer = FindFirstObjectByType<MainMenuMusicPlayer>();
        }

        loadingPanel = UILoading.ResolveActiveInstance() ?? loadingPanel;

        if (loadingPanel == null)
        {
            loadingPanel = FindFirstObjectByType<UILoading>();
        }

        if (loadingPanel != null)
        {
            bool continuingSceneTransition = loadingPanel.IsPersistentTransitionInstance;

            if (continuingSceneTransition)
            {
                loadingPanel.UpdateMessage("Cargando...");
            }
            else
            {
                loadingPanel.Show();
            }

            yield return StartupWarmupCoroutine();
            yield return FinishLoadingPanelCoroutine();
            if (continuingSceneTransition)
            {
                loadingPanel.HideAndReleasePersistentTransition();
            }
            else
            {
                loadingPanel.Hide();
            }
        }

        if (startFirstWaveOnStart)
        {
            StartNextWave();
        }

        if (loadingPanel != null)
            yield break;

        if (preloadWaveMusicOnStart)
        {
            int preloadStartIndex = startFirstWaveOnStart ? 1 : 0;
            StartCoroutine(PreloadWaveMusicCoroutine(preloadStartIndex));
        }

        if (warmupWaveAssetsInBackground)
        {
            int warmupStartIndex = startFirstWaveOnStart ? 1 : currentWaveIndex;
            StartCoroutine(WarmupWaveAssetsCoroutine(warmupStartIndex));
        }
    }

    public void StartNextWave()
    {
        if (isWaveRunning)
            return;

        int nextWaveIndex = GetNextPlayableWaveIndex(currentWaveIndex);

        if (nextWaveIndex < 0)
        {
            ClearActiveWaveTargetMarker();

            if (uiWave != null)
            {
                uiWave.HideWaveUI();
            }

            if (buildingObjectiveUI != null)
            {
                buildingObjectiveUI.Hide();
            }

            return;
        }

        currentWaveIndex = nextWaveIndex;
        activeWaveCoroutine = StartCoroutine(SpawnWaveCoroutine(waves[currentWaveIndex], currentWaveIndex + 1, currentWaveIndex));
        currentWaveIndex = nextWaveIndex + 1;
    }

    private IEnumerator SpawnWaveCoroutine(Wave wave, int waveNumber, int waveIndex)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("No hay SpawnPoints asignados");
            yield break;
        }

        if (wave == null)
        {
            Debug.LogWarning("La wave es null. Indice: " + waveIndex);
            yield break;
        }

        if (wave.enemyPrefab == null)
        {
            Debug.LogWarning("La wave '" + wave.waveName + "' no tiene enemyPrefab");
            yield break;
        }

        if (wave.targetBuilding == null)
        {
            Debug.LogWarning("La wave '" + wave.waveName + "' no tiene edificio objetivo");
            yield break;
        }

        isWaveRunning = true;

        SetActiveWaveTargetBuilding(wave.targetBuilding);

        if (musicPlayer != null && wave.musicClip != null)
        {
            musicPlayer.FadeToClip(wave.musicClip, roundMusicVolume);
        }

        if (uiWave != null)
        {
            uiWave.ShowWave(waveNumber);

            float countdown = timeBetweenWaves;

            while (countdown > 0f)
            {
                uiWave.SetTimer(countdown);
                countdown -= Time.deltaTime;
                yield return null;
            }

            uiWave.SetTimer(0f);
            uiWave.HideWaveUI();
        }

        if (buildingObjectiveUI != null)
        {
            buildingObjectiveUI.ShowBuilding(activeWaveTargetBuilding);
        }

        for (int enemyIndex = 0; enemyIndex < wave.enemyCount; enemyIndex++)
        {
            SpawnPoint spawnPoint = spawnPoints[enemyIndex % spawnPoints.Length];
            Vector3 spawnPosition = spawnPoint.transform.position;
            Quaternion spawnRotation = spawnPoint.transform.rotation;

            if (spawnFeedback != null)
            {
                float revealDelay = spawnFeedback.PlaySpawnFeedback(spawnPoint, spawnPosition, spawnRotation);

                if (revealDelay > 0f)
                {
                    yield return new WaitForSeconds(revealDelay);
                }
            }

            GameObject enemyObject = Instantiate(
                wave.enemyPrefab,
                spawnPosition,
                spawnRotation
            );

            EnemyChase enemyChase = enemyObject.GetComponentInChildren<EnemyChase>();

            if (enemyChase != null)
            {
                enemyChase.SetTargetBuilding(activeWaveTargetBuilding);
                aliveEnemyChases.Add(enemyChase);
            }

            OnEnemySpawned?.Invoke(new EnemySpawnData
            {
                EnemyInstance = enemyObject,
                SpawnPoint = spawnPoint,
                Position = spawnPosition,
                Rotation = spawnRotation
            });

            EnemyHealth enemyHealth = enemyObject.GetComponentInChildren<EnemyHealth>();

            if (enemyHealth != null)
            {
                aliveEnemies.Add(enemyHealth);
                enemyHealth.OnEnemyDied += HandleEnemyDied;
            }
            else
            {
                Debug.LogWarning("El enemigo instanciado no tiene EnemyHealth: " + enemyObject.name);
            }

            yield return new WaitForSeconds(wave.timeBetweenSpawns);
        }

        while (aliveEnemies.Count > 0)
        {
            aliveEnemies.RemoveAll(enemy => enemy == null);
            yield return null;
        }

        activeWaveCoroutine = null;
        isWaveRunning = false;

        StartNextWave();
    }

    private void ClearActiveWaveTargetMarker()
    {
        if (activeWaveTargetBuilding == null)
            return;

        activeWaveTargetBuilding.OnDestroyed -= HandleActiveWaveTargetDestroyed;
        activeWaveTargetBuilding.StopRoundMarkerVfx();
        activeWaveTargetBuilding = null;
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        if (enemy == null)
            return;

        enemy.OnEnemyDied -= HandleEnemyDied;
        aliveEnemies.Remove(enemy);

        EnemyChase enemyChase = enemy.GetComponentInParent<EnemyChase>();

        if (enemyChase == null)
        {
            enemyChase = enemy.GetComponentInChildren<EnemyChase>();
        }

        if (enemyChase != null)
        {
            aliveEnemyChases.Remove(enemyChase);
        }
    }

    private void OnDestroy()
    {
        ClearActiveWaveTargetMarker();
    }

    private void HandleActiveWaveTargetDestroyed(DefendableBuilding destroyedBuilding)
    {
        if (!isWaveRunning || destroyedBuilding == null || destroyedBuilding != activeWaveTargetBuilding)
            return;

        int nextWaveIndex = GetNextPlayableWaveIndex(currentWaveIndex);

        if (nextWaveIndex < 0)
        {
            isWaveRunning = false;
            ClearActiveWaveTargetMarker();

            if (buildingObjectiveUI != null)
            {
                buildingObjectiveUI.Hide();
            }

            AssignTargetBuildingToAliveEnemies(null);
            aliveEnemyChases.Clear();

            if (activeWaveCoroutine != null)
            {
                StopCoroutine(activeWaveCoroutine);
                activeWaveCoroutine = null;
            }

            gameOverMenuController?.ShowGameOverFromExternal();
            return;
        }

        currentWaveIndex = nextWaveIndex;
        Wave nextWave = waves[currentWaveIndex];

        if (activeWaveCoroutine != null)
        {
            StopCoroutine(activeWaveCoroutine);
            activeWaveCoroutine = null;
        }

        isWaveRunning = false;
        SetActiveWaveTargetBuilding(nextWave.targetBuilding);

        if (buildingObjectiveUI != null)
        {
            buildingObjectiveUI.ShowBuilding(activeWaveTargetBuilding);
        }

        AssignTargetBuildingToAliveEnemies(activeWaveTargetBuilding);
        StartNextWave();
    }

    private void SetActiveWaveTargetBuilding(DefendableBuilding building)
    {
        if (activeWaveTargetBuilding == building)
            return;

        if (activeWaveTargetBuilding != null)
        {
            activeWaveTargetBuilding.OnDestroyed -= HandleActiveWaveTargetDestroyed;
            activeWaveTargetBuilding.StopRoundMarkerVfx();
        }

        activeWaveTargetBuilding = building;

        if (activeWaveTargetBuilding == null)
            return;

        activeWaveTargetBuilding.OnDestroyed -= HandleActiveWaveTargetDestroyed;
        activeWaveTargetBuilding.OnDestroyed += HandleActiveWaveTargetDestroyed;
        activeWaveTargetBuilding.PlayRoundMarkerVfx();
    }

    private void AssignTargetBuildingToAliveEnemies(DefendableBuilding building)
    {
        aliveEnemyChases.RemoveAll(chase => chase == null);

        for (int i = 0; i < aliveEnemyChases.Count; i++)
        {
            aliveEnemyChases[i].SetTargetBuilding(building);
        }
    }

    private int GetNextPlayableWaveIndex(int startIndex)
    {
        if (waves == null || waves.Length == 0)
            return -1;

        for (int i = Mathf.Max(startIndex, 0); i < waves.Length; i++)
        {
            Wave wave = waves[i];

            if (wave == null || wave.enemyPrefab == null || wave.targetBuilding == null)
                continue;

            if (wave.targetBuilding.IsDestroyed)
                continue;

            return i;
        }

        return -1;
    }

    private IEnumerator PreloadWaveMusicCoroutine(int startIndex, float progressStart = -1f, float progressEnd = -1f)
    {
        if (waves == null || waves.Length == 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        HashSet<AudioClip> loadedClips = new HashSet<AudioClip>();
        int clipCount = CountUniqueWaveMusicClips(startIndex);

        if (clipCount <= 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        yield return null;

        int loadedClipCount = 0;

        for (int i = Mathf.Max(startIndex, 0); i < waves.Length; i++)
        {
            AudioClip clip = waves[i] != null ? waves[i].musicClip : null;

            if (clip == null || !loadedClips.Add(clip))
                continue;

            clip.LoadAudioData();

            while (clip.loadState == AudioDataLoadState.Loading)
            {
                yield return null;
            }

            loadedClipCount++;
            UpdateLoadingProgress(progressStart, progressEnd, loadedClipCount, clipCount);
            yield return null;
        }
    }

    private IEnumerator WarmupWaveAssetsCoroutine(int startIndex, float progressStart = -1f, float progressEnd = -1f)
    {
        if (waves == null || waves.Length == 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        yield return null;
        yield return null;

        int prefabCount = CountUniqueEnemyPrefabs(startIndex);
        int totalSteps = prefabCount;

        if (spawnFeedback != null && startIndex <= 0)
        {
            totalSteps++;
        }

        if (totalSteps <= 0)
        {
            TrySetLoadingProgress(progressEnd);
            yield break;
        }

        int completedSteps = 0;

        if (spawnFeedback != null && startIndex <= 0)
        {
            yield return spawnFeedback.WarmupAsync();
            completedSteps++;
            UpdateLoadingProgress(progressStart, progressEnd, completedSteps, totalSteps);
        }

        HashSet<GameObject> warmedPrefabs = new HashSet<GameObject>();

        for (int i = Mathf.Max(startIndex, 0); i < waves.Length; i++)
        {
            GameObject enemyPrefab = waves[i] != null ? waves[i].enemyPrefab : null;

            if (enemyPrefab == null || !warmedPrefabs.Add(enemyPrefab))
                continue;

            yield return WarmupEnemyPrefabCoroutine(enemyPrefab);
            completedSteps++;
            UpdateLoadingProgress(progressStart, progressEnd, completedSteps, totalSteps);
            yield return null;
        }
    }

    private IEnumerator WarmupEnemyPrefabCoroutine(GameObject enemyPrefab)
    {
        Vector3 warmupPosition = GetWarmupPosition();
        GameObject warmupInstance = Instantiate(
            enemyPrefab,
            warmupPosition,
            Quaternion.identity);

        warmupInstance.SetActive(false);
        yield return null;
        Destroy(warmupInstance);
    }

    private Vector3 GetWarmupPosition()
    {
        if (spawnPoints != null)
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == null)
                    continue;

                Vector3 candidate = spawnPoints[i].transform.position;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }
        }

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit fallbackHit, 5f, NavMesh.AllAreas))
        {
            return fallbackHit.position;
        }

        return transform.position;
    }

    private IEnumerator StartupWarmupCoroutine()
    {
        float progressStart = loadingPanel != null && loadingPanel.IsPersistentTransitionInstance
            ? TransitionSceneLoadShare
            : 0f;

        float musicProgressEnd = loadingPanel != null && loadingPanel.IsPersistentTransitionInstance
            ? Mathf.Lerp(TransitionSceneLoadShare, WarmupCompletionTarget, 0.5f)
            : 0.45f;

        float assetProgressEnd = loadingPanel != null && loadingPanel.IsPersistentTransitionInstance
            ? WarmupCompletionTarget
            : 0.9f;

        TrySetLoadingProgress(progressStart);
        yield return null;

        if (preloadWaveMusicOnStart)
        {
            yield return PreloadWaveMusicCoroutine(0, progressStart, musicProgressEnd);
        }
        else
        {
            TrySetLoadingProgress(musicProgressEnd);
        }

        if (warmupWaveAssetsInBackground)
        {
            yield return WarmupWaveAssetsCoroutine(0, musicProgressEnd, assetProgressEnd);
        }
        else
        {
            TrySetLoadingProgress(assetProgressEnd);
        }

        yield return null;
    }

    private IEnumerator FinishLoadingPanelCoroutine()
    {
        if (loadingPanel == null)
            yield break;

        float startProgress = loadingPanel.CurrentProgress;
        float remainingVisibleTime = loadingPanel.GetRemainingVisibleTime();

        if (remainingVisibleTime <= 0f)
        {
            loadingPanel.SetProgress(1f);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < remainingVisibleTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / remainingVisibleTime);
            loadingPanel.SetProgress(Mathf.Lerp(startProgress, 1f, t));
            yield return null;
        }

        loadingPanel.SetProgress(1f);
    }

    private void TrySetLoadingProgress(float progress)
    {
        if (loadingPanel == null || progress < 0f)
            return;

        loadingPanel.SetProgress(progress);
    }

    private void UpdateLoadingProgress(float progressStart, float progressEnd, int completedSteps, int totalSteps)
    {
        if (loadingPanel == null || progressStart < 0f || progressEnd < progressStart || totalSteps <= 0)
            return;

        float t = Mathf.Clamp01((float)completedSteps / totalSteps);
        loadingPanel.SetProgress(Mathf.Lerp(progressStart, progressEnd, t));
    }

    private int CountUniqueWaveMusicClips(int startIndex)
    {
        HashSet<AudioClip> uniqueClips = new HashSet<AudioClip>();

        for (int i = Mathf.Max(startIndex, 0); i < waves.Length; i++)
        {
            AudioClip clip = waves[i] != null ? waves[i].musicClip : null;

            if (clip != null)
            {
                uniqueClips.Add(clip);
            }
        }

        return uniqueClips.Count;
    }

    private int CountUniqueEnemyPrefabs(int startIndex)
    {
        HashSet<GameObject> uniquePrefabs = new HashSet<GameObject>();

        for (int i = Mathf.Max(startIndex, 0); i < waves.Length; i++)
        {
            GameObject enemyPrefab = waves[i] != null ? waves[i].enemyPrefab : null;

            if (enemyPrefab != null)
            {
                uniquePrefabs.Add(enemyPrefab);
            }
        }

        return uniquePrefabs.Count;
    }

    private void OnValidate()
    {
        ApplyConfigIfAssigned();

        if ((defendableBuildings == null || defendableBuildings.Length == 0) && waveSetConfig != null)
        {
            defendableBuildings = BuildUniqueBuildingsFromConfig(waveSetConfig);
        }
    }

    private void ApplyConfigIfAssigned()
    {
        if (waveSetConfig == null)
            return;

        timeBetweenWaves = waveSetConfig.timeBetweenWaves;
        startFirstWaveOnStart = waveSetConfig.startFirstWaveOnStart;
        roundMusicVolume = waveSetConfig.roundMusicVolume;
        preloadWaveMusicOnStart = waveSetConfig.preloadWaveMusicOnStart;
        warmupWaveAssetsInBackground = waveSetConfig.warmupWaveAssetsInBackground;
        waves = BuildWavesFromConfig(waveSetConfig);
        defendableBuildings = BuildUniqueBuildingsFromConfig(waveSetConfig);
    }

    private DefendableBuilding[] BuildUniqueBuildingsFromConfig(WaveSetConfig config)
    {
        if (config == null || config.waves == null)
            return Array.Empty<DefendableBuilding>();

        HashSet<DefendableBuilding> uniqueBuildings = new HashSet<DefendableBuilding>();

        for (int i = 0; i < config.waves.Length; i++)
        {
            DefendableBuilding building = config.waves[i] != null ? config.waves[i].targetBuilding : null;

            if (building != null)
            {
                uniqueBuildings.Add(building);
            }
        }

        DefendableBuilding[] result = new DefendableBuilding[uniqueBuildings.Count];
        uniqueBuildings.CopyTo(result);
        return result;
    }

    private Wave[] BuildWavesFromConfig(WaveSetConfig config)
    {
        if (config == null || config.waves == null)
            return Array.Empty<Wave>();

        Wave[] convertedWaves = new Wave[config.waves.Length];

        for (int i = 0; i < config.waves.Length; i++)
        {
            WaveSetConfig.WaveDefinition definition = config.waves[i];

            if (definition == null)
            {
                convertedWaves[i] = null;
                continue;
            }

            convertedWaves[i] = new Wave
            {
                waveName = definition.waveName,
                enemyPrefab = definition.enemyPrefab,
                targetBuilding = definition.targetBuilding,
                enemyCount = definition.enemyCount,
                timeBetweenSpawns = definition.timeBetweenSpawns,
                musicClip = definition.musicClip
            };
        }

        return convertedWaves;
    }
}
