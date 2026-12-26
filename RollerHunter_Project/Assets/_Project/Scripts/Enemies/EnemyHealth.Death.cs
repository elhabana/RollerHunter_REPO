using UnityEngine;
using UnityEngine.AI;

public partial class EnemyHealth
{
    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        OnEnemyDied?.Invoke(this);
        GameObject owningEnemyObject = ResolveOwningEnemyObject();

        if (owningEnemyObject == null)
            return;

        DisableGameplayBeforeDestroy(owningEnemyObject);

        PooledInstance pooledInstance = owningEnemyObject.GetComponent<PooledInstance>();
        if (pooledInstance != null)
        {
            pooledInstance.ScheduleRelease(Mathf.Min(deathDestroyDelay, MaxRuntimeDeathReleaseDelay));
        }
        else
        {
            Destroy(owningEnemyObject, Mathf.Min(deathDestroyDelay, MaxRuntimeDeathReleaseDelay));
        }
    }

    private GameObject ResolveOwningEnemyObject()
    {
        EnemyChase enemyChase = GetComponent<EnemyChase>() ??
            GetComponentInParent<EnemyChase>() ??
            GetComponentInChildren<EnemyChase>(true);

        if (enemyChase != null)
        {
            Transform chaseRoot = enemyChase.transform.root;
            return chaseRoot != null ? chaseRoot.gameObject : enemyChase.gameObject;
        }

        Transform currentRoot = transform.root;
        return currentRoot != null ? currentRoot.gameObject : gameObject;
    }

    private void DisableGameplayBeforeDestroy(GameObject owningEnemyObject)
    {
        EnemyChase[] chases = owningEnemyObject.GetComponentsInChildren<EnemyChase>();
        for (int i = 0; i < chases.Length; i++)
        {
            chases[i].enabled = false;
        }

        EnemyMeleeAttack[] attacks = owningEnemyObject.GetComponentsInChildren<EnemyMeleeAttack>();
        for (int i = 0; i < attacks.Length; i++)
        {
            attacks[i].enabled = false;
        }

        EnemyDetection[] detections = owningEnemyObject.GetComponentsInChildren<EnemyDetection>();
        for (int i = 0; i < detections.Length; i++)
        {
            detections[i].enabled = false;
        }

        NavMeshAgent[] agents = owningEnemyObject.GetComponentsInChildren<NavMeshAgent>();
        for (int i = 0; i < agents.Length; i++)
        {
            agents[i].enabled = false;
        }

        Collider[] colliders = owningEnemyObject.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }
    }

    private void EnableGameplayComponents(GameObject owningEnemyObject)
    {
        if (owningEnemyObject == null)
            return;

        Collider[] colliders = owningEnemyObject.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = true;
        }

        NavMeshAgent[] agents = owningEnemyObject.GetComponentsInChildren<NavMeshAgent>(true);
        for (int i = 0; i < agents.Length; i++)
        {
            agents[i].enabled = true;

            if (agents[i].isOnNavMesh)
            {
                agents[i].ResetPath();
            }
        }

        EnemyDetection[] detections = owningEnemyObject.GetComponentsInChildren<EnemyDetection>(true);
        for (int i = 0; i < detections.Length; i++)
        {
            detections[i].enabled = true;
        }

        EnemyMeleeAttack[] attacks = owningEnemyObject.GetComponentsInChildren<EnemyMeleeAttack>(true);
        for (int i = 0; i < attacks.Length; i++)
        {
            attacks[i].enabled = true;
        }

        EnemyChase[] chases = owningEnemyObject.GetComponentsInChildren<EnemyChase>(true);
        for (int i = 0; i < chases.Length; i++)
        {
            chases[i].enabled = true;
        }
    }
}
