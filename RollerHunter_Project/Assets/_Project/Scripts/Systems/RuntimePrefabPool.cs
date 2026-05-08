using System.Collections.Generic;
using UnityEngine;

public class RuntimePrefabPool : MonoBehaviour
{
    private static RuntimePrefabPool instance;

    private readonly Dictionary<GameObject, Queue<PooledInstance>> pools = new Dictionary<GameObject, Queue<PooledInstance>>();
    private readonly Dictionary<GameObject, Transform> poolRoots = new Dictionary<GameObject, Transform>();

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

    public void Release(PooledInstance pooledInstance)
    {
        if (pooledInstance == null || pooledInstance.SourcePrefab == null)
            return;

        GameObject prefab = pooledInstance.SourcePrefab;
        Queue<PooledInstance> pool = GetOrCreatePool(prefab);

        pooledInstance.transform.SetParent(GetOrCreatePoolRoot(prefab), false);
        pooledInstance.gameObject.SetActive(false);
        pool.Enqueue(pooledInstance);
    }

    private GameObject SpawnInternal(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        Queue<PooledInstance> pool = GetOrCreatePool(prefab);
        PooledInstance pooledInstance = null;

        while (pool.Count > 0 && pooledInstance == null)
        {
            pooledInstance = pool.Dequeue();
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

        while (pool.Count < count)
        {
            GameObject instanceObject = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            PooledInstance pooledInstance = instanceObject.GetComponent<PooledInstance>();

            if (pooledInstance == null)
            {
                pooledInstance = instanceObject.AddComponent<PooledInstance>();
            }

            pooledInstance.Initialize(this, prefab);
            pooledInstance.transform.SetParent(GetOrCreatePoolRoot(prefab), false);
            pooledInstance.gameObject.SetActive(false);
            pool.Enqueue(pooledInstance);
        }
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
}
