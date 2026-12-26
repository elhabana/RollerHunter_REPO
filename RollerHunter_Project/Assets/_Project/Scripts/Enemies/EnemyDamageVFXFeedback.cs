using System.Collections;
using UnityEngine;

public class EnemyDamageVFXFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private Transform vfxAnchor;

    [Header("VFX")]
    [SerializeField] private GameObject damageVfxPrefab;
    [SerializeField] private float damageVfxLifetime = 2f;
    [SerializeField] private Vector3 fallbackLocalOffset = new Vector3(0f, 1f, 0f);

    private void Awake()
    {
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }

        if (vfxAnchor == null)
        {
            vfxAnchor = transform;
        }
    }

    private void OnEnable()
    {
        if (enemyHealth != null)
        {
            enemyHealth.OnDamageFeedback += HandleEnemyDamaged;
        }
    }

    private void OnDisable()
    {
        if (enemyHealth != null)
        {
            enemyHealth.OnDamageFeedback -= HandleEnemyDamaged;
        }
    }

    public IEnumerator WarmupAsync(int count = 1, int budgetPerFrame = 1)
    {
        if (damageVfxPrefab != null)
        {
            yield return RuntimeVfxUtility.WarmupAsync(damageVfxPrefab, count, budgetPerFrame);
        }
    }

    private void HandleEnemyDamaged(EnemyHealth.DamageFeedbackData feedbackData)
    {
        if (damageVfxPrefab == null || vfxAnchor == null)
            return;

        Vector3 direction = feedbackData.HitDirection.sqrMagnitude > 0.001f
            ? feedbackData.HitDirection.normalized
            : vfxAnchor.forward;

        Vector3 spawnPosition = feedbackData.HitPoint;

        if (spawnPosition.sqrMagnitude < 0.001f)
        {
            spawnPosition = vfxAnchor.TransformPoint(fallbackLocalOffset);
        }

        Quaternion spawnRotation = direction.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(direction, Vector3.up)
            : vfxAnchor.rotation;

        GameObject instance = RuntimePrefabPool.Spawn(damageVfxPrefab, spawnPosition, spawnRotation);
        Transform instanceTransform = instance.transform;
        instanceTransform.SetParent(vfxAnchor, true);
        instanceTransform.position = spawnPosition;
        instanceTransform.rotation = spawnRotation;
        RuntimeVfxUtility.RestartParticles(instance);
        RuntimeVfxUtility.ReleaseOrDestroy(instance, damageVfxLifetime);
    }
}
