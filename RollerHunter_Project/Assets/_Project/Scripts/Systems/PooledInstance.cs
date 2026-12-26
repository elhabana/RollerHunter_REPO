using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IPooledObjectLifecycle
{
    void OnSpawnedFromPool();
    void OnReleasedToPool();
}

public class PooledInstance : MonoBehaviour
{
    private RuntimePrefabPool owner;
    private GameObject sourcePrefab;
    private Coroutine releaseCoroutine;
    private readonly List<IPooledObjectLifecycle> lifecycleComponents = new List<IPooledObjectLifecycle>(8);
    private bool isInPool;

    public GameObject SourcePrefab => sourcePrefab;
    public bool IsInPool => isInPool;

    public void Initialize(RuntimePrefabPool poolOwner, GameObject prefab)
    {
        owner = poolOwner;
        sourcePrefab = prefab;
    }

    public void OnSpawned()
    {
        isInPool = false;
        CancelScheduledRelease();
        NotifySpawnedFromPool();
    }

    public void OnBeforeReleased()
    {
        NotifyReleasedToPool();
    }

    public bool TryBeginRelease()
    {
        CancelScheduledRelease();

        if (isInPool)
            return false;

        isInPool = true;
        return true;
    }

    public void MarkStoredInPool()
    {
        CancelScheduledRelease();
        isInPool = true;
    }

    public void ScheduleRelease(float delay)
    {
        CancelScheduledRelease();

        if (delay <= 0f)
        {
            ReleaseNow();
            return;
        }

        releaseCoroutine = StartCoroutine(ReleaseAfterDelay(delay));
    }

    public void CancelScheduledRelease()
    {
        if (releaseCoroutine == null)
            return;

        StopCoroutine(releaseCoroutine);
        releaseCoroutine = null;
    }

    public void ReleaseNow()
    {
        if (isInPool)
            return;

        CancelScheduledRelease();

        if (owner != null)
        {
            owner.Release(this);
            return;
        }

        Destroy(gameObject);
    }

    private IEnumerator ReleaseAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        releaseCoroutine = null;
        ReleaseNow();
    }

    private void NotifySpawnedFromPool()
    {
        lifecycleComponents.Clear();
        GetComponentsInChildren(true, lifecycleComponents);

        for (int i = 0; i < lifecycleComponents.Count; i++)
        {
            lifecycleComponents[i]?.OnSpawnedFromPool();
        }

        lifecycleComponents.Clear();
    }

    private void NotifyReleasedToPool()
    {
        lifecycleComponents.Clear();
        GetComponentsInChildren(true, lifecycleComponents);

        for (int i = 0; i < lifecycleComponents.Count; i++)
        {
            lifecycleComponents[i]?.OnReleasedToPool();
        }

        lifecycleComponents.Clear();
    }
}
