using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RuntimePrefabPool : MonoBehaviour
{
    private const int MaxStoredInstancesPerPrefab = 64;

    private static RuntimePrefabPool instance;

    private readonly Dictionary<GameObject, Queue<PooledInstance>> pools = new Dictionary<GameObject, Queue<PooledInstance>>();
    private readonly Dictionary<GameObject, Transform> poolRoots = new Dictionary<GameObject, Transform>();
    private readonly HashSet<PooledInstance> compactBuffer = new HashSet<PooledInstance>();

    public static RuntimePrefabPool Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject root = new GameObject("RuntimePrefabPool");
                DontDestroyOnLoad(root);
                instance = root.AddComponent<RuntimePrefabPool>();
            }

            return instance;
        }
    }

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        return prefab == null ? null : Instance.SpawnInternal(prefab, position, rotation);
    }

    public static void Warmup(GameObject prefab, int count = 1)
    {
        if (prefab == null || count <= 0)
            return;

        Instance.WarmupInternal(prefab, count);
    }

    public static IEnumerator WarmupAsync(GameObject prefab, int count = 1, int budgetPerFrame = 1, Action<int, int> onProgress = null)
    {
        if (prefab == null || count <= 0)
        {
            onProgress?.Invoke(0, Mathf.Max(0, count));
            yield break;
        }

        yield return Instance.WarmupInternalAsync(prefab, count, budgetPerFrame, onProgress);
    }

    public static int GetAvailableCount(GameObject prefab)
    {
        return prefab == null ? 0 : Instance.GetAvailableCountInternal(prefab);
    }

    public static void ClearAll()
    {
        if (instance == null)
            return;

        instance.ClearAllInternal();
    }

    public void Release(PooledInstance pooledInstance)
    {
        if (pooledInstance == null || pooledInstance.SourcePrefab == null)
            return;

        GameObject prefab = pooledInstance.SourcePrefab;
        Queue<PooledInstance> pool = GetOrCreatePool(prefab);

        if (!pooledInstance.TryBeginRelease())
            return;

        pooledInstance.OnBeforeReleased();
        RuntimeVfxUtility.PrepareForPool(pooledInstance.gameObject);

        CompactPool(pool);

        if (pool.Count >= MaxStoredInstancesPerPrefab)
        {
            Destroy(pooledInstance.gameObject);
            return;
        }

        pooledInstance.transform.SetParent(GetOrCreatePoolRoot(prefab), false);
        pooledInstance.gameObject.SetActive(false);
        pooledInstance.MarkStoredInPool();
        pool.Enqueue(pooledInstance);
    }

    private GameObject SpawnInternal(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        Queue<PooledInstance> pool = GetOrCreatePool(prefab);
        PooledInstance pooledInstance = null;

        while (pool.Count > 0 && pooledInstance == null)
        {
            PooledInstance candidate = pool.Dequeue();

            if (candidate == null || candidate.gameObject.activeInHierarchy)
                continue;

            pooledInstance = candidate;
        }

        if (pooledInstance == null)
        {
            GameObject instanceObject = Instantiate(prefab, position, rotation);
            pooledInstance = instanceObject.GetComponent<PooledInstance>();

            if (pooledInstance == null)
            {
                pooledInstance = instanceObject.AddComponent<PooledInstance>();
            }

            pooledInstance.Initialize(this, prefab);
        }

        Transform instanceTransform = pooledInstance.transform;
        instanceTransform.SetParent(null, false);
        instanceTransform.SetPositionAndRotation(position, rotation);
        pooledInstance.gameObject.SetActive(true);
        pooledInstance.OnSpawned();
        return pooledInstance.gameObject;
    }

    private void WarmupInternal(GameObject prefab, int count)
    {
        Queue<PooledInstance> pool = GetOrCreatePool(prefab);
        int targetCount = Mathf.Min(Mathf.Max(0, count), MaxStoredInstancesPerPrefab);
        CompactPool(pool);

        while (pool.Count < targetCount)
        {
            pool.Enqueue(CreatePooledInstance(prefab));
        }
    }

    private IEnumerator WarmupInternalAsync(GameObject prefab, int count, int budgetPerFrame, Action<int, int> onProgress)
    {
        Queue<PooledInstance> pool = GetOrCreatePool(prefab);
        int targetCount = Mathf.Min(Mathf.Max(0, count), MaxStoredInstancesPerPrefab);
        int frameBudget = Mathf.Max(1, budgetPerFrame);
        CompactPool(pool);

        onProgress?.Invoke(Mathf.Min(pool.Count, targetCount), targetCount);

        while (pool.Count < targetCount)
        {
            int createdThisFrame = 0;

            while (pool.Count < targetCount && createdThisFrame < frameBudget)
            {
                pool.Enqueue(CreatePooledInstance(prefab));
                createdThisFrame++;
            }

            onProgress?.Invoke(Mathf.Min(pool.Count, targetCount), targetCount);

            if (pool.Count < targetCount)
            {
                yield return null;
            }
        }
    }

    private PooledInstance CreatePooledInstance(GameObject prefab)
    {
        GameObject instanceObject = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        PooledInstance pooledInstance = instanceObject.GetComponent<PooledInstance>();

        if (pooledInstance == null)
        {
            pooledInstance = instanceObject.AddComponent<PooledInstance>();
        }

        pooledInstance.Initialize(this, prefab);
        RuntimeVfxUtility.PrepareForPool(instanceObject);
        pooledInstance.transform.SetParent(GetOrCreatePoolRoot(prefab), false);
        pooledInstance.gameObject.SetActive(false);
        pooledInstance.MarkStoredInPool();
        return pooledInstance;
    }

    private int GetAvailableCountInternal(GameObject prefab)
    {
        Queue<PooledInstance> pool = GetOrCreatePool(prefab);
        CompactPool(pool);
        return pool.Count;
    }

    private Queue<PooledInstance> GetOrCreatePool(GameObject prefab)
    {
        if (!pools.TryGetValue(prefab, out Queue<PooledInstance> pool))
        {
            pool = new Queue<PooledInstance>();
            pools[prefab] = pool;
        }

        return pool;
    }

    private Transform GetOrCreatePoolRoot(GameObject prefab)
    {
        if (!poolRoots.TryGetValue(prefab, out Transform poolRoot) || poolRoot == null)
        {
            GameObject root = new GameObject(prefab.name + "_Pool");
            root.transform.SetParent(transform, false);
            poolRoot = root.transform;
            poolRoots[prefab] = poolRoot;
        }

        return poolRoot;
    }

    private void CompactPool(Queue<PooledInstance> pool)
    {
        if (pool == null || pool.Count == 0)
            return;

        compactBuffer.Clear();
        int queuedCount = pool.Count;

        for (int i = 0; i < queuedCount; i++)
        {
            PooledInstance pooledInstance = pool.Dequeue();

            if (pooledInstance == null || pooledInstance.gameObject.activeInHierarchy)
                continue;

            if (!compactBuffer.Add(pooledInstance))
                continue;

            pooledInstance.MarkStoredInPool();
            pool.Enqueue(pooledInstance);
        }

        compactBuffer.Clear();
    }

    private void ClearAllInternal()
    {
        PooledInstance[] pooledInstances = FindObjectsByType<PooledInstance>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < pooledInstances.Length; i++)
        {
            PooledInstance pooledInstance = pooledInstances[i];

            if (pooledInstance == null || pooledInstance.SourcePrefab == null)
                continue;

            Destroy(pooledInstance.gameObject);
        }

        foreach (Transform poolRoot in poolRoots.Values)
        {
            if (poolRoot != null)
            {
                Destroy(poolRoot.gameObject);
            }
        }

        pools.Clear();
        poolRoots.Clear();
        compactBuffer.Clear();
    }
}
