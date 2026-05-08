using System.Collections;
using UnityEngine;

public class PooledInstance : MonoBehaviour
{
    private RuntimePrefabPool owner;
    private GameObject sourcePrefab;
    private Coroutine releaseCoroutine;

    public GameObject SourcePrefab => sourcePrefab;

    public void Initialize(RuntimePrefabPool poolOwner, GameObject prefab)
    {
        owner = poolOwner;
        sourcePrefab = prefab;
    }

    public void OnSpawned()
    {
        CancelScheduledRelease();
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
}
